using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.Scene.Hosting;

internal sealed class AdmissionException(SceneAnalysisClass outcomeClass, string code) : Exception(code)
{
    public SceneAnalysisClass Class { get; } = outcomeClass;
    public string Code { get; } = code;
}

internal delegate int SourceRead(Span<byte> destination, long offset);

/// <summary>
/// The admitted session, held through one protected handle: no writers, no delete or rename. The header check
/// and the transfer both use this handle, so they cannot see different bytes. This object is the handle's only
/// owner from before the open is attempted until <see cref="Dispose"/>.
/// </summary>
/// <remarks>
/// File I/O can block on slow storage, so it runs only on threads that belong to one analysis, inside
/// <see cref="Io"/> sections. <see cref="CancelIo"/> can therefore never reach another part of the application.
/// </remarks>
internal sealed class SourceFile(string path, SceneAnalysisTestHooks? hooks) : IDisposable
{
    private readonly Lock gate = new();
    private SafeFileHandle? handle;
    private nint ioThread;
    private bool stopped;

    public long Length { get; private set; }

    /// <summary>Completes when the acquisition can no longer open or touch the file. Fails if the file is unsuitable.</summary>
    public Task Acquisition { get; private set; } = Task.CompletedTask;

    public Task AcquireAsync()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Admit();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        })
        { IsBackground = true, Name = "Scene source admission" };
        thread.Start();
        Acquisition = completion.Task;
        return completion.Task;
    }

    public int Read(Span<byte> destination, long offset)
    {
        using (Enter())
        {
            return hooks?.ReadSource is { } read ? read(destination, offset) : RandomAccess.Read(handle!, destination, offset);
        }
    }

    /// <summary>
    /// Refuses all further source I/O and asks Windows to cancel an operation in progress. Repeat until the owner
    /// thread has finished: a request can arrive just before the operation reaches the driver.
    /// </summary>
    public void CancelIo()
    {
        lock (gate)
        {
            stopped = true;
            if (ioThread != 0)
            {
                NativeMethods.CancelSynchronousIo(ioThread);
            }
        }
    }

    /// <summary>Call only when the acquisition and the input pump have finished.</summary>
    public void Dispose() => handle?.Dispose();

    private void Admit()
    {
        try
        {
            using (Enter())
            {
                handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.SequentialScan);
                if (NativeMethods.GetFileType(handle) != NativeMethods.FileTypeDisk)
                {
                    throw new AdmissionException(SceneAnalysisClass.InputUnavailable, "source-not-a-file");
                }

                Length = RandomAccess.GetLength(handle);
            }

            hooks?.SourceOpened?.Invoke();
            if (Length > WorkerProtocol.MaximumInputBytes)
            {
                throw new AdmissionException(SceneAnalysisClass.TooLarge, "source-too-large");
            }

            var expected = WorkerProtocol.SessionHeader;
            Span<byte> header = stackalloc byte[expected.Length];
            var read = 0;
            while (read < header.Length)
            {
                var count = Read(header[read..], read);
                if (count == 0)
                {
                    break;
                }

                read += count;
            }

            if (!header[..read].SequenceEqual(expected))
            {
                throw new AdmissionException(SceneAnalysisClass.Unsupported, "source-header");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new AdmissionException(SceneAnalysisClass.InputUnavailable, "source-open");
        }
    }

    private Io Enter()
    {
        lock (gate)
        {
            if (stopped)
            {
                throw new OperationCanceledException();
            }

            ioThread = NativeMethods.OpenThread(NativeMethods.ThreadTerminate, inheritHandle: false, NativeMethods.GetCurrentThreadId());
            return ioThread != 0 ? new Io(this) : throw new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    private readonly ref struct Io(SourceFile owner)
    {
        public void Dispose()
        {
            lock (owner.gate)
            {
                NativeMethods.CloseHandle(owner.ioThread);
                owner.ioThread = 0;
            }
        }
    }
}
