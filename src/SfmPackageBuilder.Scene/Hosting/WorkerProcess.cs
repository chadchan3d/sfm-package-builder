using System.Collections;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.Scene.Hosting;

internal sealed class WorkerLaunchException(string code, int error) : Exception($"{code}-{error}")
{
    public string Code { get; } = $"{code}-{error}";
}

/// <summary>
/// One worker process inside its own Job Object. The process is created suspended and already in the job,
/// so no worker code ever runs outside it and a host crash cannot leave it behind. The object exists before the
/// process does, so a launch that fails at any step still has an owner that can end it and confirm its exit.
/// </summary>
internal sealed unsafe class WorkerProcess : IDisposable
{
    private const nuint DrainKey = 2;
    private readonly List<SafeFileHandle> pipes = [];
    private readonly List<SafeFileHandle> workerEnds = [];
    private readonly TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SafeProcessHandle process = new();
    private SafeFileHandle? job, port;
    private nint thread;
    private bool monitoring;
    private volatile bool created, contained;

    public int ProcessId { get; private set; }
    public FileStream Input { get; private set; } = null!;
    public FileStream Output { get; private set; } = null!;
    public FileStream Error { get; private set; } = null!;
    public SafeFileHandle JobHandle => job!;

    public long PeakCommitBytes
    {
        get
        {
            NativeMethods.ExtendedLimits info;
            return job is not null && NativeMethods.QueryInformationJobObject(job, NativeMethods.JobExtendedLimits, &info, sizeof(NativeMethods.ExtendedLimits), null)
                ? (long)info.PeakJobMemoryUsed
                : 0;
        }
    }

    /// <summary>
    /// True once the process itself has exited and the job holds no process. Both are asked directly. An empty job
    /// alone proves nothing about a process that was created, and completion-port messages may be lost.
    /// </summary>
    public bool IsGone => (!created || HasExited) && JobIsEmpty;

    public bool HasExited => created && NativeMethods.WaitForSingleObject(process, 0) == NativeMethods.WaitObject0;

    /// <summary>Null when no process was created.</summary>
    public int? ExitCode => !created ? null : NativeMethods.GetExitCodeProcess(process, out var code) ? unchecked((int)code) : throw new Win32Exception();

    private bool JobIsEmpty
    {
        get
        {
            NativeMethods.BasicAccounting info;
            return job is null
                || (NativeMethods.QueryInformationJobObject(job, NativeMethods.JobBasicAccounting, &info, sizeof(NativeMethods.BasicAccounting), null)
                    && info.ActiveProcesses == 0);
        }
    }

    /// <summary>Creates the job with its limits, the event port and the pipes.</summary>
    public void Prepare(long memoryLimit)
    {
        job = Checked(NativeMethods.CreateJobObjectW(0, 0), "job-create");
        ConfigureLimits(job, memoryLimit);
        port = Checked(NativeMethods.CreateIoCompletionPort(-1, 0, 0, 1), "job-port");
        var association = new NativeMethods.CompletionPortAssociation { Key = 1, Port = port.DangerousGetHandle() };
        SetJob(job, NativeMethods.JobAssociateCompletionPort, &association, sizeof(NativeMethods.CompletionPortAssociation));
        Input = new FileStream(Pipe(workerReads: true), FileAccess.Write, 0);
        Output = new FileStream(Pipe(workerReads: false), FileAccess.Read, 0);
        Error = new FileStream(Pipe(workerReads: false), FileAccess.Read, 0);
    }

    /// <summary>Starts the job-event monitor. Call before the process exists so no event is missed.</summary>
    public void Monitor(Action memoryLimitReached)
    {
        var monitor = new Thread(() =>
        {
            try
            {
                while (NativeMethods.GetQueuedCompletionStatus(port!, out var message, out var key, out _, uint.MaxValue) && key != DrainKey)
                {
                    if (message is NativeMethods.MessageProcessMemoryLimit or NativeMethods.MessageJobMemoryLimit)
                    {
                        memoryLimitReached();
                    }
                }
            }
            finally
            {
                drained.SetResult();
            }
        })
        { IsBackground = true, Name = "Scene worker job events" };
        monitor.Start();
        monitoring = true;
    }

