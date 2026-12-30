using System.Globalization;
using System.Text;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.SceneWorker.Protocol;

/// <summary>Writes schema version 1 in canonical order and form.</summary>
internal sealed class ResultSerializer
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Comparer<int[]> RowOrder = Comparer<int[]>.Create((x, y) => x.AsSpan().SequenceCompareTo(y));

    private readonly ResultDocument document;
    private readonly TextWriter output;
    private readonly Dictionary<string, int> strings = new(StringComparer.Ordinal);
    private string[] stringTable = [];

    private ResultSerializer(ResultDocument document, TextWriter output)
    {
        this.document = document;
        this.output = output;
    }

    public static void Write(
        Stream destination, ResultDocument document, string workerBuild, string ruleset, int inputLength, string inputSha256)
    {
        using var writer = new StreamWriter(destination, StrictUtf8, 64 * 1024, leaveOpen: true);
        new ResultSerializer(document, writer).Write(workerBuild, ruleset, inputLength, inputSha256);
    }

    private void Write(string workerBuild, string ruleset, int inputLength, string inputSha256)
    {
        InternStrings();
        var slots = document.Attributes.Select(SlotRow).Distinct(EqualityComparer<int[]>.Create(
            (x, y) => x.AsSpan().SequenceEqual(y), row => HashCode.Combine(row[0], row[1], row[2], row[3]))).Order(RowOrder).ToArray();
        var elements = Order(document.Elements, item => [item.Id, (int)item.State, Text(item.Class), Text(item.Name), Text(item.Identity)]);
        var attributes = Order(document.Attributes, item =>
            [elements.Index[item.Element], Array.BinarySearch(slots, SlotRow(item), RowOrder), (int)item.State, item.Length]);
        var maps = Order(document.Maps, item =>
            [Map(elements, item.Subject), Map(attributes, item.Own), (int)item.State, Map(attributes, item.Declaration), Text(item.Rule), (int)item.Reason]);
        var contexts = Order(document.Contexts, item =>
            [(int)item.Lane, (int)item.Reachability, (int)item.ContainerState, Map(elements, item.Container), (int)item.OwnerState, Map(elements, item.Owner), maps.Index[item.Map]]);

        int[] Set(int[] handles) => [.. handles.Select(handle => contexts.Index[handle]).Order()];
        var sets = document.Relations.Select(item => item.Contexts)
            .Concat(document.Channels.Select(item => item.Contexts))
            .Concat(document.Occurrences.Select(item => item.Contexts))
            .Concat(document.Findings.Where(item => item.Subject != SceneFindingSubject.Document).Select(item => item.Contexts))
            .Select(Set).ToArray();
        Array.Sort(sets, RowOrder);
        sets = [.. sets.Where((set, index) => index == 0 || !set.AsSpan().SequenceEqual(sets[index - 1]))];
        int SetIndex(int[] handles) => Array.BinarySearch(sets, Set(handles), RowOrder);

        var relations = Order(document.Relations, item =>
            [attributes.Index[item.Attribute], item.Position ?? -1, (int)item.Kind, (int)item.State, Map(elements, item.Target), SetIndex(item.Contexts)]);
        var channels = Order(document.Channels, item =>
            [elements.Index[item.Element], Map(elements, item.Target), Text(item.TargetName), item.TargetPosition ?? -1, (int)item.TargetState,
                Map(attributes, item.TargetAttribute), (int)item.LogState, Map(elements, item.Log), SetIndex(item.Contexts)]);
        var occurrences = Order(document.Occurrences, item =>
            [attributes.Index[item.Attribute], item.Position ?? -1, (int)item.State, item.Integer ?? Text(item.Text), SetIndex(item.Contexts)]);
        var findings = Order(document.Findings, item =>
            [(int)item.Kind, (int)item.Subject, Subject(item), Text(item.Detail), item.Subject == SceneFindingSubject.Document ? -1 : SetIndex(item.Contexts)]);

        int Subject(ResultDocument.Finding item) => item.Subject switch
        {
            SceneFindingSubject.Element => elements.Index[item.Index!.Value],
            SceneFindingSubject.Attribute => attributes.Index[item.Index!.Value],
            SceneFindingSubject.Occurrence => occurrences.Index[item.Index!.Value],
            SceneFindingSubject.Relation => relations.Index[item.Index!.Value],
            SceneFindingSubject.Channel => channels.Index[item.Index!.Value],
            SceneFindingSubject.MapBinding => maps.Index[item.Index!.Value],
            _ => -1
        };

        output.Write($"{{\"schemaVersion\":{WorkerProtocol.SchemaVersion},\"workerBuild\":");
        WriteString(workerBuild);
        output.Write(",\"ruleset\":");
        WriteString(ruleset);
        output.Write($",\"input\":{{\"length\":{inputLength},\"sha256\":\"{inputSha256}\"}}");
        output.Write(",\"document\":{\"encoding\":\"binary\",\"encodingVersion\":5,\"format\":\"sfm_session\",\"formatVersion\":20");
        output.Write($",\"rootClass\":{Text(document.RootClass)},\"rootName\":{Text(document.RootName)}}}");
        output.Write($",\"counts\":{{\"elements\":{document.ElementTotal},\"stubs\":{document.StubTotal},\"attributes\":{document.AttributeTotal}");
        output.Write($",\"arrayItems\":{document.ArrayItemTotal},\"references\":{document.ReferenceTotal},\"passes\":{document.Passes}}}");
        output.Write($",\"reachability\":{{\"reachable\":{document.ElementTotal - document.UnreachableTotal},\"unreachable\":{document.UnreachableTotal}}}");
        output.Write(",\"strings\":[");
        WriteStrings(stringTable);
        output.Write("],\"slots\":");
        WriteRows(slots);
        output.Write(",\"contexts\":{\"elements\":");
        WriteRows(elements.Rows);
        output.Write(",\"attributes\":");
        WriteRows(attributes.Rows);
        output.Write(",\"maps\":");
        WriteRows(maps.Rows);
        output.Write(",\"records\":");
        WriteRows(contexts.Rows);
        output.Write(",\"sets\":");
        WriteRows(sets);
        output.Write(",\"relations\":");
        WriteRows(relations.Rows);
        output.Write(",\"channels\":");
        WriteRows(channels.Rows);
        output.Write("},\"occurrences\":");
        WriteRows(occurrences.Rows);
        output.Write(",\"findings\":");
        WriteRows(findings.Rows);
        output.Write(",\"diagnostics\":[");
        WriteStrings(document.Diagnostics);
        output.Write("]}");
    }

    private void InternStrings()
    {
        var all = new HashSet<string>(StringComparer.Ordinal);
        void Use(string? value)
        {
            if (value is not null)
            {
                all.Add(value);
            }
        }

        Use(document.RootClass);
        Use(document.RootName);
        foreach (var item in document.Elements)
        {
            Use(item.Class);
            Use(item.Name);
            Use(item.Identity);
        }

        document.Attributes.ForEach(item => Use(item.Name));
        document.Maps.ForEach(item => Use(item.Rule));
        document.Channels.ForEach(item => Use(item.TargetName));
        document.Occurrences.ForEach(item => Use(item.Text));
        document.Findings.ForEach(item => Use(item.Detail));
        stringTable = [.. all];
        Array.Sort(stringTable, CompareAsUtf8);
        for (var i = 0; i < stringTable.Length; i++)
        {
            strings[stringTable[i]] = i;
        }
    }

    /// <summary>UTF-8 byte order. UTF-16 order differs only between surrogates and U+E000..U+FFFF.</summary>
    private static int CompareAsUtf8(string x, string y)
    {
        static int Weight(char value) => value >= '\uE000' ? value - 0x800 : value >= '\uD800' ? value + 0x2000 : value;
        for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
        {
            if (x[i] != y[i])
            {
                return Weight(x[i]).CompareTo(Weight(y[i]));
            }
        }

        return x.Length.CompareTo(y.Length);
    }

    private int[] SlotRow(ResultDocument.Attribute item) =>
        [Text(document.Elements[item.Element].Class), Text(item.Name), (int)item.Type, (int)item.Shape];

    private int Text(string? value) => value is null ? -1 : strings[value];

    private static int Map((int[][] Rows, int[] Index) table, int? handle) => handle is { } value ? table.Index[value] : -1;

    /// <summary>Sorts rows and returns, for each original handle, its wire row.</summary>
    private static (int[][] Rows, int[] Index) Order<T>(List<T> items, Func<T, int[]> toRow)
    {
        var rows = items.Select(toRow).ToArray();
        var handles = Enumerable.Range(0, rows.Length).ToArray();
        Array.Sort(rows, handles, RowOrder);
        var index = new int[rows.Length];
        for (var i = 0; i < handles.Length; i++)
        {
            index[handles[i]] = i;
        }

        return (rows, index);
    }

    private void WriteRows(int[][] rows)
    {
        output.Write('[');
        for (var i = 0; i < rows.Length; i++)
        {
            output.Write(i == 0 ? "[" : ",[");
            for (var j = 0; j < rows[i].Length; j++)
            {
                if (j > 0)
                {
                    output.Write(',');
                }

                output.Write(rows[i][j].ToString(CultureInfo.InvariantCulture));
            }

            output.Write(']');
        }

        output.Write(']');
    }

    private void WriteStrings(IReadOnlyList<string> values)
    {
        for (var i = 0; i < values.Count; i++)
        {
            if (i > 0)
            {
                output.Write(',');
            }

            WriteString(values[i]);
        }
    }

    private void WriteString(string value)
    {
        output.Write('"');
        foreach (var character in value)
        {
            if (character is '"' or '\\')
            {
                output.Write('\\');
                output.Write(character);
            }
            else if (character < ' ')
            {
                output.Write($"\\u{(int)character:x4}");
            }
            else
            {
                output.Write(character);
            }
        }

        output.Write('"');
    }
}
