using System.Collections.Immutable;
using System.Text;
using SfmPackageBuilder.Scene.Domain;
using SfmPackageBuilder.Scene.Protocol;
using T = SfmPackageBuilder.Scene.Protocol.ResultTables;

namespace SfmPackageBuilder.Scene.Analysis;

public sealed record SceneElement(int Index, int Id, SceneElementState State, string? ClassName, string? Name, string? Identity);

public sealed record SceneAttribute(
    int Index, int Element, string ClassName, string Name, DmxValueType Type, DmxValueShape Shape, SceneAttributeState State, int? ArrayLength);

/// <param name="Text">String value, or the canonical text of a non-integer value type.</param>
/// <param name="Integer">Int32 value, or 0/1 for a Boolean.</param>
public sealed record SceneOccurrence(
    int Index, int Attribute, int? Position, SceneValueState State, string? Text, int? Integer, int ContextSet);

public sealed record SceneRelation(
    int Index, int Attribute, int? Position, SceneRelationKind Kind, SceneReferenceState State, int? Target, int ContextSet);

public sealed record SceneChannel(
    int Index, int Element, SceneReferenceState TargetState, int? Target, string? TargetAttributeName, int? TargetAttribute,
    int? TargetPosition, SceneReferenceState LogState, int? Log, int ContextSet);

public sealed record SceneMapBinding(
    int Index, SceneMapBindingState State, int? Subject, int? OwnDeclaration, int? Declaration, string? Rule, SceneMapUnknownReason Reason);

public sealed record SceneContext(
    int Index, SceneLane Lane, SceneReachability Reachability, SceneAssociationState ContainerState, int? Container,
    SceneAssociationState OwnerState, int? Owner, int MapBinding);

public sealed record SceneFinding(
    int Index, SceneFindingKind Kind, SceneFindingSubject Subject, int? SubjectIndex, string? Detail, int? ContextSet);

public sealed record SceneStructuralCounts(
    int Elements, int Stubs, int Attributes, int ArrayItems, int References, int Passes, int Reachable, int Unreachable);

/// <summary>
/// The accepted facts of one analysis. Backed directly by the validated compact tables, which nothing else
/// can reach. Objects and strings are created only for the records a caller asks for.
/// </summary>
/// <remarks>
/// Structural facts only. Acceptance does not mean the scene is complete or that every dependency is known.
/// </remarks>
public sealed class SceneAnalysisSnapshot
{
    private readonly T tables;

    internal SceneAnalysisSnapshot(ResultTables tables, WorkerExpectation worker, long revision)
    {
        this.tables = tables;
        Input = new DmxIdentity(tables.InputLength, tables.InputSha256);
        WorkerBuild = worker.WorkerBuild;
        Ruleset = worker.Ruleset;
        Revision = revision;
    }

    public long Revision { get; }
    public int SchemaVersion => WorkerProtocol.SchemaVersion;
    public DmxIdentity Input { get; }
    public string WorkerBuild { get; }
    public string Ruleset { get; }
    public string RootClass => Text(tables.RootClass)!;
    public string? RootName => Text(tables.RootName);

    public SceneStructuralCounts Counts => new(
        tables.Counts[0], tables.Counts[1], tables.Counts[2], tables.Counts[3], tables.Counts[4], tables.Counts[5],
        tables.ReachableElements, tables.UnreachableElements);

    public int ElementCount => tables.Elements.Count;
    public int AttributeCount => tables.Attributes.Count;
    public int OccurrenceCount => tables.Occurrences.Count;
    public int RelationCount => tables.Relations.Count;
    public int ChannelCount => tables.Channels.Count;
    public int MapBindingCount => tables.Maps.Count;
    public int ContextCount => tables.Contexts.Count;
    public int ContextSetCount => tables.SetCount;
    public int FindingCount => tables.Findings.Count;

    /// <summary>Bytes held by this snapshot's tables.</summary>
    public long RetainedBytes => tables.AllocatedBytes;

    /// <summary>All diagnostic text the worker sent; <see cref="Diagnostics"/> keeps the first 64 KiB.</summary>
    public long DiagnosticBytes => tables.DiagnosticBytes;

    public string Diagnostics => Encoding.UTF8.GetString(tables.Diagnostics);

    public SceneElement GetElement(int index)
    {
        Check(index, ElementCount);
        return new(index, tables.Elements[index, T.ElementId], (SceneElementState)tables.Elements[index, T.ElementState],
            Text(tables.Elements[index, T.ElementClass]), Text(tables.Elements[index, T.ElementName]), Text(tables.Elements[index, T.ElementIdentity]));
    }

