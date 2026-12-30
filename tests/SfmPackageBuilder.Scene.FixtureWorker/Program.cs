using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using SfmPackageBuilder.Scene.Protocol;
using SfmPackageBuilder.SceneWorker;
using SfmPackageBuilder.SceneWorker.Decoding;
using SfmPackageBuilder.SceneWorker.Protocol;

namespace SfmPackageBuilder.Scene.FixtureWorker;

/// <summary>
/// The synthetic session is: the DMX header line, a scenario line ("name key=value ..."), then a payload.
/// </summary>
internal static partial class Program
{
    private const string Build = "fixture-worker/1";
    private const string Ruleset = "fixture-ruleset/1";

    private static int Main(string[] arguments)
    {
        switch (arguments)
        {
            // Positive controls for the observer, started directly by a test and never by the host.
            case ["--control-console"]:
                AllocConsole();
                Thread.Sleep(3000);
                return 0;
            case ["--control-idle"]:
                Thread.Sleep(10_000);
                return 0;
            default:
                return StopsReadingEarly(out var stdin) ?? WorkerShell.Run(arguments, stdin, Scenario);
        }
    }

    /// <summary>Scenarios that must act before the whole input arrives look only at its first bytes.</summary>
    private static int? StopsReadingEarly(out Stream stdin)
    {
        WorkerExit.Prepare();
        var raw = Console.OpenStandardInput();
        var start = new byte[256];
        var count = raw.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        stdin = new PrefixedStream(start.AsMemory(0, count), raw);
        var text = Encoding.ASCII.GetString(start, 0, count);
        if (text.Contains("\nstop-reading-exit", StringComparison.Ordinal))
        {
            return text.Contains("damaged", StringComparison.Ordinal) ? WorkerProtocol.ExitDamagedDocument : WorkerProtocol.ExitMemoryExhausted;
        }

        if (text.Contains("\nstop-reading-hang", StringComparison.Ordinal))
        {
            raw.Dispose();
            CloseHandle(GetStdHandle(-10));
            Thread.Sleep(Timeout.Infinite);
        }

        return text.IndexOf("\nearly-result ", StringComparison.Ordinal) is > 0 and var line
            ? EarlyResult(text[(line + 1)..text.IndexOf('\n', line + 1)], BitConverter.ToInt64(start, 8), stdin)
            : null;
    }

    /// <summary>Reports an input identity before the input has arrived, then ends with the output cut short.</summary>
    private static int EarlyResult(string line, long length, Stream input)
    {
        var options = Options(line.Split(' '));
        using var output = Console.OpenStandardOutput();
        WorkerOutput.WriteFrameHeader(output, WorkerProtocol.ResultFrame, 1_000_000);
        output.Write(Encoding.ASCII.GetBytes($"{{\"schemaVersion\":1,\"workerBuild\":\"{Build}\",\"ruleset\":\"{Ruleset}\",\"input\":{{\"length\":"
            + $"{length + int.Parse(options.GetValueOrDefault("lengthError", "0"))},\"sha256\":\"{new string('0', int.Parse(options["digits"]))}"));
        output.Flush();
        if (options["input"] == "read")
        {
            var chunk = new byte[64 * 1024];
            while (input.Read(chunk, 0, chunk.Length) > 0)
            {
            }
        }

        WorkerExit.Now(int.Parse(options["code"]));
        return 0;
    }

    private static Dictionary<string, string> Options(IEnumerable<string> words) =>
        words.Skip(1).Select(word => word.Split('=', 2)).ToDictionary(pair => pair[0], pair => pair[1]);

    private static int Scenario(WorkerInput input, Stream output)
    {
        var body = input.Document.AsSpan(WorkerProtocol.SessionHeader.Length);
        var lineEnd = body.IndexOf((byte)'\n');
        var words = Encoding.UTF8.GetString(body[..lineEnd]).Split(' ');
        var options = Options(words);
        var payload = body[(lineEnd + 1)..].ToArray();
        switch (words[0])
        {
            case "graph":
                return WorkerShell.Analyze(input, output, new GraphFixtures(options["name"]), Build, Ruleset);
            case "template":
                return Template(input, output, options, payload);
            case "large":
                LargeResults.Send(output, options["shape"], long.Parse(options["bytes"]), Build, Ruleset, input);
                return 0;
            case "exit":
                Console.Error.WriteLine("fixture diagnostic");
                WorkerExit.Now(int.Parse(options["code"]));
                return 0;
            case "damaged":
                throw new DamagedSessionException("synthetic");
            case "throw-other-thread":
                new Thread(() => throw new InvalidOperationException("unhandled")).Start();
                Thread.Sleep(Timeout.Infinite);
                return 0;
            case "failfast":
                Environment.FailFast("synthetic fail-fast");
                return 0;
            case "hang":
                if (options.TryGetValue("phase", out var phase))
                {
                    for (byte i = 1; i <= byte.Parse(phase); i++)
                    {
                        WorkerOutput.WritePhase(output, i);
                    }
                }

                Commit(options.TryGetValue("commit", out var megabytes) ? int.Parse(megabytes) : 0);
                Console.Error.WriteLine("hanging");
                Thread.Sleep(Timeout.Infinite);
                return 0;
            case "work":
                // Stays busy: it keeps writing to memory it has really touched, and never reaches a waiting point.
                for (byte i = 1; i <= byte.Parse(options["phase"]); i++)
                {
                    WorkerOutput.WritePhase(output, i);
                }

                Work(int.Parse(options.GetValueOrDefault("touch", "1")));
                return 0;
            case "console":
                Console.Error.WriteLine($"console {AllocConsole()}");
                Thread.Sleep(1000);
                return WorkerProtocol.ExitWorkerFailure;
            case "close-stdout":
                output.Dispose();
                CloseHandle(GetStdHandle(-11));
                Thread.Sleep(int.Parse(options["ms"]));
                return int.Parse(options["code"]);
            case "native-memory":
                Commit(int.MaxValue);
                return WorkerProtocol.ExitWorkerFailure;
            case "managed-memory":
                var kept = new List<byte[]>();
                while (true)
                {
                    kept.Add(new byte[16 * 1024 * 1024]);
                }

            case "stdout-flood":
                WorkerOutput.WriteFrameHeader(output, WorkerProtocol.ResultFrame, (uint)(WorkerProtocol.MaximumOutputBytes - 5));
                while (true)
                {
                    output.Write(payload);
                }

            case "stderr-flood":
                var noise = new byte[1024 * 1024];
                Array.Fill(noise, (byte)'e');
                using (var error = Console.OpenStandardError())
                {
                    for (var i = 0; i < 110; i++)
                    {
                        error.Write(noise);
                    }
                }

                return WorkerShell.Analyze(input, output, new GraphFixtures("G01"), Build, Ruleset);
            case "spawn":
                try
                {
                    using var child = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 0") { CreateNoWindow = true, UseShellExecute = false });
                    Console.Error.WriteLine("spawned");
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine($"blocked: {exception.GetType().Name}");
                }

                return WorkerProtocol.ExitWorkerFailure;
            case "show-dialog":
                MessageBoxW(0, "Synthetic window used to prove the observer works.", "Fixture", 0);
                return WorkerProtocol.ExitWorkerFailure;
            case "environment":
                foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
                {
                    Console.Error.WriteLine($"{entry.Key}");
                }

                Console.Error.WriteLine($"ARGS {string.Join('|', Environment.GetCommandLineArgs().Skip(1))}");
                return WorkerProtocol.ExitWorkerFailure;
            default:
                throw new ArgumentException(words[0]);
        }
    }

