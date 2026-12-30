using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace SfmPackageBuilder.Scene.Protocol;

/// <summary>The received bytes break the protocol, whatever follows them.</summary>
internal sealed class ProtocolViolationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

/// <summary>The stream ended early, but every received byte is a valid prefix (E6 §7.2).</summary>
internal sealed class IncompleteOutputException() : Exception("incomplete-stream");

/// <summary>
/// Reads worker stdout through one fixed buffer. A region is a frame header or a frame payload; reads never
/// cross its end. Tokens are canonical JSON: no insignificant whitespace, plain int32 numbers.
/// </summary>
internal sealed class WorkerOutputReader(Stream stream, long maximumBytes, CancellationToken abort, Action<long>? receivedChanged = null) : IDisposable
{
    private static readonly SearchValues<byte> StringStops = SearchValues.Create(
        [.. Enumerable.Range(0, 0x20).Select(value => (byte)value), (byte)'"', (byte)'\\']);

    private readonly byte[] buffer = new byte[64 * 1024];
    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private int position;
    private int end;
    private int limit;
    private int regionStart;
    private long regionRemaining;
    private bool hashing;
    private long received;

    public long BytesReceived => Volatile.Read(ref received);

    public CancellationToken Abort => abort;

    /// <summary>Bytes the worker may still send after everything consumed so far.</summary>
    public long RemainingBudget => maximumBytes - (received - (end - position));

    public void Dispose() => hash.Dispose();

    public (byte Type, uint Length) ReadFrameHeader()
    {
        BeginRegion(WorkerProtocol.FrameHeaderLength, hashContent: false);
        Span<byte> header = stackalloc byte[WorkerProtocol.FrameHeaderLength];
        ReadExactly(header[..1]);
        if (header[0] is not (WorkerProtocol.PhaseFrame or WorkerProtocol.ResultFrame or WorkerProtocol.EndFrame))
        {
            throw new ProtocolViolationException("frame-unknown");
        }

        ReadExactly(header[1..]);
        EndRegion();
        var length = BinaryPrimitives.ReadUInt32LittleEndian(header[1..]);
        if (length > RemainingBudget)
        {
            throw new ProtocolViolationException("frame-oversize");
        }

        return (header[0], length);
    }

    public void BeginRegion(long length, bool hashContent)
    {
        regionRemaining = length;
        hashing = hashContent;
        StartRun();
    }

    public void EndRegion()
    {
        CommitRun();
        if (regionRemaining != 0)
        {
            throw new ProtocolViolationException("payload-trailing-data");
        }
    }

    public byte[] FinishHash() => hash.GetHashAndReset();

    public void ExpectEndOfStream()
    {
        if (position < end || Fill() != 0)
        {
            throw new ProtocolViolationException("bytes-after-end");
        }
    }

    public void ReadExactly(Span<byte> destination)
    {
        for (var i = 0; i < destination.Length; i++)
        {
            destination[i] = Next();
        }
    }

    public byte Next()
    {
        if (position >= limit)
        {
            Advance();
        }

        return buffer[position++];
    }

    public byte Peek()
    {
        if (position >= limit)
        {
            Advance();
        }

        return buffer[position];
    }

    public void Expect(byte expected)
    {
        if (Next() != expected)
        {
            throw new ProtocolViolationException("json-structure");
        }
    }

    /// <summary>Matches fixed text such as a member name. Any other member name, order or duplicate fails here.</summary>
    public void ExpectLiteral(ReadOnlySpan<byte> expected, string code = "json-member")
    {
        foreach (var value in expected)
        {
            if (Next() != value)
            {
                throw new ProtocolViolationException(code);
            }
        }
    }

    public int ReadInt32()
    {
        var first = Next();
        var negative = first == (byte)'-';
        if (negative)
        {
            first = Next();
        }

        if (first is < (byte)'0' or > (byte)'9')
        {
            throw new ProtocolViolationException("json-integer");
        }

        long value = first - '0';
        while (Peek() is >= (byte)'0' and <= (byte)'9')
        {
            if (value == 0)
            {
                throw new ProtocolViolationException("json-integer");
            }

            value = value * 10 + (Next() - '0');
            if (value > (long)int.MaxValue + 1)
            {
                throw new ProtocolViolationException("json-integer");
            }
        }

        value = negative ? -value : value;
        if (value > int.MaxValue || (negative && value == 0))
        {
            throw new ProtocolViolationException("json-integer");
        }

        return (int)value;
    }

    /// <summary>Streams a JSON string to <paramref name="append"/> in pieces, validating UTF-8 and escapes.</summary>
    public void ReadString(ByteSink append)
    {
        Expect((byte)'"');
        var utf8 = new Utf8Checker();
        Span<byte> encoded = stackalloc byte[4];
        while (true)
        {
            _ = Peek();
            var run = buffer.AsSpan(position, limit - position);
            var stop = run.IndexOfAny(StringStops);
            var plain = stop < 0 ? run : run[..stop];
            if (!plain.IsEmpty)
            {
                utf8.Check(plain);
                append(plain);
                position += plain.Length;
                if (stop < 0)
                {
                    continue;
                }
            }

            utf8.RequireBoundary();
            var value = Next();
            if (value == (byte)'"')
            {
                return;
            }

            if (value != (byte)'\\')
            {
                throw new ProtocolViolationException("json-control-character");
            }

            append(encoded[..ReadEscape(encoded)]);
        }
    }