    public SceneAttribute GetAttribute(int index)
    {
        Check(index, AttributeCount);
        var slot = tables.Attributes[index, T.AttributeSlot];
        return new(index, tables.Attributes[index, T.AttributeElement], Text(tables.Slots[slot, T.SlotClass])!,
            Text(tables.Slots[slot, T.SlotAttribute])!, (DmxValueType)tables.Slots[slot, T.SlotType], (DmxValueShape)tables.Slots[slot, T.SlotShape],
            (SceneAttributeState)tables.Attributes[index, T.AttributeState], Optional(tables.Attributes[index, T.AttributeLength]));
    }

    public SceneOccurrence GetOccurrence(int index)
    {
        Check(index, OccurrenceCount);
        var attribute = tables.Occurrences[index, T.OccurrenceAttribute];
        var state = (SceneValueState)tables.Occurrences[index, T.OccurrenceState];
        var value = tables.Occurrences[index, T.OccurrenceValue];
        var integer = (DmxValueType)tables.Slots[tables.Attributes[attribute, T.AttributeSlot], T.SlotType] is DmxValueType.Int32 or DmxValueType.Boolean;
        return new(index, attribute, Optional(tables.Occurrences[index, T.OccurrencePosition]), state,
            state == SceneValueState.Value && !integer ? Text(value) : null,
            state == SceneValueState.Value && integer ? value : null,
            tables.Occurrences[index, T.OccurrenceSet]);
    }

    public SceneRelation GetRelation(int index)
    {
        Check(index, RelationCount);
        return new(index, tables.Relations[index, T.RelationAttribute], Optional(tables.Relations[index, T.RelationPosition]),
            (SceneRelationKind)tables.Relations[index, T.RelationKind], (SceneReferenceState)tables.Relations[index, T.RelationState],
            Optional(tables.Relations[index, T.RelationTarget]), tables.Relations[index, T.RelationSet]);
    }

    public SceneChannel GetChannel(int index)
    {
        Check(index, ChannelCount);
        return new(index, tables.Channels[index, T.ChannelElement], (SceneReferenceState)tables.Channels[index, T.ChannelTargetState],
            Optional(tables.Channels[index, T.ChannelTarget]), Text(tables.Channels[index, T.ChannelTargetName]),
            Optional(tables.Channels[index, T.ChannelTargetAttribute]), Optional(tables.Channels[index, T.ChannelTargetPosition]),
            (SceneReferenceState)tables.Channels[index, T.ChannelLogState], Optional(tables.Channels[index, T.ChannelLog]),
            tables.Channels[index, T.ChannelSet]);
    }

    public SceneMapBinding GetMapBinding(int index)
    {
        Check(index, MapBindingCount);
        return new(index, (SceneMapBindingState)tables.Maps[index, T.MapState], Optional(tables.Maps[index, T.MapSubject]),
            Optional(tables.Maps[index, T.MapOwn]), Optional(tables.Maps[index, T.MapDeclaration]), Text(tables.Maps[index, T.MapRule]),
            (SceneMapUnknownReason)tables.Maps[index, T.MapReason]);
    }

    public SceneContext GetContext(int index)
    {
        Check(index, ContextCount);
        return new(index, (SceneLane)tables.Contexts[index, T.ContextLane], (SceneReachability)tables.Contexts[index, T.ContextReachability],
            (SceneAssociationState)tables.Contexts[index, T.ContextContainerState], Optional(tables.Contexts[index, T.ContextContainer]),
            (SceneAssociationState)tables.Contexts[index, T.ContextOwnerState], Optional(tables.Contexts[index, T.ContextOwner]),
            tables.Contexts[index, T.ContextMap]);
    }

    /// <summary>The contexts one occurrence, relation, channel or finding applies in.</summary>
    public ImmutableArray<int> GetContextSet(int index)
    {
        Check(index, ContextSetCount);
        var (start, length) = tables.SetRange(index);
        var items = ImmutableArray.CreateBuilder<int>(length);
        for (var i = 0; i < length; i++)
        {
            items.Add(tables.SetItems[start + i]);
        }

        return items.MoveToImmutable();
    }

    public SceneFinding GetFinding(int index)
    {
        Check(index, FindingCount);
        return new(index, (SceneFindingKind)tables.Findings[index, T.FindingKind], (SceneFindingSubject)tables.Findings[index, T.FindingSubject],
            Optional(tables.Findings[index, T.FindingIndex]), Text(tables.Findings[index, T.FindingDetail]), Optional(tables.Findings[index, T.FindingSet]));
    }

    private static void Check(int index, int count) => ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)index, (uint)count, nameof(index));

    private static int? Optional(int value) => value == -1 ? null : value;

    private string? Text(int index) => index == -1 ? null : tables.Strings.Materialize(index);
}
