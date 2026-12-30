using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>
/// HC-T9 observation from the first suspended instruction of each worker to its exit. Three detectors:
/// a Windows event for every window that is shown (no polling gap), a poll of visible windows, and a poll of the
/// process list and of each worker's job. A finding is anything visible, or any extra process, that belongs to a
/// worker: its own, a child's (a console host lives outside the job), or a dialog another process shows about it.
/// </summary>
/// <remarks>
/// Limits: processes are polled about every 15 ms, so a child that lives for less can be missed unless it
/// shows a window. A window that closes before its event is handled is identified by its thread, without a title;
/// if the thread is gone too, it is only counted. Taskbar buttons are inferred from Windows' documented rule.
/// Windows' invisible error reporter for a crashed worker is noted, not a finding; a window of its would be one.
/// </remarks>
internal sealed unsafe partial class WindowObserver(params string[] executableNames)
{
    private const uint EventObjectShow = 0x8002, QuitMessage = 0x12;
    private readonly ConcurrentDictionary<int, Worker> workers = new();
    private readonly ConcurrentDictionary<int, int> children = new(); // process, worker
    private readonly ConcurrentDictionary<(int Process, string Title, string Kind), byte> shown = new();
    private readonly ConcurrentDictionary<string, byte> findings = new();
    private readonly ConcurrentDictionary<string, byte> notes = new();
    private readonly ConcurrentDictionary<int, byte> controls = new();
    private readonly ManualResetEventSlim hooked = new();
    private Thread? poller, listener;
    private volatile bool stop;
    private uint listenerId;
    private WindowEvent? callback;
    private long polls, events, unidentified, membershipChecks;

    private delegate void WindowEvent(nint hook, uint kind, nint window, int item, int child, uint thread, uint time);

    private sealed class Worker(SafeProcessHandle process, SafeFileHandle? job)
    {
        public SafeProcessHandle Process => process;
        public SafeFileHandle? Job => job;
        public bool Ended { get; set; }
    }

    public string Summary => $"Observer: {workers.Count} workers, {polls} polls, {events} window events, {unidentified} unidentified, {membershipChecks} job membership checks, "
        + $"{findings.Count} findings. Notes: {(notes.IsEmpty ? "none" : string.Join("; ", notes.Keys.Order(StringComparer.Ordinal)))}";

    /// <summary>Each watched process stays open here, so that its id cannot be reused.</summary>
    public int HeldHandles => workers.Count;

    /// <summary>Excludes one deliberate violation, by process id. A separate observer must find it.</summary>
    public void IgnoreControl(int processId) => controls[processId] = 0;

    public void Start()
    {
        listener = new Thread(Listen) { IsBackground = true };
        listener.Start();
        hooked.Wait();
        poller = new Thread(Poll) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        poller.Start();
    }

    /// <summary>Call while the process is suspended or certainly alive: its id is then its own, and stays so.</summary>
    public void Watch(int processId, SafeFileHandle? job = null)
    {
        var process = OpenProcess(0x0010_1000, 0, processId); // synchronize, query limited information
        SafeFileHandle? view = null;
        if (job is not null)
        {
            // Query access only. The host's own handle may close first.
            DuplicateHandle(-1, job, -1, out view, 0x4, 0, 0);
        }

        workers[processId] = new Worker(process, view);
        if (job is not null && (process.IsInvalid || view!.IsInvalid))
        {
            findings.TryAdd($"worker {processId} could not be observed", 0);
        }
    }

    public string[] Finish()
    {
        stop = true;
        poller!.Join();
        PostThreadMessageW(listenerId, QuitMessage, 0, 0);
        listener!.Join();
        ScanProcesses();
        foreach (var window in shown.Keys)
        {
            if (Attribute(window.Process, window.Title) is { } owner)
            {
                findings.TryAdd($"{window.Kind} '{window.Title}' {owner}", 0);
            }
        }

        return [.. findings.Keys.Order(StringComparer.Ordinal)];
    }

    /// <summary>Processes in the job other than the expected one, by identity rather than by count.</summary>
    public static int[] UnexpectedMembers(SafeFileHandle job, int expected)
    {
        var buffer = stackalloc nint[34];
        if (QueryInformationJobObject(job, 3, buffer, 34 * sizeof(nint), 0) == 0)
        {
            return [-1];
        }

        return [.. new ReadOnlySpan<nint>(buffer + 1, *((int*)buffer + 1)).ToArray().Select(id => (int)id).Where(id => id != expected)];
    }

    private string? Attribute(int processId, string title) =>
        controls.ContainsKey(processId) ? null
        : workers.ContainsKey(processId) ? $"of worker {processId}"
        : children.TryGetValue(processId, out var worker) ? $"of process {processId}, started by worker {worker}"
        : executableNames.Any(name => title.Contains(name, StringComparison.OrdinalIgnoreCase)) ? $"of process {processId}, about a worker"
        : null;

    private void Poll()
    {
        while (!stop)
        {
            var self = GCHandle.Alloc(this);
            EnumWindows(&Inspect, GCHandle.ToIntPtr(self));
            self.Free();
            foreach (var (id, worker) in workers)
            {
                if (worker.Ended)
                {
                    continue;
                }

                if (worker.Job is { } job)
                {
                    foreach (var extra in UnexpectedMembers(job, id))
                    {
                        findings.TryAdd($"process {extra} in the job of worker {id}", 0);
                    }

                    membershipChecks++;
                }

                if (WaitForSingleObject(worker.Process, 0) == 0)
                {
                    worker.Ended = true;
                    worker.Job?.Dispose();
                }
            }

            if (polls++ % 3 == 0)
            {
                ScanProcesses();
            }

            Thread.Sleep(5);
        }
    }

