using System.Text;
using SfmPackageBuilder.Scene.Analysis;
using T = SfmPackageBuilder.Scene.Protocol.ResultTables;

namespace SfmPackageBuilder.Scene.Protocol;

/// <summary>What the host requires the bundled worker to report about itself.</summary>
/// <param name="QualifiedMapRules">
/// Map-inheritance rules the host accepts. Production has none: Stage 1 defines no SFM inheritance rule.
/// </param>
internal sealed record WorkerExpectation(string WorkerBuild, string Ruleset, IReadOnlySet<string> QualifiedMapRules)
{
    public static WorkerExpectation Bundled { get; } =
        new(WorkerProtocol.WorkerBuild, WorkerProtocol.Ruleset, new HashSet<string>(StringComparer.Ordinal));
}

/// <summary>Reads and validates one complete worker stream in a single forward pass.</summary>
internal sealed class ResultReader(
    WorkerOutputReader input, WorkerExpectation expected, InputIdentityCheck identity, Action<byte>? phaseReported = null)
{
    private const int RetainedDiagnosticBytes = 64 * 1024;
    private const int MaximumRuleNameBytes = 256; // comparison only; longer names cannot be qualified
    private readonly T tables = new();
    private ReferenceBits stringBits = null!;
    private ReferenceBits slotBits = null!;
    private ReferenceBits elementBits = null!;
    private ReferenceBits mapBits = null!;
    private ReferenceBits contextBits = null!;
    private ReferenceBits setBits = null!;

    public ResultTables Read()
    {
        byte lastPhase = 0;
        while (true)
        {
            var (type, length) = input.ReadFrameHeader();
            if (type == WorkerProtocol.PhaseFrame)
            {
                Require(length == 1, "phase-length");
                input.BeginRegion(length, hashContent: false);
                var phase = input.Next();
                input.EndRegion();
                Require(phase > lastPhase && phase <= WorkerProtocol.PhaseTraversed, "phase-order");
                lastPhase = phase;
                phaseReported?.Invoke(phase);
                continue;
            }

            Require(type == WorkerProtocol.ResultFrame, "frame-order");
            input.BeginRegion(length, hashContent: true);
            ReadResult();
            input.EndRegion();
            break;
        }

        var resultHash = input.FinishHash();
        CheckDeferredRules();

        var (endType, endLength) = input.ReadFrameHeader();
        Require(endType == WorkerProtocol.EndFrame, "frame-order");
        Require(endLength == WorkerProtocol.EndPayloadLength, "end-length");
        input.BeginRegion(endLength, hashContent: false);
        Span<byte> payload = stackalloc byte[WorkerProtocol.EndPayloadLength];
        input.ReadExactly(payload);
        input.EndRegion();
        Require(payload[..WorkerProtocol.HashLength].SequenceEqual(resultHash), "end-hash");
        Require(
            System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(payload[WorkerProtocol.HashLength..]) == (ulong)tables.Occurrences.Count,
            "end-count");
        input.ExpectEndOfStream();
        return tables;
    }

    private static void Require(bool condition, string code)
    {
        if (!condition)
        {
            throw new ProtocolViolationException(code);
        }
    }

    private static bool InRange(int value, int count) => (uint)value < (uint)count;

    private static bool Known<TEnum>(int value) where TEnum : struct, Enum => EnumRange<TEnum>.Contains(value);

    private void ReadResult()
    {
        input.ExpectLiteral("{\"schemaVersion\":"u8);
        Require(input.ReadInt32() == WorkerProtocol.SchemaVersion, "schema-version");
        input.ExpectLiteral(",\"workerBuild\":"u8);
        ExpectString(expected.WorkerBuild, "worker-build");
        input.ExpectLiteral(",\"ruleset\":"u8);
        ExpectString(expected.Ruleset, "worker-ruleset");
        ReadInputIdentity();
        input.ExpectLiteral("},\"document\":{\"encoding\":\"binary\",\"encodingVersion\":5,\"format\":\"sfm_session\",\"formatVersion\":20,\"rootClass\":"u8, "document-profile");
        tables.RootClass = input.ReadInt32();
        input.ExpectLiteral(",\"rootName\":"u8);
        tables.RootName = input.ReadInt32();
        ReadCounts();
        input.ExpectLiteral(",\"strings\":["u8);
        ReadList(ReadStringEntry);
        stringBits = NewBits(tables.Strings.Count);
        UseString(tables.RootClass, optional: false);
        UseString(tables.RootName, optional: true);
        input.ExpectLiteral(",\"slots\":["u8);
        ReadList(ReadSlot);
        slotBits = NewBits(tables.Slots.Count);
        ReadContexts();
        input.ExpectLiteral(",\"occurrences\":["u8);
        ReadList(ReadOccurrence);
        input.ExpectLiteral(",\"findings\":["u8);
        ReadList(ReadFinding);
        input.ExpectLiteral(",\"diagnostics\":["u8);
        ReadDiagnostics();
        input.Expect((byte)'}');
    }

    /// <summary>
    /// Every byte is checked as it arrives, so a contradiction counts even if the stream ends on the next byte,
    /// and a number or hash that is merely cut short is not mistaken for one.
    /// </summary>
    private void ReadInputIdentity()
    {
        input.ExpectLiteral(",\"input\":{\"length\":"u8);
        input.ExpectLiteral(Encoding.ASCII.GetBytes(identity.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)), InputIdentityCheck.Mismatch);
        Require(input.Peek() is not (>= (byte)'0' and <= (byte)'9'), InputIdentityCheck.Mismatch);
        input.ExpectLiteral(",\"sha256\":\""u8);
        Span<byte> digits = stackalloc byte[2 * WorkerProtocol.HashLength];
        foreach (ref var digit in digits)
        {
            digit = input.Next();
            Require(digit is (>= (byte)'0' and <= (byte)'9') or (>= (byte)'A' and <= (byte)'F'), "input-hash");
            Require(identity.AddReported(digit), InputIdentityCheck.Mismatch);
        }

        Require(input.Next() == (byte)'"', "input-hash");
        tables.InputLength = identity.Length;
        tables.InputSha256 = Encoding.ASCII.GetString(digits);
    }

    private void ReadCounts()
    {
        ReadOnlySpan<string> names = ["elements", "stubs", "attributes", "arrayItems", "references", "passes"];
        for (var i = 0; i < names.Length; i++)
        {
            input.ExpectLiteral(i == 0 ? "},\"counts\":{\""u8 : ",\""u8);
            input.ExpectLiteral(Encoding.ASCII.GetBytes(names[i]));
            input.ExpectLiteral("\":"u8);
            tables.Counts[i] = input.ReadInt32();
            Require(tables.Counts[i] >= 0, "count-negative");
        }

        input.ExpectLiteral("},\"reachability\":{\"reachable\":"u8);
        tables.ReachableElements = input.ReadInt32();
        input.ExpectLiteral(",\"unreachable\":"u8);
        tables.UnreachableElements = input.ReadInt32();
        input.Expect((byte)'}');
        Require(tables.Counts[0] >= 1 && tables.Counts[1] <= tables.Counts[0], "count-inconsistent");
        Require(
            tables.ReachableElements >= 0 && tables.UnreachableElements >= 0
            && (long)tables.ReachableElements + tables.UnreachableElements == tables.Counts[0],
            "reachability-inconsistent");
    }

    private void ReadList(Action readItem)
    {
        if (input.Peek() == (byte)']')
        {
            input.Next();
            return;
        }

        while (true)
        {
            readItem();
            var separator = input.Next();
            if (separator == (byte)']')
            {
                return;
            }

            Require(separator == (byte)',', "json-structure");
        }
    }

    private void ReadRow(Span<int> row)
    {
        input.Expect((byte)'[');
        for (var i = 0; i < row.Length; i++)
        {
            if (i > 0)
            {
                input.Expect((byte)',');
            }

            row[i] = input.ReadInt32();
        }

        input.Expect((byte)']');
    }

    private static void RequireAscending(RowTable table, ReadOnlySpan<int> key, string code) =>
        Require(table.Count == 0 || table.CompareLastRowTo(key) < 0, code);

    private void ReadStringEntry()
    {
        tables.Strings.BeginString();
        input.ReadString(tables.Strings.Append);
        var last = tables.Strings.Count - 1;
        Require(last == 0 || tables.Strings.CompareAdjacent(last - 1) < 0, "string-order");
    }

    private void ReadSlot()
    {
        Span<int> row = stackalloc int[4];
        ReadRow(row);
        UseString(row[T.SlotClass], optional: false);
        UseString(row[T.SlotAttribute], optional: false);
        Require(tables.Strings.LengthOf(row[T.SlotClass]) > 0 && tables.Strings.LengthOf(row[T.SlotAttribute]) > 0, "slot-name");
        Require(Known<DmxValueType>(row[T.SlotType]) && Known<DmxValueShape>(row[T.SlotShape]), "slot-type");
        Require((row[T.SlotType] == 0) == (row[T.SlotShape] == 0), "slot-shape");
        RequireAscending(tables.Slots, row, "slot-order");
        tables.Slots.Add(row);
    }

    private void ReadContexts()
    {
        input.ExpectLiteral(",\"contexts\":{\"elements\":["u8);
        ReadList(ReadElement);
        elementBits = NewBits(tables.Elements.Count);
        input.ExpectLiteral(",\"attributes\":["u8);
        ReadList(ReadAttribute);
        input.ExpectLiteral(",\"maps\":["u8);
        ReadList(ReadMap);
        mapBits = NewBits(tables.Maps.Count);
        input.ExpectLiteral(",\"records\":["u8);
        ReadList(ReadContext);
        contextBits = NewBits(tables.Contexts.Count);
        input.ExpectLiteral(",\"sets\":["u8);
        ReadList(ReadSet);
        setBits = NewBits(tables.SetCount);
        input.ExpectLiteral(",\"relations\":["u8);
        ReadList(ReadRelation);
        input.ExpectLiteral(",\"channels\":["u8);
        ReadList(ReadChannel);
        input.Expect((byte)'}');
    }

    private void ReadElement()
    {
        Span<int> row = stackalloc int[5];
        ReadRow(row);
        Require(InRange(row[T.ElementId], tables.Counts[0]), "element-id");
        RequireAscending(tables.Elements, row[..1], "element-order");
        Require(Known<SceneElementState>(row[T.ElementState]), "element-state");
        var stub = row[T.ElementState] == (int)SceneElementState.Stub;
        UseString(row[T.ElementClass], optional: stub);
        Require(!stub || (row[T.ElementClass] < 0 && row[T.ElementName] < 0), "element-stub");
        UseString(row[T.ElementName], optional: true);
        UseString(row[T.ElementIdentity], optional: true);
        tables.Elements.Add(row);
        Require(tables.Elements.Count <= tables.Counts[0], "element-count");
    }

    private void ReadAttribute()
    {
        Span<int> row = stackalloc int[4];
        ReadRow(row);
        UseElement(row[T.AttributeElement], SceneElementState.Concrete);
        var slot = row[T.AttributeSlot];
        Require(InRange(slot, tables.Slots.Count), "attribute-slot");
        slotBits.Set(slot);
        Require(tables.Slots[slot, T.SlotClass] == tables.Elements[row[T.AttributeElement], T.ElementClass], "attribute-class");
        RequireAscending(tables.Attributes, row[..2], "attribute-order");
        if (tables.Attributes.Count > 0)
        {
            // Slots are sorted by class, name and type, so a second type for one name is adjacent.
            var previous = tables.Attributes.Count - 1;
            Require(
                tables.Attributes[previous, T.AttributeElement] != row[T.AttributeElement]
                || tables.Slots[tables.Attributes[previous, T.AttributeSlot], T.SlotAttribute] != tables.Slots[slot, T.SlotAttribute],
                "attribute-duplicate");
        }

        Require(Known<SceneAttributeState>(row[T.AttributeState]), "attribute-state");
        var state = (SceneAttributeState)row[T.AttributeState];
        var shape = (DmxValueShape)tables.Slots[slot, T.SlotShape];
        var lengthIsValid = state == SceneAttributeState.Present && shape == DmxValueShape.Array
            ? InRange(row[T.AttributeLength], int.MaxValue) && row[T.AttributeLength] <= tables.Counts[3]
            : row[T.AttributeLength] == -1;
        Require(lengthIsValid, "attribute-length");
        Require(state != SceneAttributeState.Present || shape != DmxValueShape.Unknown, "attribute-type");
        Require(state != SceneAttributeState.Absent || shape == DmxValueShape.Unknown, "attribute-type");
        tables.Attributes.Add(row);
    }

    private void ReadMap()
    {
        Span<int> row = stackalloc int[6];
        ReadRow(row);
        RequireAscending(tables.Maps, row, "map-order");
        Require(Known<SceneMapBindingState>(row[T.MapState]) && Known<SceneMapUnknownReason>(row[T.MapReason]), "map-state");
        var state = (SceneMapBindingState)row[T.MapState];
        if (row[T.MapSubject] == -1)
        {
            Require(state == SceneMapBindingState.Unknown && row[T.MapOwn] == -1, "map-subject");
        }
        else
        {
            UseElement(row[T.MapSubject], SceneElementState.Concrete);
            Require(AttributeBelongsTo(row[T.MapOwn], row[T.MapSubject]), "map-own-declaration");
        }

        UseString(row[T.MapRule], optional: true);
        switch (state)
        {
            case SceneMapBindingState.Explicit:
                Require(row[T.MapDeclaration] == row[T.MapOwn] && row[T.MapRule] == -1 && row[T.MapReason] == 0, "map-explicit");
                break;
            case SceneMapBindingState.Inherited:
                Require(
                    InRange(row[T.MapDeclaration], tables.Attributes.Count)
                    && tables.Attributes[row[T.MapDeclaration], T.AttributeElement] != row[T.MapSubject]
                    && row[T.MapRule] >= 0 && row[T.MapReason] == 0,
                    "map-inherited");
                Require(
                    tables.Strings.LengthOf(row[T.MapRule]) <= MaximumRuleNameBytes
                    && expected.QualifiedMapRules.Contains(tables.Strings.Materialize(row[T.MapRule])),
                    "map-rule-unqualified");
                break;
            default:
                Require(row[T.MapDeclaration] == -1 && row[T.MapRule] == -1 && row[T.MapReason] != 0, "map-unknown");
                break;
        }

        tables.Maps.Add(row);
    }

    private void ReadContext()
    {
        Span<int> row = stackalloc int[7];
        ReadRow(row);
        RequireAscending(tables.Contexts, row, "context-order");
        Require(Known<SceneLane>(row[T.ContextLane]) && Known<SceneReachability>(row[T.ContextReachability]), "context-kind");
        var lane = (SceneLane)row[T.ContextLane];
        var reachability = (SceneReachability)row[T.ContextReachability];
        Require(
            lane switch
            {
                SceneLane.Unreachable => reachability == SceneReachability.Unreachable,
                SceneLane.Unknown => reachability != SceneReachability.Unreachable,
                _ => reachability == SceneReachability.Reachable
            },
            "context-reachability");
        UseAssociation(row[T.ContextContainerState], row[T.ContextContainer]);
        UseAssociation(row[T.ContextOwnerState], row[T.ContextOwner]);
        Require(
            lane is not (SceneLane.ActiveTimelineShot or SceneLane.ActiveClipOutsideShot or SceneLane.Bin)
            || row[T.ContextContainerState] != (int)SceneAssociationState.None,
            "context-container");
        Require(InRange(row[T.ContextMap], tables.Maps.Count), "context-map");
        mapBits.Set(row[T.ContextMap]);
        tables.Contexts.Add(row);
    }

    private void ReadSet()
    {
        input.Expect((byte)'[');
        var start = tables.SetItems.Count;
        var previous = -1;
        while (true)
        {
            var context = input.ReadInt32();
            Require(InRange(context, tables.Contexts.Count) && context > previous, "set-item");
            contextBits.Set(context);
            tables.SetItems.Add(context);
            previous = context;
            var separator = input.Next();
            if (separator == (byte)']')
            {
                break;
            }

            Require(separator == (byte)',', "json-structure");
        }

        tables.SetStarts.Add(checked((int)start));
        Require(tables.SetCount == 1 || CompareLastSets() < 0, "set-order");
    }

    private int CompareLastSets()
    {
        var (a, lengthA) = tables.SetRange(tables.SetCount - 2);
        var (b, lengthB) = tables.SetRange(tables.SetCount - 1);
        for (var i = 0; i < Math.Min(lengthA, lengthB); i++)
        {
            var order = tables.SetItems[a + i].CompareTo(tables.SetItems[b + i]);
            if (order != 0)
            {
                return order;
            }
        }

        return lengthA.CompareTo(lengthB);
    }

    private void ReadRelation()
    {
        Span<int> row = stackalloc int[6];
        ReadRow(row);
        RequireAscending(tables.Relations, row[..2], "relation-order");
        var valueAllowed = CheckPosition(row[T.RelationAttribute], row[T.RelationPosition]);
        var type = SlotOf(row[T.RelationAttribute], T.SlotType);
        Require(type == (int)DmxValueType.Element || (!valueAllowed && type == 0), "relation-type");
        Require(Known<SceneRelationKind>(row[T.RelationKind]) && Known<SceneReferenceState>(row[T.RelationState]), "relation-kind");
        var state = (SceneReferenceState)row[T.RelationState];
        Require(state != SceneReferenceState.Unsupported, "relation-kind");
        Require(valueAllowed || state == SceneReferenceState.Unresolved, "relation-state");
        UseReference(state, row[T.RelationTarget], "relation-target");
        UseSet(row[T.RelationSet]);
        tables.Relations.Add(row);
        Require(tables.Relations.Count <= tables.Counts[4], "relation-count");
    }

    private void ReadChannel()
    {
        Span<int> row = stackalloc int[9];
        ReadRow(row);
        RequireAscending(tables.Channels, row[..4], "channel-order");
        UseElement(row[T.ChannelElement], SceneElementState.Concrete);
        Require(Known<SceneReferenceState>(row[T.ChannelTargetState]) && Known<SceneReferenceState>(row[T.ChannelLogState]), "channel-kind");
        var state = (SceneReferenceState)row[T.ChannelTargetState];
        if (state == SceneReferenceState.Unsupported)
        {
            Require(row[T.ChannelTarget] >= -1, "channel-target");
            if (row[T.ChannelTarget] >= 0)
            {
                UseElement(row[T.ChannelTarget], null);
            }
        }
        else
        {
            UseReference(state, row[T.ChannelTarget], "channel-target");
        }

        // The recorded selector (name, then position) is a fact of its own in every state. A link is a separate claim.
        var name = row[T.ChannelTargetName];
        var position = row[T.ChannelTargetPosition];
        UseString(name, optional: state != SceneReferenceState.Concrete);
        Require(position >= -1 && (position == -1 || name >= 0), "channel-selector");
        var attribute = row[T.ChannelTargetAttribute];
        if (attribute != -1)
        {
            Require(
                state == SceneReferenceState.Concrete && AttributeBelongsTo(attribute, row[T.ChannelTarget])
                && SlotOf(attribute, T.SlotAttribute) == name,
                "channel-attribute");
        }

        if (position >= 0 && state == SceneReferenceState.Concrete)
        {
            // Known facts about the attribute bind the position even when the row does not claim the link.
            var known = attribute != -1 ? attribute : FindAttribute(row[T.ChannelTarget], name);
            if (known >= 0)
            {
                var shape = SlotOf(known, T.SlotShape);
                var length = tables.Attributes[known, T.AttributeLength];
                Require(shape != (int)DmxValueShape.Scalar && (length == -1 || position < length), "channel-position");
                Require(attribute == -1 || length >= 0, "channel-position"); // an unknown extent cannot certify an item
            }
        }

        Require(row[T.ChannelLogState] != (int)SceneReferenceState.Unsupported, "channel-kind");
        UseReference((SceneReferenceState)row[T.ChannelLogState], row[T.ChannelLog], "channel-log");
        UseSet(row[T.ChannelSet]);
        tables.Channels.Add(row);
    }

    private void ReadOccurrence()
    {
        Span<int> row = stackalloc int[5];
        ReadRow(row);
        RequireAscending(tables.Occurrences, row[..2], "occurrence-order");
        var valueAllowed = CheckPosition(row[T.OccurrenceAttribute], row[T.OccurrencePosition]);
        var type = (DmxValueType)SlotOf(row[T.OccurrenceAttribute], T.SlotType);
        Require(type != DmxValueType.Element && Known<SceneValueState>(row[T.OccurrenceState]), "occurrence-kind");
        if (row[T.OccurrenceState] == (int)SceneValueState.Value)
        {
            Require(valueAllowed && type != DmxValueType.Binary, "occurrence-state");
            if (type == DmxValueType.Boolean)
            {
                Require(row[T.OccurrenceValue] is 0 or 1, "occurrence-value");
            }
            else if (type != DmxValueType.Int32)
            {
                UseString(row[T.OccurrenceValue], optional: false);
            }
        }
        else
        {
            Require(row[T.OccurrenceValue] == -1, "occurrence-value");
            Require(valueAllowed || row[T.OccurrenceState] != (int)SceneValueState.NotCarried, "occurrence-state");
        }

        UseSet(row[T.OccurrenceSet]);
        tables.Occurrences.Add(row);
    }

    private void ReadFinding()
    {
        Span<int> row = stackalloc int[5];
        ReadRow(row);
        RequireAscending(tables.Findings, row, "finding-order");
        Require(Known<SceneFindingKind>(row[T.FindingKind]) && Known<SceneFindingSubject>(row[T.FindingSubject]), "finding-kind");
        var kind = (SceneFindingKind)row[T.FindingKind];
        var subject = (SceneFindingSubject)row[T.FindingSubject];
        var index = row[T.FindingIndex];
        UseString(row[T.FindingDetail], optional: kind != SceneFindingKind.Unsupported);
        if (subject == SceneFindingSubject.Document)
        {
            Require(index == -1 && row[T.FindingSet] == -1 && kind == SceneFindingKind.Unsupported, "finding-subject");
        }
        else
        {
            var count = subject switch
            {
                SceneFindingSubject.Element => tables.Elements.Count,
                SceneFindingSubject.Attribute => tables.Attributes.Count,
                SceneFindingSubject.Occurrence => tables.Occurrences.Count,
                SceneFindingSubject.Relation => tables.Relations.Count,
                SceneFindingSubject.Channel => tables.Channels.Count,
                _ => tables.Maps.Count
            };
            Require(InRange(index, count), "finding-subject");
            UseSet(row[T.FindingSet]);
            Require(FindingMatches(kind, subject, index), "finding-inconsistent");
            if (subject == SceneFindingSubject.Element)
            {
                elementBits.Set(index);
            }
            else if (subject == SceneFindingSubject.MapBinding)
            {
                mapBits.Set(index);
            }
        }

        tables.Findings.Add(row);
    }

    private bool FindingMatches(SceneFindingKind kind, SceneFindingSubject subject, int index)
    {
        var attribute = subject switch
        {
            SceneFindingSubject.Attribute => index,
            SceneFindingSubject.Occurrence => tables.Occurrences[index, T.OccurrenceAttribute],
            _ => -1
        };
        var attributeState = attribute < 0 ? default : (SceneAttributeState)tables.Attributes[attribute, T.AttributeState];
        var valueState = subject == SceneFindingSubject.Occurrence ? (SceneValueState)tables.Occurrences[index, T.OccurrenceState] : default;
        return kind switch
        {
            SceneFindingKind.Stub => subject == SceneFindingSubject.Element
                && tables.Elements[index, T.ElementState] == (int)SceneElementState.Stub,
            SceneFindingKind.UnqualifiedBinary => attribute >= 0 && SlotOf(attribute, T.SlotType) == (int)DmxValueType.Binary,
            SceneFindingKind.UnclassifiedString => attribute >= 0 && SlotOf(attribute, T.SlotType) == (int)DmxValueType.String,
            SceneFindingKind.DamagedValue => attributeState == SceneAttributeState.Damaged || valueState == SceneValueState.Damaged,
            SceneFindingKind.Indeterminate => subject switch
            {
                SceneFindingSubject.Attribute => attributeState == SceneAttributeState.Indeterminate,
                SceneFindingSubject.Occurrence => valueState == SceneValueState.Indeterminate,
                SceneFindingSubject.Relation => tables.Relations[index, T.RelationKind] == 0
                    || tables.Relations[index, T.RelationState] == (int)SceneReferenceState.Unresolved,
                SceneFindingSubject.Channel => tables.Channels[index, T.ChannelTargetState] >= (int)SceneReferenceState.Unresolved
                    || tables.Channels[index, T.ChannelLogState] == (int)SceneReferenceState.Unresolved,
                SceneFindingSubject.MapBinding => tables.Maps[index, T.MapState] == (int)SceneMapBindingState.Unknown,
                _ => false
            },
            _ => true
        };
    }

    private void ReadDiagnostics()
    {
        var retained = new MemoryStream();
        ReadList(() =>
        {
            input.ReadString(piece =>
            {
                tables.DiagnosticBytes += piece.Length;
                var room = RetainedDiagnosticBytes - (int)retained.Length;
                retained.Write(piece[..Math.Min(room, piece.Length)]);
            });
            if (retained.Length < RetainedDiagnosticBytes)
            {
                retained.WriteByte((byte)'\n');
            }
        });
        var text = retained.GetBuffer().AsSpan(0, (int)retained.Length);
        tables.Diagnostics = (retained.Length < RetainedDiagnosticBytes ? text : Utf8.WithoutPartialEnd(text)).ToArray();
    }

    /// <summary>Rules that need complete tables. They read staging only, never the serialized RESULT again.</summary>
    private void CheckDeferredRules()
    {
        int stubs = 0, attributesPresent = 0;
        for (var i = 0; i < tables.Elements.Count; i++)
        {
            CheckAbort(i);
            stubs += tables.Elements[i, T.ElementState] == (int)SceneElementState.Stub ? 1 : 0;
        }

        for (var i = 0; i < tables.Attributes.Count; i++)
        {
            CheckAbort(i);
            attributesPresent += tables.Attributes[i, T.AttributeState] != (int)SceneAttributeState.Absent ? 1 : 0;
        }

        Require(stubs <= tables.Counts[1] && attributesPresent <= tables.Counts[2], "count-inconsistent");
        for (var i = 0; i < tables.Maps.Count; i++)
        {
            CheckAbort(i);
            CheckMapEvidence(i);
        }

        Require(stringBits.AllSet, "string-unreferenced");
        Require(slotBits.AllSet, "slot-unreferenced");
        Require(elementBits.AllSet, "element-unreferenced");
        Require(mapBits.AllSet, "map-unreferenced");
        Require(contextBits.AllSet, "context-unreferenced");
        Require(setBits.AllSet, "context-set-unreferenced");
    }

    private void CheckMapEvidence(int map)
    {
        var state = (SceneMapBindingState)tables.Maps[map, T.MapState];
        var own = tables.Maps[map, T.MapOwn];
        if (state != SceneMapBindingState.Unknown)
        {
            Require(DeclarationText(tables.Maps[map, T.MapDeclaration]) > 0, "map-evidence");
        }

        if (state == SceneMapBindingState.Inherited)
        {
            // The subject's own declaration must not contradict inheritance.
            Require(DeclarationText(own) <= 0, "map-evidence");
        }

        if (state == SceneMapBindingState.Unknown && own >= 0)
        {
            var attributeState = (SceneAttributeState)tables.Attributes[own, T.AttributeState];
            Require(
                (SceneMapUnknownReason)tables.Maps[map, T.MapReason] switch
                {
                    SceneMapUnknownReason.EmptyDeclaration => DeclarationText(own) == 0,
                    SceneMapUnknownReason.MissingDeclaration => attributeState == SceneAttributeState.Absent,
                    SceneMapUnknownReason.IndeterminateDeclaration => DeclarationText(own) < 0 && attributeState != SceneAttributeState.Absent,
                    _ => true
                },
                "map-evidence");
        }
    }

    /// <summary>Length of a scalar string declaration, or -1 when it has no established value.</summary>
    private int DeclarationText(int attribute)
    {
        var row = T.LowerBound(tables.Occurrences, attribute);
        return row < tables.Occurrences.Count
            && tables.Occurrences[row, T.OccurrenceAttribute] == attribute
            && tables.Occurrences[row, T.OccurrencePosition] == -1
            && tables.Occurrences[row, T.OccurrenceState] == (int)SceneValueState.Value
            && SlotOf(attribute, T.SlotType) == (int)DmxValueType.String
                ? tables.Strings.LengthOf(tables.Occurrences[row, T.OccurrenceValue])
                : -1;
    }

    private void CheckAbort(int iteration)
    {
        if ((iteration & 0xFFFF) == 0)
        {
            input.Abort.ThrowIfCancellationRequested();
        }
    }

    private int SlotOf(int attribute, int column) => tables.Slots[tables.Attributes[attribute, T.AttributeSlot], column];

    /// <summary>The element's attribute row with this name, or -1. Rows are sorted by element, then attribute name.</summary>
    private int FindAttribute(int element, int name)
    {
        int low = 0, high = tables.Attributes.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            var owner = tables.Attributes[middle, T.AttributeElement];
            if (owner < element || (owner == element && SlotOf(middle, T.SlotAttribute) < name))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low < tables.Attributes.Count && tables.Attributes[low, T.AttributeElement] == element && SlotOf(low, T.SlotAttribute) == name ? low : -1;
    }

    private bool AttributeBelongsTo(int attribute, int element) =>
        InRange(attribute, tables.Attributes.Count) && tables.Attributes[attribute, T.AttributeElement] == element;

    /// <summary>Checks shape and bounds. Returns false when the attribute itself has no readable value.</summary>
    private bool CheckPosition(int attribute, int position)
    {
        Require(InRange(attribute, tables.Attributes.Count), "attribute-index");
        var state = (SceneAttributeState)tables.Attributes[attribute, T.AttributeState];
        Require(state != SceneAttributeState.Absent, "attribute-absent");
        var array = state == SceneAttributeState.Present && SlotOf(attribute, T.SlotShape) == (int)DmxValueShape.Array;
        Require(array ? InRange(position, tables.Attributes[attribute, T.AttributeLength]) : position == -1, "array-position");
        return state == SceneAttributeState.Present;
    }

    private void UseString(int index, bool optional)
    {
        if (optional && index == -1)
        {
            return;
        }

        Require(InRange(index, tables.Strings.Count), "string-index");
        stringBits.Set(index);
    }

    private void UseElement(int index, SceneElementState? state)
    {
        Require(InRange(index, tables.Elements.Count), "element-index");
        Require(state is null || tables.Elements[index, T.ElementState] == (int)state, "element-kind");
        elementBits.Set(index);
    }

    private void UseReference(SceneReferenceState state, int target, string code)
    {
        if (state is SceneReferenceState.Concrete or SceneReferenceState.Stub)
        {
            UseElement(target, state == SceneReferenceState.Concrete ? SceneElementState.Concrete : SceneElementState.Stub);
        }
        else
        {
            Require(target == -1, code);
        }
    }

    private void UseAssociation(int state, int element)
    {
        Require(Known<SceneAssociationState>(state), "context-kind");
        if (state == (int)SceneAssociationState.Known)
        {
            UseElement(element, SceneElementState.Concrete);
        }
        else
        {
            Require(element == -1, "context-association");
        }
    }

    private void UseSet(int set)
    {
        Require(InRange(set, tables.SetCount), "context-missing");
        setBits.Set(set);
    }

    private ReferenceBits NewBits(int count)
    {
        var bits = new ReferenceBits(count);
        tables.ReferenceBitBytes += bits.AllocatedBytes;
        return bits;
    }

    private void ExpectString(string value, string code)
    {
        if (!string.Equals(ReadBoundedString(Encoding.UTF8.GetByteCount(value), code), value, StringComparison.Ordinal))
        {
            throw new ProtocolViolationException(code);
        }
    }

    private string ReadBoundedString(int maximumBytes, string code)
    {
        var bytes = new MemoryStream(maximumBytes);
        input.ReadString(piece =>
        {
            Require(bytes.Length + piece.Length <= maximumBytes, code);
            bytes.Write(piece);
        });
        return Encoding.UTF8.GetString(bytes.GetBuffer(), 0, (int)bytes.Length);
    }

    private static class EnumRange<TEnum> where TEnum : struct, Enum
    {
        private static readonly int Minimum = Enum.GetValues<TEnum>().Min(value => Convert.ToInt32(value));
        private static readonly int Maximum = Enum.GetValues<TEnum>().Max(value => Convert.ToInt32(value));

        // Every wire enum is contiguous (asserted by the protocol tests).
        public static bool Contains(int value) => value >= Minimum && value <= Maximum;
    }
}