    public void CreateSuspended(string workerPath, IReadOnlyDictionary<string, string>? testEnvironment)
    {
        Start(workerPath, testEnvironment);

        // The host must not keep the worker's ends open, or it would never see end-of-file.
        workerEnds.ForEach(end => end.Dispose());
    }

    public void VerifyContained()
    {
        if (!NativeMethods.IsProcessInJob(process, job!, out var result) || !result)
        {
            throw new WorkerLaunchException("job-containment", Marshal.GetLastPInvokeError());
        }

        contained = true;
    }

    public void Resume()
    {
        if (NativeMethods.ResumeThread(thread) == uint.MaxValue)
        {
            throw new WorkerLaunchException("worker-resume", Marshal.GetLastPInvokeError());
        }

        CloseThread();
    }

    /// <summary>Issues termination without waiting. Safe to repeat.</summary>
    public void Terminate()
    {
        if (job is not null)
        {
            NativeMethods.TerminateJobObject(job, WorkerProtocol.HostTerminationStatus);
        }

        if (created && !contained)
        {
            NativeMethods.TerminateProcess(process, WorkerProtocol.HostTerminationStatus);
        }
    }

    /// <summary>Completes when every job event queued so far has been handled and the monitor has stopped.</summary>
    public Task DrainEventsAsync()
    {
        if (!monitoring)
        {
            return Task.CompletedTask;
        }

        return NativeMethods.PostQueuedCompletionStatus(port!, 0, DrainKey, 0) ? drained.Task : Task.FromException(new Win32Exception());
    }

    /// <summary>Call once, after the worker is gone, the pumps have finished and the events are drained.</summary>
    public void Dispose()
    {
        CloseThread();
        foreach (var pipe in new[] { Input, Output, Error })
        {
            if (pipe is not null)
            {
                ClosePipe(pipe);
            }
        }

        pipes.ForEach(pipe => pipe.Dispose());
        process.Dispose();
        port?.Dispose();
        job?.Dispose();
    }

    private void CloseThread()
    {
        if (thread != 0)
        {
            NativeMethods.CloseHandle(thread);
            thread = 0;
        }
    }

    internal static void ClosePipe(FileStream pipe)
    {
        try
        {
            pipe.Dispose();
        }
        catch (IOException)
        {
            // Broken pipe on close: the worker is already gone.
        }
    }

    private static void ConfigureLimits(SafeFileHandle job, long memoryLimit)
    {
        var limits = new NativeMethods.ExtendedLimits
        {
            Basic = new NativeMethods.BasicLimits
            {
                LimitFlags = NativeMethods.LimitActiveProcess | NativeMethods.LimitProcessMemory | NativeMethods.LimitJobMemory
                    | NativeMethods.LimitDieOnUnhandledException | NativeMethods.LimitKillOnJobClose,
                ActiveProcessLimit = 1
            },
            ProcessMemoryLimit = (nuint)memoryLimit,
            JobMemoryLimit = (nuint)memoryLimit
        };
        SetJob(job, NativeMethods.JobExtendedLimits, &limits, sizeof(NativeMethods.ExtendedLimits));
        var restrictions = NativeMethods.UiRestrictionsAll;
        SetJob(job, NativeMethods.JobBasicUiRestrictions, &restrictions, sizeof(uint));
    }

