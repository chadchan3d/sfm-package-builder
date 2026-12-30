using System.Buffers.Binary;
using System.Security.Cryptography;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.SceneWorker.Protocol;

internal sealed class WorkerInputException(string reason) : Exception(reason);

/// <summary>The complete session, held in memory and checked against the host's trailer (E6 §5.4, §7.1).</summary>
internal sealed class WorkerInput
{
    private WorkerInput(byte[] document, byte[] hash)
    {
        Document = document;
        Sha256 = Convert.ToHexString(hash);
    }

    public byte[] Document { get; }

    public string Sha256 { get; }

    public static WorkerInput Read(Stream stream)
    {
        Span<byte> header = stackalloc byte[WorkerProtocol.InputHeaderLength];
        ReadExactly(stream, header, "short header");
        if (!header[..4].SequenceEqual(WorkerProtocol.Magic)
            || BinaryPrimitives.ReadUInt16LittleEndian(header[4..]) != WorkerProtocol.Version
            || BinaryPrimitives.ReadUInt16LittleEndian(header[6..]) != 0)
        {
            throw new WorkerInputException("magic or version");
        }

        var length = BinaryPrimitives.ReadUInt64LittleEndian(header[8..]);
        if (length > WorkerProtocol.MaximumInputBytes)
        {
            throw new WorkerInputException("length above limit");
        }

        var document = GC.AllocateUninitializedArray<byte>((int)length);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        const int chunk = 256 * 1024;
        for (var offset = 0; offset < document.Length; offset += chunk)
        {
            var part = document.AsSpan(offset, Math.Min(chunk, document.Length - offset));
            ReadExactly(stream, part, "short document");
            hash.AppendData(part);
        }

        Span<byte> trailer = stackalloc byte[WorkerProtocol.HashLength];
        ReadExactly(stream, trailer, "short trailer");
        if (stream.ReadByte() != -1)
        {
            throw new WorkerInputException("bytes after trailer");
        }

        var actual = hash.GetHashAndReset();
        if (!trailer.SequenceEqual(actual))
        {
            throw new WorkerInputException("trailer mismatch");
        }

        return document.AsSpan().StartsWith(WorkerProtocol.SessionHeader)
            ? new WorkerInput(document, actual)
            : throw new WorkerInputException("session header");
    }

    private static void ReadExactly(Stream stream, Span<byte> destination, string reason)
    {
        if (stream.ReadAtLeast(destination, destination.Length, throwOnEndOfStream: false) != destination.Length)
        {
            throw new WorkerInputException(reason);
        }
    }
}