    private int ReadEscape(Span<byte> encoded)
    {
        var escape = Next();
        if (escape != (byte)'u')
        {
            encoded[0] = escape switch
            {
                (byte)'"' or (byte)'\\' or (byte)'/' => escape,
                (byte)'b' => 0x08,
                (byte)'f' => 0x0C,
                (byte)'n' => 0x0A,
                (byte)'r' => 0x0D,
                (byte)'t' => 0x09,
                _ => throw new ProtocolViolationException("json-escape")
            };
            return 1;
        }

        int scalar = ReadHexUnit();
        if (char.IsHighSurrogate((char)scalar))
        {
            ExpectLiteral("\\u"u8, "json-escape");
            var low = ReadHexUnit();
            if (!char.IsLowSurrogate((char)low))
            {
                throw new ProtocolViolationException("json-escape");
            }

            scalar = char.ConvertToUtf32((char)scalar, (char)low);
        }
        else if (char.IsLowSurrogate((char)scalar))
        {
            throw new ProtocolViolationException("json-escape");
        }

        return new System.Text.Rune(scalar).EncodeToUtf8(encoded);
    }

    private int ReadHexUnit()
    {
        var value = 0;
        for (var i = 0; i < 4; i++)
        {
            var digit = Next();
            if (!char.IsAsciiHexDigit((char)digit))
            {
                throw new ProtocolViolationException("json-escape");
            }

            value = (value << 4) | (digit <= (byte)'9' ? digit - '0' : (digit | 0x20) - 'a' + 10);
        }

        return value;
    }

    private void Advance()
    {
        CommitRun();
        if (regionRemaining == 0)
        {
            throw new ProtocolViolationException("payload-truncated");
        }

        if (position == end && Fill() == 0)
        {
            throw new IncompleteOutputException();
        }

        StartRun();
    }

    private void StartRun()
    {
        regionStart = position;
        limit = position + (int)Math.Min(end - position, regionRemaining);
    }

    private void CommitRun()
    {
        var consumed = position - regionStart;
        if (hashing && consumed > 0)
        {
            hash.AppendData(buffer, regionStart, consumed);
        }

        regionRemaining -= consumed;
        regionStart = position;
    }

    private int Fill()
    {
        // Never reads past the limit together with earlier bytes. The byte that crosses it is therefore read alone,
        // after everything before it was checked, and is identified exactly.
        abort.ThrowIfCancellationRequested();
        var count = stream.Read(buffer, 0, (int)Math.Clamp(maximumBytes - received, 1, buffer.Length));
        abort.ThrowIfCancellationRequested();
        Volatile.Write(ref received, received + count);
        receivedChanged?.Invoke(received);
        if (received > maximumBytes)
        {
            throw new ProtocolViolationException("output-limit");
        }

        position = 0;
        end = count;
        limit = 0;
        regionStart = 0;
        return count;
    }

    /// <summary>Incremental UTF-8 validation (RFC 3629), carrying state across pieces.</summary>
    private struct Utf8Checker
    {
        private int needed;
        private byte lower;
        private byte upper;

        public void Check(ReadOnlySpan<byte> bytes)
        {
            while (!bytes.IsEmpty)
            {
                if (needed == 0)
                {
                    var next = bytes.IndexOfAnyInRange((byte)0x80, (byte)0xFF);
                    if (next < 0)
                    {
                        return;
                    }

                    var lead = bytes[next];
                    bytes = bytes[(next + 1)..];
                    (needed, lower, upper) = lead switch
                    {
                        >= 0xC2 and <= 0xDF => (1, (byte)0x80, (byte)0xBF),
                        0xE0 => (2, (byte)0xA0, (byte)0xBF),
                        0xED => (2, (byte)0x80, (byte)0x9F),
                        >= 0xE1 and <= 0xEF => (2, (byte)0x80, (byte)0xBF),
                        0xF0 => (3, (byte)0x90, (byte)0xBF),
                        >= 0xF1 and <= 0xF3 => (3, (byte)0x80, (byte)0xBF),
                        0xF4 => (3, (byte)0x80, (byte)0x8F),
                        _ => throw new ProtocolViolationException("json-utf8")
                    };
                    continue;
                }

                if (bytes[0] < lower || bytes[0] > upper)
                {
                    throw new ProtocolViolationException("json-utf8");
                }

                (lower, upper) = (0x80, 0xBF);
                needed--;
                bytes = bytes[1..];
            }
        }

        public readonly void RequireBoundary()
        {
            if (needed != 0)
            {
                throw new ProtocolViolationException("json-utf8");
            }
        }
    }
}

internal delegate void ByteSink(ReadOnlySpan<byte> bytes);
