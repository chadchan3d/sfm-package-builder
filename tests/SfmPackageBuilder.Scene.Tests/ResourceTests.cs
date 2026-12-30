using System.Diagnostics;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Protocol;
using static SfmPackageBuilder.Scene.Tests.Harness;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>HC-T8 host-memory bound cases and HC-T10, with synthetic output.</summary>
[TestClass]
public sealed class ResourceTests
{
    private const long Limit = WorkerProtocol.MaximumOutputBytes;

    public TestContext TestContext { get; set; } = null!;

    /// <summary>
    /// The bound is a limit on the growth of the whole process. Each case runs in its own process, which does
    /// nothing else. The densest shape comes first; the others are supporting evidence.
    /// </summary>
    [TestMethod]
    [DataRow("large shape=channels bytes=268435456", "accepted", 268_435_456)]
    [DataRow("large shape=string bytes=268435456", "accepted", 268_435_456)]
    [DataRow("large shape=sets bytes=268435456", "accepted", 268_435_456)]
    [DataRow("large shape=channels bytes=268435497", "output-limit", 268_435_457, DisplayName = "crossing byte, densest shape")]
    [DataRow("large shape=string bytes=268435497", "output-limit", 268_435_457, DisplayName = "crossing byte, one string")]
    [DataRow("large shape=string bytes=268435457", "frame-oversize", 268_435_417, DisplayName = "declared one byte too long")]
    [DataRow("graph name=G06", "accepted", 0, DisplayName = "smallest results")]
    public void HostMemoryStaysWithinTheInclusiveBound(string scenario, string code, long stream)
    {
        var facts = Measure(scenario);
        Assert.AreEqual(code, facts["code"]);
        Assert.IsTrue(stream == 0 || long.Parse(facts["stream"]) == stream || (code == "frame-oversize" && long.Parse(facts["stream"]) <= Limit), facts["stream"]);
        var growth = long.Parse(facts["private-growth"]);
        Assert.IsTrue(growth <= HostMemoryBound.Inclusive, $"{growth}");
        Assert.IsTrue(TimeSpan.FromMilliseconds(double.Parse(facts["elapsed-ms"])) < TimeSpan.FromSeconds(65));
        var snapshot = long.Parse(facts["snapshot"]);
        Assert.AreEqual(code == "accepted", snapshot > 0, "Nothing is published for an excess byte.");
        Assert.IsTrue(snapshot <= HostMemoryBound.Storage(stream == 0 ? 100_000 : stream));
        if (scenario.Contains("channels", StringComparison.Ordinal) && code == "accepted")
        {
            Assert.IsTrue(long.Parse(facts["channels"]) > 11_500_000, facts["channels"]);
        }

        if (facts.TryGetValue("intact", out var intact))
        {
            Assert.AreEqual("1", intact);
        }
    }

    private Dictionary<string, string> Measure(string scenario)
    {
        var start = new ProcessStartInfo(HostProbe) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in new[] { "measure", FixtureWorker, Session(scenario), Session("graph name=G01") })
        {
            start.ArgumentList.Add(argument);
        }

        using var probe = Process.Start(start)!;
        var facts = new Dictionary<string, string>();
        while (probe.StandardOutput.ReadLine() is { } line)
        {
            if (line.StartsWith("PID ", StringComparison.Ordinal))
            {
                TestRun.Observer.Watch(int.Parse(line[4..]));
                continue;
            }

            TestContext.WriteLine($"MEASURE memory [{scenario}] {line} inclusive-bound={HostMemoryBound.Inclusive}");
            foreach (var pair in line.Split(' ').Where(word => word.Contains('=')).Select(word => word.Split('=', 2)))
            {
                facts.TryAdd(pair[0], pair[1]);
            }
        }

        probe.WaitForExit();
        Assert.AreEqual(0, probe.ExitCode);
        return facts;
    }

    /// <summary>HC-T10 (synthetic): starts on a UI thread with the largest input, then the largest output.</summary>
    [TestMethod]
    public void UiThreadStaysResponsive()
    {
        var path = Session("graph name=G01");
        using (var file = File.Open(path, FileMode.Open))
        {
            file.SetLength(WorkerProtocol.MaximumInputBytes);
        }

        var requests = new[] { Request(path), Request(Session($"large shape=sets bytes={Limit}")) };
        var longest = TimeSpan.Zero;
        var beats = 0;
        SceneAnalysisOutcome[] outcomes = [];
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            using var host = Host();
            using var timer = new System.Windows.Forms.Timer { Interval = 15 };
            var last = Stopwatch.GetTimestamp();
            timer.Tick += (_, _) =>
            {
                var gap = Stopwatch.GetElapsedTime(last);
                longest = gap > longest ? gap : longest;
                last = Stopwatch.GetTimestamp();
                beats++;
            };
            async void Begin(object? sender, EventArgs args)
            {
                Application.Idle -= Begin;
                timer.Start();
                last = Stopwatch.GetTimestamp();
                try
                {
                    outcomes = [await host.AnalyzeAsync(requests[0]), await host.AnalyzeAsync(requests[1])];
                }
                catch (Exception exception)
                {
                    failure = exception;
                }

                Application.ExitThread();
            }

            Application.Idle += Begin;
            Application.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(60)));
        Assert.IsNull(failure, failure?.ToString());
        Assert.IsTrue(outcomes.All(outcome => outcome.Class == SceneAnalysisClass.Accepted));
        TestContext.WriteLine($"MEASURE ui-heartbeat: beats={beats} longest-gap-ms={longest.TotalMilliseconds:F1}");
        Assert.IsTrue(beats > 20 && longest <= TimeSpan.FromMilliseconds(250), $"{longest} over {beats} beats");
    }
}
