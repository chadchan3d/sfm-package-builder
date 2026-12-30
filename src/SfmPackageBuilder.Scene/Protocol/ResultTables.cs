namespace SfmPackageBuilder.Scene.Protocol;

/// <summary>
/// Compact staging for one RESULT. Private to the reader until every acceptance condition holds; the same
/// instance then backs the immutable snapshot.
/// </summary>
internal sealed class ResultTables
{
    // Column numbers. Indices refer to rows of the named table; -1 means "none".
    public const int SlotClass = 0, SlotAttribute = 1, SlotType = 2, SlotShape = 3;
    public const int ElementId = 0, ElementState = 1, ElementClass = 2, ElementName = 3, ElementIdentity = 4;
    public const int AttributeElement = 0, AttributeSlot = 1, AttributeState = 2, AttributeLength = 3;
    public const int MapSubject = 0, MapOwn = 1, MapState = 2, MapDeclaration = 3, MapRule = 4, MapReason = 5;
    public const int ContextLane = 0, ContextReachability = 1, ContextContainerState = 2, ContextContainer = 3,
        ContextOwnerState = 4, ContextOwner = 5, ContextMap = 6;
    public const int RelationAttribute = 0, RelationPosition = 1, RelationKind = 2, RelationState = 3, RelationTarget = 4, RelationSet = 5;
    public const int ChannelElement = 0, ChannelTarget = 1, ChannelTargetName = 2, ChannelTargetPosition = 3,
        ChannelTargetState = 4, ChannelTargetAttribute = 5, ChannelLogState = 6, ChannelLog = 7, ChannelSet = 8;
    public const int OccurrenceAttribute = 0, OccurrencePosition = 1, OccurrenceState = 2, OccurrenceValue = 3, OccurrenceSet = 4;
    public const int FindingKind = 0, FindingSubject = 1, FindingIndex = 2, FindingDetail = 3, FindingSet = 4;

    public StringArena Strings { get; } = new();
    public RowTable Slots { get; } = new(4);
    public RowTable Elements { get; } = new(5);
    public RowTable Attributes { get; } = new(4);
    public RowTable Maps { get; } = new(6);
    public RowTable Contexts { get; } = new(7);
    public SegmentedInts SetStarts { get; } = new();
    public SegmentedInts SetItems { get; } = new();
    public RowTable Relations { get; } = new(6);
    public RowTable Channels { get; } = new(9);
    public RowTable Occurrences { get; } = new(5);
    public RowTable Findings { get; } = new(5);

    public long InputLength { get; set; }
    public string InputSha256 { get; set; } = string.Empty;
    public int RootClass { get; set; }
    public int RootName { get; set; }
    public int[] Counts { get; } = new int[6];
    public int ReachableElements { get; set; }
    public int UnreachableElements { get; set; }
    public long DiagnosticBytes { get; set; }
    public byte[] Diagnostics { get; set; } = [];
    public long ReferenceBitBytes { get; set; }

    public int SetCount => (int)SetStarts.Count;

    public long AllocatedBytes => Strings.AllocatedBytes + Slots.AllocatedBytes + Elements.AllocatedBytes
        + Attributes.AllocatedBytes + Maps.AllocatedBytes + Contexts.AllocatedBytes + SetStarts.AllocatedBytes
        + SetItems.AllocatedBytes + Relations.AllocatedBytes + Channels.AllocatedBytes + Occurrences.AllocatedBytes
        + Findings.AllocatedBytes + ReferenceBitBytes + Diagnostics.Length;

    public (long Start, int Length) SetRange(int set)
    {
        long start = SetStarts[set];
        var next = set + 1 < SetCount ? SetStarts[set + 1] : SetItems.Count;
        return (start, (int)(next - start));
    }

    /// <summary>First row whose leading (attribute) column is at least <paramref name="attribute"/>.</summary>
    public static int LowerBound(RowTable table, int attribute)
    {
        int low = 0, high = table.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (table[middle, 0] < attribute)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
