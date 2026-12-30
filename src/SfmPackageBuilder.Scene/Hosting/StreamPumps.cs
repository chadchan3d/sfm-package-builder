using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.Scene.Hosting;

/// <summary>
/// Three dedicated threads, one per pipe. Anonymous pipes have no overlapped I/O; ending the worker closes
/// its pipe ends, which unblocks every pump.
/// </summary>
internal sealed class StreamPumps(AnalysisRun run, SourceFile source, WorkerProcess worker, WorkerExpectation expected, SceneAnalysisTestHooks? hooks)
{
    private const int ChunkBytes = 64 * 1024;
    private const int RetainedErrorBytes = 64 * 1024;
    private readonly byte[] retainedError = new byte[RetainedErrorBytes];
    private readonly InputIdentityCheck identity = new(source.Length);
    private int retainedErrorLength;
    private volatile bool errorTruncated;
    private volatile bool closedEarly;
    private volatile bool inputDelivered;
    private Task input = Task.CompletedTask, output = Task.CompletedTask, error = Task.CompletedTask;

    /// <summary>True when no pump thread that was started is still running.</summary>
    public bool Finished => input.IsCompleted && output.IsCompleted && error.IsCompleted;

    /// <summary>True when the source file has no user left.</summary>
    public bool InputFinished => input.IsCompleted;
    public bool ClosedEarly => closedEarly;

    /// <summary>The complete input and trailer were written and stdin was closed.</summary>
    public bool InputDelivered => inputDelivered;

    /// <summary>Set only when the whole output stream is valid. Nothing outside the host sees it before acceptance.</summary>
    public ResultTables? Result { get; private set; }

    public string Diagnostics
    {
        get
        {
            var text = retainedError.AsSpan(0, Volatile.Read(ref retainedErrorLength));
            return Encoding.UTF8.GetString(errorTruncated ? Utf8.WithoutPartialEnd(text) : text);
        }
    }

    public void Start()
    {
        input = StartThread("input", PumpInput);
        output = StartThread("output", PumpOutput);
        error = StartThread("diagnostics", PumpError);
    }

    private Task StartThread(string name, Action body)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                body();
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException && run.Record.Cause is not null)
            {
                // The analysis was stopped; its cause is already recorded.
            }
            catch (Exception exception)
            {
                run.Record.Record(SceneAnalysisClass.InternalFailure, $"host-{name}-{exception.GetType().Name}");
            }
            finally
            {
                completion.SetResult();
            }
        })
        { IsBackground = true, Name = $"Scene worker {name}" };
        thread.Start();
        return completion.Task;
    }

    private void PumpInput()
    {
        run.Report(SceneAnalysisPhase.Transferring);
        Span<byte> header = stackalloc byte[WorkerProtocol.InputHeaderLength];
        WorkerProtocol.Magic.CopyTo(header);
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], WorkerProtocol.Version);
        BinaryPrimitives.WriteUInt16LittleEndian(header[6..], 0);
        BinaryPrimitives.WriteUInt64LittleEndian(header[8..], (ulong)source.Length);
        if (!Send(header))
        {
            return;
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var chunk = new byte[ChunkBytes];
        for (var sent = 0L; sent < source.Length;)
        {
            run.Record.Aborted.ThrowIfCancellationRequested();
            int count;
            try
            {
                hooks?.BeforeSourceRead?.Invoke(sent);
                count = source.Read(chunk.AsSpan(0, (int)Math.Min(chunk.Length, source.Length - sent)), sent);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                run.Record.Record(SceneAnalysisClass.InputUnavailable, "source-read");
                return;
            }

            if (count == 0)
            {
                run.Record.Record(SceneAnalysisClass.InputUnavailable, "source-shorter-than-admitted");
                return;
            }

            hash.AppendData(chunk, 0, count);
            if (!Send(chunk.AsSpan(0, count)))
            {
                return;
            }

            sent += count;
        }

        var digest = hash.GetHashAndReset();
        if (!identity.SetStreamed(digest))
        {
            run.Record.Record(SceneAnalysisClass.InternalFailure, InputIdentityCheck.Mismatch);
            return;
        }

        var trailer = hooks?.RewriteTrailer?.Invoke(digest) ?? digest;
        var delivered = hooks?.OmitTrailer != true && Send(trailer);
        WorkerProcess.ClosePipe(worker.Input);
        if (delivered)
        {
            inputDelivered = true;
            run.MarkInputSent();
        }
    }

    /// <summary>A broken pipe says only that the worker stopped reading. It is never a source failure.</summary>
    private bool Send(ReadOnlySpan<byte> bytes)
    {
        try
        {
            worker.Input.Write(bytes);
            return true;
        }
        catch (IOException)
        {
            closedEarly = true;
            return false;
        }
    }

    private void PumpOutput()
    {
        using var reader = new WorkerOutputReader(worker.Output, WorkerProtocol.MaximumOutputBytes, run.Record.Aborted, received =>
        {
            run.OutputBytes = received;
            hooks?.OutputReceived?.Invoke(received);
        });
        try
        {
            var tables = new ResultReader(reader, expected, identity, ReportPhase).Read();
            run.MarkResultValidated();
            Result = tables;
        }
        catch (ProtocolViolationException exception)
        {
            run.Record.Record(SceneAnalysisClass.InternalFailure, exception.Code);
        }
        catch (IncompleteOutputException)
        {
            closedEarly = true;
        }
    }

    private void ReportPhase(byte phase) => run.Report(phase switch
    {
        WorkerProtocol.PhaseInputReceived => SceneAnalysisPhase.Decoding,
        WorkerProtocol.PhaseDecoded => SceneAnalysisPhase.Traversing,
        _ => SceneAnalysisPhase.Validating
    });

    private void PumpError()
    {
        var chunk = new byte[ChunkBytes];
        int count;
        while ((count = worker.Error.Read(chunk, 0, chunk.Length)) > 0)
        {
            var kept = Math.Min(count, RetainedErrorBytes - retainedErrorLength);
            errorTruncated |= kept < count;
            chunk.AsSpan(0, kept).CopyTo(retainedError.AsSpan(retainedErrorLength));
            Volatile.Write(ref retainedErrorLength, retainedErrorLength + kept);
        }
    }
}
