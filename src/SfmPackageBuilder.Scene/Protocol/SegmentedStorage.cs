namespace SfmPackageBuilder.Scene.Protocol;

/// <summary>Append-only integers in fixed segments. Growth never copies earlier data.</summary>
internal sealed class SegmentedInts
{
    private const int Shift = 16;
    private const int SegmentLength = 1 << Shift;
    public const int SegmentBytes = SegmentLength * sizeof(int);
    private readonly List<int[]> segments = [];

    public long Count { get; private set; }

    public long AllocatedBytes => (long)segments.Count * SegmentBytes;

    public int this[long index]
    {
        get => segments[(int)(index >> Shift)][(int)(index & (SegmentLength - 1))];
        set => segments[(int)(index >> Shift)][(int)(index & (SegmentLength - 1))] = value;
    }

    public void Add(int value)
    {
        var offset = (int)(Count & (SegmentLength - 1));
        if (offset == 0)
        {
            segments.Add(new int[SegmentLength]);
        }

        segments[^1][offset] = value;
        Count++;
    }
}

/// <summary>Fixed-width integer rows.</summary>
internal sealed class RowTable(int width)
{
    private readonly SegmentedInts cells = new();

    public int Width { get; } = width;

    public int Count { get; private set; }

    public long AllocatedBytes => cells.AllocatedBytes;

    public int this[int row, int column] => cells[(long)row * Width + column];

    public void Add(ReadOnlySpan<int> row)
    {
        foreach (var cell in row)
        {
            cells.Add(cell);
        }

        Count++;
    }

    public int CompareLastRowTo(ReadOnlySpan<int> next)
    {
        var start = (long)(Count - 1) * Width;
        for (var i = 0; i < next.Length; i++)
        {
            var order = cells[start + i].CompareTo(next[i]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }
}

/// <summary>One "was referenced" bit per table entry, sized only from validated rows.</summary>
internal sealed class ReferenceBits
{
    private readonly SegmentedInts words = new();
    private long unset;

    public ReferenceBits(int count)
    {
        for (var i = 0L; i < ((long)count + 31) / 32; i++)
        {
            words.Add(0);
        }

        unset = count;
    }

    public bool AllSet => unset == 0;

    public long AllocatedBytes => words.AllocatedBytes;

    public void Set(int index)
    {
        var word = words[index >> 5];
        var bit = 1 << (index & 31);
        if ((word & bit) == 0)
        {
            words[index >> 5] = word | bit;
            unset--;
        }
    }
}

/// <summary>UTF-8 text in fixed segments with one start offset per string.</summary>
internal sealed class StringArena
{
    private const int Shift = 20;
    public const int SegmentBytes = 1 << Shift;
    private readonly List<byte[]> segments = [];
    private readonly SegmentedInts starts = new();
    private long length;

    public int Count => (int)starts.Count;

    public long AllocatedBytes => (long)segments.Count * SegmentBytes + starts.AllocatedBytes;

    public void BeginString() => starts.Add(checked((int)length));

    public void Append(ReadOnlySpan<byte> bytes)
    {
        while (!bytes.IsEmpty)
        {
            var offset = (int)(length & (SegmentBytes - 1));
            if (offset == 0)
            {
                segments.Add(GC.AllocateUninitializedArray<byte>(SegmentBytes));
            }

            var count = Math.Min(bytes.Length, SegmentBytes - offset);
            bytes[..count].CopyTo(segments[^1].AsSpan(offset));
            bytes = bytes[count..];
            length += count;
        }
    }

    public int LengthOf(int index) => (int)((index + 1 < Count ? starts[index + 1] : length) - starts[index]);

    public int CompareAdjacent(int left)
    {
        long a = starts[left], b = starts[left + 1];
        int remainingA = LengthOf(left), remainingB = LengthOf(left + 1);
        while (remainingA > 0 && remainingB > 0)
        {
            ReadOnlySpan<byte> x = Chunk(a, remainingA), y = Chunk(b, remainingB);
            var count = Math.Min(x.Length, y.Length);
            var order = x[..count].SequenceCompareTo(y[..count]);
            if (order != 0)
            {
                return order;
            }

            a += count;
            b += count;
            remainingA -= count;
            remainingB -= count;
        }

        return remainingA.CompareTo(remainingB);
    }

    public string Materialize(int index)
    {
        var remaining = LengthOf(index);
        long position = starts[index];
        var first = Chunk(position, remaining);
        if (first.Length == remaining)
        {
            return System.Text.Encoding.UTF8.GetString(first);
        }

        // Decoded segment by segment into the final string. Stored text is already valid UTF-8.
        var characters = 0;
        for (var read = 0; read < remaining;)
        {
            var chunk = Chunk(position + read, remaining - read);
            foreach (var value in chunk)
            {
                characters += value >= 0xF0 ? 2 : value is < 0x80 or >= 0xC0 ? 1 : 0;
            }

            read += chunk.Length;
        }

        return string.Create(characters, (Arena: this, position, remaining), static (destination, source) =>
        {
            var decoder = System.Text.Encoding.UTF8.GetDecoder();
            for (var read = 0; read < source.remaining;)
            {
                var chunk = source.Arena.Chunk(source.position + read, source.remaining - read);
                read += chunk.Length;
                destination = destination[decoder.GetChars(chunk, destination, flush: read == source.remaining)..];
            }
        });
    }

    private ReadOnlySpan<byte> Chunk(long position, int maximum)
    {
        if (maximum == 0)
        {
            return default;
        }

        var offset = (int)(position & (SegmentBytes - 1));
        return segments[(int)(position >> Shift)].AsSpan(offset, Math.Min(maximum, SegmentBytes - offset));
    }
}

/// <summary>
/// Host memory for one analysis, from the first output byte through the snapshot (E6 §7.5). The derivation is in
/// STAGE1_WORKER_PROTOCOL_V1.md §5.
/// </summary>
internal static class HostMemoryBound
{
    /// <summary>
    /// Partly filled segments (12 integer tables, 6 bit sets, 1 arena), the one possible empty string, fixed pipe
    /// buffers and retained diagnostics.
    /// </summary>
    public const long FixedStorageBytes = 8L * 1024 * 1024;

    /// <summary>
    /// Limit for the growth of the whole process, for every result the protocol allows. The largest valid result
    /// stores much less; the difference is reserved for the garbage collector, threads and the runtime.
    /// </summary>
    public static long Inclusive { get; } = Storage(WorkerProtocol.MaximumOutputBytes);

    /// <summary>
    /// Limit for the storage of <paramref name="resultBytes"/> received RESULT bytes. Rows and sets store at most
    /// 2 bytes per wire byte, strings less, and reference bits at most 1/32.
    /// </summary>
    public static long Storage(long resultBytes) => checked(2 * resultBytes + (resultBytes + 31) / 32 + FixedStorageBytes);
}