    private void Start(string workerPath, IReadOnlyDictionary<string, string>? testEnvironment)
    {
        nuint size = 0;
        NativeMethods.InitializeProcThreadAttributeList(0, 2, 0, ref size);
        var list = Marshal.AllocHGlobal((nint)size);
        var initialized = false;
        try
        {
            if (!NativeMethods.InitializeProcThreadAttributeList(list, 2, 0, ref size))
            {
                throw new WorkerLaunchException("worker-attributes", Marshal.GetLastPInvokeError());
            }

            initialized = true;

            // Only these three handles are inherited. The job handle in particular must stay with the host.
            var handles = stackalloc nint[] { workerEnds[0].DangerousGetHandle(), workerEnds[1].DangerousGetHandle(), workerEnds[2].DangerousGetHandle() };
            var jobs = stackalloc nint[] { job!.DangerousGetHandle() };
            if (!NativeMethods.UpdateProcThreadAttribute(list, 0, NativeMethods.AttributeHandleList, handles, (nuint)(3 * sizeof(nint)), 0, 0)
                || !NativeMethods.UpdateProcThreadAttribute(list, 0, NativeMethods.AttributeJobList, jobs, (nuint)sizeof(nint), 0, 0))
            {
                throw new WorkerLaunchException("worker-attributes", Marshal.GetLastPInvokeError());
            }

            var startup = new NativeMethods.StartupInfoEx
            {
                Size = sizeof(NativeMethods.StartupInfoEx),
                Flags = NativeMethods.StartfUseStdHandles,
                StandardInput = handles[0],
                StandardOutput = handles[1],
                StandardError = handles[2],
                AttributeList = list
            };
            var commandLine = $"{Path.GetFileNameWithoutExtension(WorkerProtocol.WorkerFileName)} {WorkerProtocol.CommandToken}\0".ToCharArray();
            var environment = BuildEnvironment(testEnvironment).ToCharArray();
            fixed (char* command = commandLine)
            fixed (char* block = environment)
            {
                const uint flags = NativeMethods.CreateSuspended | NativeMethods.CreateNoWindow | NativeMethods.BelowNormalPriority
                    | NativeMethods.UnicodeEnvironment | NativeMethods.ExtendedStartupInfo;
                if (!NativeMethods.CreateProcessW(
                    workerPath, command, 0, 0, inheritHandles: true, flags, block, Environment.SystemDirectory, &startup, out var information))
                {
                    throw new WorkerLaunchException("worker-start", Marshal.GetLastPInvokeError());
                }

                // Owned from here on. Nothing between creation and ownership can fail.
                Marshal.InitHandle(process, information.Process);
                thread = information.Thread;
                ProcessId = (int)information.ProcessId;
                created = true;
            }
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.DeleteProcThreadAttributeList(list);
            }

            Marshal.FreeHGlobal(list);
        }
    }

    /// <summary>
    /// A small allowlist. It keeps secrets and user data out of the worker, and stops DOTNET_* settings from
    /// changing its runtime.
    /// </summary>
    private static string BuildEnvironment(IReadOnlyDictionary<string, string>? testEnvironment)
    {
        string[] allowed = ["SystemRoot", "SystemDrive", "windir", "TEMP", "TMP", "ProgramFiles", "ProgramW6432", "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE"];
        var values = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["DOTNET_DISABLE_GUI_ERRORS"] = "1", // no runtime message box if the installation is damaged
            ["DOTNET_EnableDiagnostics"] = "0", // no debugger or profiler endpoints
            ["DOTNET_DbgEnableMiniDump"] = "0"
        };
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (allowed.Contains((string)entry.Key, StringComparer.OrdinalIgnoreCase))
            {
                values[(string)entry.Key] = (string?)entry.Value ?? string.Empty;
            }
        }

        foreach (var (name, value) in testEnvironment ?? new Dictionary<string, string>())
        {
            values[name] = value;
        }

        var block = new StringBuilder();
        foreach (var (name, value) in values)
        {
            block.Append(name).Append('=').Append(value).Append('\0');
        }

        return block.Append('\0').ToString();
    }

    /// <summary>Creates one pipe and returns the host's end. Only the worker's end can be inherited.</summary>
    private SafeFileHandle Pipe(bool workerReads)
    {
        if (!NativeMethods.CreatePipe(out var read, out var write, 0, 256 * 1024))
        {
            throw new WorkerLaunchException("worker-pipe", Marshal.GetLastPInvokeError());
        }

        pipes.Add(read);
        pipes.Add(write);
        var worker = workerReads ? read : write;
        workerEnds.Add(worker);
        return NativeMethods.SetHandleInformation(worker, NativeMethods.HandleFlagInherit, NativeMethods.HandleFlagInherit)
            ? workerReads ? write : read
            : throw new WorkerLaunchException("worker-pipe", Marshal.GetLastPInvokeError());
    }

    private static void SetJob(SafeFileHandle job, int infoClass, void* info, int length)
    {
        if (!NativeMethods.SetInformationJobObject(job, infoClass, info, length))
        {
            throw new WorkerLaunchException("job-configure", Marshal.GetLastPInvokeError());
        }
    }

    private static SafeFileHandle Checked(SafeFileHandle handle, string code) =>
        handle.IsInvalid ? throw new WorkerLaunchException(code, Marshal.GetLastPInvokeError()) : handle;
}