    /// <summary>Sends a hand-written RESULT. @LEN@ and @SHA@ become this input's real identity.</summary>
    private static int Template(WorkerInput input, Stream output, Dictionary<string, string> options, byte[] payload)
    {
        var text = Encoding.Latin1.GetString(payload)
            .Replace("@LEN@", input.Document.Length.ToString(), StringComparison.Ordinal)
            .Replace("@SHA@", input.Sha256, StringComparison.Ordinal);
        var result = Encoding.Latin1.GetBytes(text);
        using var stream = new MemoryStream();
        foreach (var phase in options.GetValueOrDefault("phases", "1,2,3").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            WorkerOutput.WritePhase(stream, byte.Parse(phase));
        }

        if (options.TryGetValue("frame", out var first))
        {
            WorkerOutput.WriteFrameHeader(stream, byte.Parse(first), uint.Parse(options.GetValueOrDefault("length", "0")));
        }

        var frames = options.GetValueOrDefault("send", "RE");
        foreach (var frame in frames)
        {
            if (frame == 'R')
            {
                WorkerOutput.WriteFrame(stream, WorkerProtocol.ResultFrame, result);
            }
            else if (frame == 'E')
            {
                var hash = SHA256.HashData(result);
                if (options.ContainsKey("badhash"))
                {
                    hash[0] ^= 1;
                }

                WorkerOutput.WriteEnd(stream, hash, long.Parse(options.GetValueOrDefault("count", "1")));
            }
            else
            {
                stream.WriteByte((byte)frame);
            }
        }

        var length = options.TryGetValue("truncate", out var keep) ? int.Parse(keep) : (int)stream.Length;
        length = length < 0 ? (int)stream.Length + length : length;
        output.Write(stream.GetBuffer(), 0, length);
        output.Flush();
        WorkerExit.Now(int.Parse(options.GetValueOrDefault("exit", "0")));
        return 0;
    }

    private static unsafe void Work(int megabytes)
    {
        var bytes = (long)megabytes * 1024 * 1024;
        var memory = (byte*)VirtualAlloc(0, (nuint)bytes, 0x3000, 4);
        for (var round = 1; ; round++)
        {
            for (var offset = 0L; offset < bytes; offset += 4096)
            {
                memory[offset] = (byte)round;
            }
        }
    }

    private static void Commit(int megabytes)
    {
        for (var i = 0; i < megabytes; i++)
        {
            if (VirtualAlloc(0, 1024 * 1024, 0x3000, 4) == 0)
            {
                Console.Error.WriteLine($"commit refused after {i} MiB");
                Thread.Sleep(Timeout.Infinite); // the host must end this from the job event alone
            }
        }
    }

    private sealed class PrefixedStream(ReadOnlyMemory<byte> prefix, Stream rest) : Stream
    {
        private ReadOnlyMemory<byte> remaining = prefix;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(Span<byte> buffer)
        {
            if (remaining.IsEmpty)
            {
                return rest.Read(buffer);
            }

            var count = Math.Min(buffer.Length, remaining.Length);
            remaining.Span[..count].CopyTo(buffer);
            remaining = remaining[count..];
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [LibraryImport("kernel32")]
    private static partial nint VirtualAlloc(nint address, nuint size, uint type, uint protection);

    [LibraryImport("kernel32")]
    private static partial nint GetStdHandle(int id);

    [LibraryImport("kernel32")]
    private static partial int AllocConsole();

    [LibraryImport("kernel32")]
    private static partial int CloseHandle(nint handle);

    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBoxW(nint owner, string text, string caption, uint type);
}
