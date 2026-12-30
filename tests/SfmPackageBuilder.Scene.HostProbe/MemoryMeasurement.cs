using System.Runtime;
using System.Runtime.InteropServices;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Domain;
using SfmPackageBuilder.Scene.Hosting;
using SfmPackageBuilder.Scene.Protocol;

/// <summary>
/// HC-T8 host memory, in a process that does nothing else. The baseline is this process after one small complete
/// analysis and a full collection, so it holds the runtime, loaded code and thread pool but no analysis data.
/// </summary>
/// <remarks>
/// The private peak is the high-water mark Windows itself keeps for the process, so no peak is too short to count.
/// It covers the whole life of the process: when an earlier peak was higher, the value is an upper limit.
/// </remarks>
internal static partial class MemoryMeasurement
{
    public static async Task<int> RunAsync(string worker, string session, string warmUp)
    {
        var hooks = new SceneAnalysisTestHooks
        {
            Launching = (step, process) =>
            {
                if (step == LaunchStep.ProcessCreated)
                {
                    Console.WriteLine($"PID {process.ProcessId}");
                }
            }
        };
        var expected = new WorkerExpectation("fixture-worker/1", "fixture-ruleset/1", new HashSet<string>());
        using var host = new SceneAnalysisHost(worker, expected, new SceneAnalysisLimits(), hooks);
        static SceneAnalysisRequest Request(string path) => new(new ScenePackageRecipe(Guid.NewGuid(), path));
        await host.AnalyzeAsync(Request(warmUp));
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

        var before = Read();
        long managedBefore = GC.GetTotalMemory(false), allocatedBefore = GC.GetTotalAllocatedBytes(true), managedPeak = 0;
        var collectionsBefore = GC.CollectionCount(2);
        var sampling = true;
        var sampler = new Thread(() =>
        {
            while (Volatile.Read(ref sampling))
            {
                managedPeak = Math.Max(managedPeak, GC.GetTotalMemory(false));
                Thread.Sleep(1);
            }
        })
        { IsBackground = true };
        sampler.Start();
        var outcome = await host.AnalyzeAsync(Request(session));
        var after = Read();
        Volatile.Write(ref sampling, false);
        sampler.Join();
        var allocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
        var collector = GC.GetGCMemoryInfo(GCKind.Any);

        var snapshot = outcome.Snapshot;
        Console.WriteLine($"RESULT class={outcome.Class} code={outcome.Code} stream={outcome.Metrics.OutputBytes} elapsed-ms={outcome.Metrics.Elapsed.TotalMilliseconds:F0} "
            + $"baseline-private={before.Current} earlier-private-peak={before.Peak} private-peak={after.Peak} private-growth={after.Peak - before.Current} exact={(after.Peak > before.Peak ? 1 : 0)} "
            + $"managed-growth={managedPeak - managedBefore} allocated={allocated} gen2={GC.CollectionCount(2) - collectionsBefore} snapshot={snapshot?.RetainedBytes ?? 0} "
            + $"channels={snapshot?.ChannelCount ?? 0} sets={snapshot?.ContextSetCount ?? 0} worker-peak={outcome.Metrics.WorkerPeakCommitBytes}");
        Console.WriteLine($"RUNTIME version={Environment.Version} server-gc={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} gc-committed={collector.TotalCommittedBytes} gc-fragmented={collector.FragmentedBytes} processors={Environment.ProcessorCount}");
        if (snapshot is { OccurrenceCount: > 0 } && snapshot.GetOccurrence(0).Text is { Length: > 1_000_000 } text)
        {
            // After handoff, on demand, and outside the bound: reported separately.
            Console.WriteLine($"DISPLAY characters={text.Length} intact={(text.AsSpan().ContainsAnyExcept('a') ? 0 : 1)} private-peak={Read().Peak} text-bytes={2L * text.Length}");
        }

        GC.KeepAlive(snapshot);
        return 0;
    }

    private static unsafe (long Current, long Peak) Read()
    {
        Counters counters;
        counters.Size = sizeof(Counters);
        return K32GetProcessMemoryInfo(-1, &counters, sizeof(Counters)) != 0
            ? ((long)counters.PagefileUsage, (long)counters.PeakPagefileUsage)
            : throw new InvalidOperationException();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Counters
    {
        public int Size, PageFaults;
        public nuint PeakWorkingSet, WorkingSet, PeakPagedPool, PagedPool, PeakNonPagedPool, NonPagedPool, PagefileUsage, PeakPagefileUsage;
    }

    [LibraryImport("kernel32")]
    private static unsafe partial int K32GetProcessMemoryInfo(nint process, Counters* counters, int size);
}
