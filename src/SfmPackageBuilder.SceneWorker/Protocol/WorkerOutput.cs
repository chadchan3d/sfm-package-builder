using System.Buffers.Binary;
using System.Security.Cryptography;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.SceneWorker.Protocol;

/// <summary>Writes length-prefixed frames to stdout (E6 §7.2).</summary>
internal static class WorkerOutput
{
    public static void WritePhase(Stream output, byte phase) => WriteFrame(output, WorkerProtocol.PhaseFrame, [phase]);

    public static void WriteResult(Stream output, ReadOnlySpan<byte> result, long occurrences)
    {
        WriteFrame(output, WorkerProtocol.ResultFrame, result);
        WriteEnd(output, SHA256.HashData(result), occurrences);
    }

    public static void WriteEnd(Stream output, ReadOnlySpan<byte> resultHash, long occurrences)
    {
        Span<byte> end = stackalloc byte[WorkerProtocol.EndPayloadLength];
        resultHash.CopyTo(end);
        BinaryPrimitives.WriteUInt64LittleEndian(end[WorkerProtocol.HashLength..], (ulong)occurrences);
        WriteFrame(output, WorkerProtocol.EndFrame, end);
    }

    public static void WriteFrame(Stream output, byte type, ReadOnlySpan<byte> payload)
    {
        WriteFrameHeader(output, type, (uint)payload.Length);
        output.Write(payload);
    }

    public static void WriteFrameHeader(Stream output, byte type, uint length)
    {
        Span<byte> header = stackalloc byte[WorkerProtocol.FrameHeaderLength];
        header[0] = type;
        BinaryPrimitives.WriteUInt32LittleEndian(header[1..], length);
        output.Write(header);
    }
}