    private void ScanProcesses()
    {
        using var snapshot = CreateToolhelp32Snapshot(2, 0);
        ProcessEntry entry;
        entry.Size = sizeof(ProcessEntry);
        for (var more = Process32FirstW(snapshot, &entry); more != 0; more = Process32NextW(snapshot, &entry))
        {
            if (workers.ContainsKey(entry.Parent) && children.TryAdd(entry.Id, entry.Parent))
            {
                var name = new string(entry.Name);
                (name.Equals("WerFault.exe", StringComparison.OrdinalIgnoreCase) ? notes : findings)
                    .TryAdd($"process {name} started by worker {entry.Parent}", 0);
            }
        }
    }

    [UnmanagedCallersOnly]
    private static int Inspect(nint window, nint state)
    {
        if (IsWindowVisible(window) != 0)
        {
            ((WindowObserver)GCHandle.FromIntPtr(state).Target!).Note(window);
        }

        return 1;
    }

    private void Listen()
    {
        listenerId = GetCurrentThreadId();
        callback = (_, _, window, item, _, thread, _) =>
        {
            if (item != 0 || window == 0)
            {
                return;
            }

            if (GetWindowThreadProcessId(window, out _) == 0)
            {
                events++;
                using var owner = OpenThread(0x0800, 0, thread);
                var processId = owner.IsInvalid ? 0 : GetProcessIdOfThread(owner);
                if (processId == 0)
                {
                    unidentified++;
                }
                else
                {
                    shown.TryAdd((processId, "", "brief window"), 0);
                }
            }
            else if (GetAncestor(window, 2) == window)
            {
                events++;
                Note(window);
            }
        };
        var hook = SetWinEventHook(EventObjectShow, EventObjectShow, 0, Marshal.GetFunctionPointerForDelegate(callback), 0, 0, 0);
        if (hook == 0)
        {
            findings.TryAdd("window events unavailable", 0);
        }

        hooked.Set();
        Message message;
        while (GetMessageW(&message, 0, 0, 0) > 0)
        {
            DispatchMessageW(&message);
        }

        UnhookWinEvent(hook);
        GC.KeepAlive(callback);
    }

    private void Note(nint window)
    {
        GetWindowThreadProcessId(window, out var processId);
        var text = stackalloc char[256];
        var title = new string(text, 0, GetWindowTextW(window, text, 256));
        var type = new string(text, 0, GetClassNameW(window, text, 256));

        // Windows gives a taskbar button to a visible, unowned top-level window that is not a tool window.
        var style = GetWindowLongPtrW(window, -20);
        var taskbar = (style & 0x40000) != 0 || ((style & 0x80) == 0 && GetWindow(window, 4) == 0);
        shown.TryAdd((processId, title, $"{(type == "ConsoleWindowClass" ? "console" : type == "#32770" ? "dialog" : "window")}{(taskbar ? " with taskbar button" : "")}"), 0);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessEntry
    {
        public int Size, Usage, Id;
        public nint Heap;
        public int Module, Threads, Parent, Priority, Flags;
        public fixed char Name[260];
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message { public nint Window; public uint Kind; public nint A, B; public uint Time; public int X, Y; public uint Private; }

    [LibraryImport("user32")] private static partial int EnumWindows(delegate* unmanaged<nint, nint, int> callback, nint state);
    [LibraryImport("user32")] private static partial uint GetWindowThreadProcessId(nint window, out int processId);
    [LibraryImport("user32")] private static partial int IsWindowVisible(nint window);
    [LibraryImport("user32")] private static partial int GetWindowTextW(nint window, char* text, int length);
    [LibraryImport("user32")] private static partial int GetClassNameW(nint window, char* text, int length);
    [LibraryImport("user32")] private static partial nint GetWindowLongPtrW(nint window, int index);
    [LibraryImport("user32")] private static partial nint GetWindow(nint window, uint relation);
    [LibraryImport("user32")] private static partial nint GetAncestor(nint window, uint kind);
    [LibraryImport("user32")] private static partial nint SetWinEventHook(uint first, uint last, nint module, nint callback, int process, int thread, uint flags);
    [LibraryImport("user32")] private static partial int UnhookWinEvent(nint hook);
    [LibraryImport("user32")] private static partial int GetMessageW(Message* message, nint window, uint first, uint last);
    [LibraryImport("user32")] private static partial nint DispatchMessageW(Message* message);
    [LibraryImport("user32")] private static partial int PostThreadMessageW(uint thread, uint message, nint a, nint b);
    [LibraryImport("kernel32")] private static partial uint GetCurrentThreadId();
    [LibraryImport("kernel32")] private static partial SafeFileHandle OpenThread(uint access, int inherit, uint thread);
    [LibraryImport("kernel32")] private static partial int GetProcessIdOfThread(SafeFileHandle thread);
    [LibraryImport("kernel32")] private static partial SafeProcessHandle OpenProcess(uint access, int inherit, int processId);
    [LibraryImport("kernel32")] private static partial uint WaitForSingleObject(SafeProcessHandle process, uint milliseconds);
    [LibraryImport("kernel32")] private static partial SafeFileHandle CreateToolhelp32Snapshot(uint flags, int processId);
    [LibraryImport("kernel32")] private static partial int Process32FirstW(SafeFileHandle snapshot, ProcessEntry* entry);
    [LibraryImport("kernel32")] private static partial int Process32NextW(SafeFileHandle snapshot, ProcessEntry* entry);
    [LibraryImport("kernel32")] private static partial int QueryInformationJobObject(SafeFileHandle job, int infoClass, void* info, int length, nint returned);

    [LibraryImport("kernel32")]
    private static partial int DuplicateHandle(nint sourceProcess, SafeFileHandle source, nint targetProcess, out SafeFileHandle target, uint access, int inherit, uint options);
}
