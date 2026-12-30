using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>
/// Holds a batch oplock on a disposable file. Windows then keeps any other open of that file waiting inside the
/// operating system until the oplock is acknowledged, which never happens here.
/// </summary>
internal sealed unsafe partial class BlockedOpen : IDisposable
{
    private const uint RequestBatchOplock = 0x0009_0008;
    private const int IoPending = 997;
    private readonly SafeFileHandle holder;
    private readonly ManualResetEvent broken = new(false);
    private readonly NativeOverlapped* overlapped = (NativeOverlapped*)NativeMemory.AllocZeroed((nuint)sizeof(NativeOverlapped));

    public BlockedOpen(string path)
    {
        holder = CreateFileW(path, 0x8000_0000, 7, 0, 3, 0x4000_0000, 0);
        overlapped->EventHandle = broken.SafeWaitHandle.DangerousGetHandle();
        if (holder.IsInvalid || DeviceIoControl(holder, RequestBatchOplock, 0, 0, 0, 0, 0, overlapped) != 0 || Marshal.GetLastPInvokeError() != IoPending)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>Waits until Windows reports that another open has arrived and is waiting.</summary>
    public bool WaitForBlockedOpen() => broken.WaitOne(TimeSpan.FromSeconds(10));

    public void Dispose()
    {
        holder.Dispose();
        broken.WaitOne(1000);
        NativeMemory.Free(overlapped);
        broken.Dispose();
    }

    [LibraryImport("kernel32", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial int DeviceIoControl(
        SafeFileHandle device, uint code, nint input, int inputLength, nint output, int outputLength, nint returned, NativeOverlapped* overlapped);
}

/// <summary>
/// Source reads answered from memory up to a point, then by a real ReadFile on an empty pipe, which blocks inside
/// the operating system. The session file itself is really open meanwhile.
/// </summary>
internal sealed unsafe partial class BlockedRead : IDisposable
{
    private const int OperationAborted = 995;
    private readonly byte[] content;
    private readonly int available;
    private readonly SafeFileHandle read, write;

    public BlockedRead(byte[] content, int available)
    {
        this.content = content;
        this.available = available;
        if (CreatePipe(out read, out write, 0, 0) == 0)
        {
            throw new Win32Exception();
        }
    }

    public ManualResetEventSlim Blocking { get; } = new();

    /// <summary>Set to the Windows error that ended the blocked read.</summary>
    public int Error { get; private set; }
    public bool WasCancelledByWindows => Error == OperationAborted;

    public int Read(Span<byte> destination, long offset)
    {
        if (offset < available)
        {
            var part = content.AsSpan((int)offset, (int)Math.Min(destination.Length, available - offset));
            part.CopyTo(destination);
            return part.Length;
        }

        Blocking.Set();
        fixed (byte* buffer = destination)
        {
            if (ReadFile(read, buffer, destination.Length, out var count, 0) != 0)
            {
                return count;
            }
        }

        Error = Marshal.GetLastPInvokeError();
        throw Error == OperationAborted ? new OperationCanceledException() : new IOException($"{Error}");
    }

    public void Dispose()
    {
        read.Dispose();
        write.Dispose();
        Blocking.Dispose();
    }

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial int CreatePipe(out SafeFileHandle read, out SafeFileHandle write, nint security, uint size);

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial int ReadFile(SafeFileHandle file, byte* buffer, int length, out int count, nint overlapped);
}
