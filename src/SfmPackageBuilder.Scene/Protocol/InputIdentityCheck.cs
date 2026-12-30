namespace SfmPackageBuilder.Scene.Protocol;

/// <summary>
/// Compares the input identity in RESULT with the one the host established. The length is known before launch.
/// The hash becomes known while streaming, before or after the worker reports its own, or never. Whichever side
/// arrives second finds the contradiction, even if the output later ends early (E6 §7.2, §7.6).
/// </summary>
internal sealed class InputIdentityCheck(long length)
{
    public const string Mismatch = "input-identity";
    private readonly Lock gate = new();
    private readonly byte[] reported = new byte[2 * WorkerProtocol.HashLength];
    private int reportedCount;
    private string? streamed;

    public long Length => length;

    /// <summary>Adds one reported hexadecimal digit. False means it contradicts the streamed hash.</summary>
    public bool AddReported(byte digit)
    {
        lock (gate)
        {
            reported[reportedCount++] = digit;
            return Agrees();
        }
    }

    /// <summary>Sets the hash of the bytes actually sent. False means the digits reported so far contradict it.</summary>
    public bool SetStreamed(ReadOnlySpan<byte> hash)
    {
        var text = Convert.ToHexString(hash);
        lock (gate)
        {
            streamed = text;
            return Agrees();
        }
    }

    private bool Agrees()
    {
        for (var i = 0; streamed is not null && i < reportedCount; i++)
        {
            if (reported[i] != streamed[i])
            {
                return false;
            }
        }

        return true;
    }
}
