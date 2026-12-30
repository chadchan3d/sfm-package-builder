using System.Globalization;
using SfmPackageBuilder.Scene.Analysis;

namespace SfmPackageBuilder.SceneWorker.Protocol;

/// <summary>
/// The logical facts of one RESULT, in any order. Handles are positions in these lists; the serializer turns
/// them into canonical wire order.
/// </summary>
internal sealed class ResultDocument
{
    public sealed record Element(int Id, SceneElementState State, string? Class, string? Name, string? Identity);

    public sealed record Attribute(int Element, string Name, DmxValueType Type, DmxValueShape Shape, SceneAttributeState State, int Length);

    public sealed record MapBinding(
        int? Subject, int? Own, SceneMapBindingState State, int? Declaration, string? Rule, SceneMapUnknownReason Reason);

    public sealed record Context(
        SceneLane Lane, SceneReachability Reachability, SceneAssociationState ContainerState, int? Container,
        SceneAssociationState OwnerState, int? Owner, int Map);

    public sealed record Relation(int Attribute, int? Position, SceneRelationKind Kind, SceneReferenceState State, int? Target, int[] Contexts);

    public sealed record Channel(
        int Element, SceneReferenceState TargetState, int? Target, string? TargetName, int? TargetAttribute, int? TargetPosition,
        SceneReferenceState LogState, int? Log, int[] Contexts);

    public sealed record Occurrence(int Attribute, int? Position, SceneValueState State, string? Text, int? Integer, int[] Contexts);

    public sealed record Finding(SceneFindingKind Kind, SceneFindingSubject Subject, int? Index, string? Detail, int[] Contexts);

    public required string RootClass { get; init; }
    public string? RootName { get; init; }
    public int ElementTotal { get; set; }
    public int StubTotal { get; set; }
    public int AttributeTotal { get; set; }
    public int ArrayItemTotal { get; set; }
    public int ReferenceTotal { get; set; }
    public int Passes { get; set; } = 1;
    public int UnreachableTotal { get; set; }

    public List<Element> Elements { get; } = [];
    public List<Attribute> Attributes { get; } = [];
    public List<MapBinding> Maps { get; } = [];
    public List<Context> Contexts { get; } = [];
    public List<Relation> Relations { get; } = [];
    public List<Channel> Channels { get; } = [];
    public List<Occurrence> Occurrences { get; } = [];
    public List<Finding> Findings { get; } = [];
    public List<string> Diagnostics { get; } = [];

    public static int Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return list.Count - 1;
    }

    /// <summary>Canonical text for value types that JSON integers and strings cannot carry exactly.</summary>
    public static string CanonicalText(params ReadOnlySpan<float> components)
    {
        var parts = new string[components.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = components[i].ToString("R", CultureInfo.InvariantCulture);
        }

        return string.Join(' ', parts);
    }
}
