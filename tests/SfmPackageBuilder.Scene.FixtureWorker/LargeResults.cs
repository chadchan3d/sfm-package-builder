using System.Buffers.Text;
using System.Security.Cryptography;
using SfmPackageBuilder.Scene.Protocol;
using SfmPackageBuilder.SceneWorker.Protocol;

namespace SfmPackageBuilder.Scene.FixtureWorker;

/// <summary>
/// Valid RESULTs of an exact size, streamed so the fixture itself stays small. Each is generated twice: once to
/// measure and hash, once to send.
/// </summary>
internal static class LargeResults
{
    private const int StreamOverhead = 2 * WorkerProtocol.FrameHeaderLength + WorkerProtocol.EndPayloadLength;

    /// <param name="shape">"channels" (densest staging known), "sets" (integer-heavy sets) or "string" (one maximal string).</param>
    public static void Send(Stream output, string shape, long streamBytes, string build, string ruleset, WorkerInput input)
    {
        var target = streamBytes - StreamOverhead;
        var units = shape switch { "string" => 1, "sets" => (int)((target - 20_000) / 270), _ => 0 };
        void Generate(Sink sink, long padding)
        {
            if (shape == "channels")
            {
                GenerateChannels(sink, units, padding, build, ruleset, input);
            }
            else
            {
                LargeResults.Generate(sink, shape, units, padding, build, ruleset, input);
            }
        }

        var measure = new Sink(null);
        Generate(measure, 0);
        var padding = target - measure.Finish().Length;
        if (shape == "channels")
        {
            (var extra, padding) = Math.DivRem(padding, LongestChannelRow);
            units = (int)extra;
        }

        measure = new Sink(null);
        Generate(measure, padding);
        var (length, hash) = measure.Finish();
        if (length != target)
        {
            throw new InvalidOperationException($"size {length} != {target}");
        }

        WorkerOutput.WriteFrameHeader(output, WorkerProtocol.ResultFrame, checked((uint)length));
        var send = new Sink(output);
        Generate(send, padding);
        send.Finish();
        WorkerOutput.WriteEnd(output, hash, 1);
    }

    private static void Generate(Sink sink, string shape, int units, long padding, string build, string ruleset, WorkerInput input)
    {
        var sets = shape != "string";
        var contexts = sets ? 100 : 1;
        var relations = sets ? units : 0;
        sink.Text($"{{\"schemaVersion\":1,\"workerBuild\":\"{build}\",\"ruleset\":\"{ruleset}\",\"input\":{{\"length\":{input.Document.Length},\"sha256\":\"{input.Sha256}\"}}");
        sink.Text(",\"document\":{\"encoding\":\"binary\",\"encodingVersion\":5,\"format\":\"sfm_session\",\"formatVersion\":20,\"rootClass\":0,\"rootName\":-1}");
        sink.Text($",\"counts\":{{\"elements\":100,\"stubs\":0,\"attributes\":2,\"arrayItems\":{relations},\"references\":{relations},\"passes\":1}},\"reachability\":{{\"reachable\":100,\"unreachable\":0}}");
        sink.Text(",\"strings\":[\"A\",\"L\",\"V\",\"a");
        if (!sets)
        {
            sink.Fill((byte)'a', padding); // the padding is the string itself
        }

        sink.Text("\"],\"slots\":[[0,1,1,2],[0,2,5,1]],\"contexts\":{\"elements\":[");
        for (var i = 0; i < contexts; i++)
        {
            sink.Text($"{(i == 0 ? "" : ",")}[{i},1,0,-1,-1]");
        }

        sink.Text($"],\"attributes\":[[0,0,1,{relations}],[0,1,1,-1]],\"maps\":[[-1,-1,3,-1,-1,4]],\"records\":[");
        for (var i = 0; i < contexts; i++)
        {
            sink.Text($"{(i == 0 ? "" : ",")}[4,1,2,-1,1,{i},0]");
        }

        sink.Text("],\"sets\":[");
        for (var unit = 0; unit < units; unit++)
        {
            sink.Text(unit == 0 ? "[" : ",[");
            if (sets)
            {
                // 60 fixed contexts, then 20 pairs that spell the unit number: distinct and in ascending order.
                for (var i = 0; i < 60; i++)
                {
                    sink.Number(i);
                    sink.Byte((byte)',');
                }

                for (var bit = 0; bit < 20; bit++)
                {
                    sink.Number(60 + 2 * bit + ((unit >> (19 - bit)) & 1));
                    if (bit < 19)
                    {
                        sink.Byte((byte)',');
                    }
                }
            }
            else
            {
                sink.Number(0);
            }

            sink.Byte((byte)']');
        }

        sink.Text("],\"relations\":[");
        for (var i = 0; i < relations; i++)
        {
            sink.Text(i == 0 ? "[0," : ",[0,");
            sink.Number(i);
            sink.Text(",1,1,0,");
            sink.Number(i);
            sink.Byte((byte)']');
        }

        sink.Text("],\"channels\":[]},\"occurrences\":[[1,-1,1,3,0]],\"findings\":[],\"diagnostics\":[\"");
        if (sets)
        {
            sink.Fill((byte)'d', padding);
        }

        sink.Text("\"]}");
    }

    private const int LongestChannelRow = 24;

    /// <summary>
    /// Rows [e,t,n,p,1,-1,1,0,0] with e, t, n and p in 0..999: a concrete target, a named and indexed selector and
    /// no claimed link. All keys with at most two digits beyond the minimum are used, then
    /// <paramref name="threeExtra"/> keys with three, in ascending order.
    /// </summary>
    private static void GenerateChannels(Sink sink, int threeExtra, long padding, string build, string ruleset, WorkerInput input)
    {
        const int range = 1000; // names are strings 0..999; string 1000 is the class, attribute and value text
        sink.Text($"{{\"schemaVersion\":1,\"workerBuild\":\"{build}\",\"ruleset\":\"{ruleset}\",\"input\":{{\"length\":{input.Document.Length},\"sha256\":\"{input.Sha256}\"}}");
        sink.Text(",\"document\":{\"encoding\":\"binary\",\"encodingVersion\":5,\"format\":\"sfm_session\",\"formatVersion\":20,\"rootClass\":1000,\"rootName\":-1}");
        sink.Text(",\"counts\":{\"elements\":1000,\"stubs\":0,\"attributes\":1,\"arrayItems\":0,\"references\":0,\"passes\":1},\"reachability\":{\"reachable\":1000,\"unreachable\":0}");
        sink.Text(",\"strings\":[");
        for (var i = 0; i < range; i++)
        {
            sink.Text($"\"n{i:000}\",");
        }

        sink.Text("\"z\"],\"slots\":[[1000,1000,5,1]],\"contexts\":{\"elements\":[");
        for (var i = 0; i < range; i++)
        {
            sink.Text($"{(i == 0 ? "" : ",")}[{i},1,1000,-1,-1]");
        }

        sink.Text("],\"attributes\":[[0,0,1,-1]],\"maps\":[[-1,-1,3,-1,-1,4]],\"records\":[[4,1,2,-1,2,-1,0]],\"sets\":[[0]],\"relations\":[],\"channels\":[");
        static int Extra(int value) => value < 10 ? 0 : value < 100 ? 1 : 2;
        static int End(int extra) => extra switch { 0 => 10, 1 => 100, _ => range };
        var first = true;
        int Allowed() => threeExtra > 0 ? 3 : 2;
        for (var e = 0; e < range; e++)
        {
            for (var t = 0; t < End(Allowed() - Extra(e)); t++)
            {
                for (var n = 0; n < End(Allowed() - Extra(e) - Extra(t)); n++)
                {
                    var used = Extra(e) + Extra(t) + Extra(n);
                    for (var p = 0; used <= Allowed() && p < End(Allowed() - used); p++)
                    {
                        threeExtra -= used + Extra(p) == 3 ? 1 : 0;
                        sink.Text(first ? "[" : ",[");
                        first = false;
                        sink.Number(e);
                        sink.Byte((byte)',');
                        sink.Number(t);
                        sink.Byte((byte)',');
                        sink.Number(n);
                        sink.Byte((byte)',');
                        sink.Number(p);
                        sink.Text(",1,-1,1,0,0]");
                    }
                }
            }
        }

        sink.Text("]},\"occurrences\":[[0,-1,1,1000,0]],\"findings\":[],\"diagnostics\":[\"");
        sink.Fill((byte)'d', padding);
        sink.Text("\"]}");
    }

    private sealed class Sink(Stream? output)
    {
        private readonly byte[] buffer = new byte[64 * 1024];
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private int used;
        private long length;

        public void Byte(byte value)
        {
            if (used == buffer.Length)
            {
                Flush();
            }

            buffer[used++] = value;
        }

        public void Number(int value)
        {
            if (buffer.Length - used < 12)
            {
                Flush();
            }

            Utf8Formatter.TryFormat(value, buffer.AsSpan(used), out var written);
            used += written;
        }

        public void Text(string ascii)
        {
            foreach (var character in ascii)
            {
                Byte((byte)character);
            }
        }

        public void Fill(byte value, long count)
        {
            while (count > 0)
            {
                if (used == buffer.Length)
                {
                    Flush();
                }

                var part = (int)Math.Min(count, buffer.Length - used);
                buffer.AsSpan(used, part).Fill(value);
                used += part;
                count -= part;
            }
        }

        public (long Length, byte[] Hash) Finish()
        {
            Flush();
            return (length, hash.GetHashAndReset());
        }

        private void Flush()
        {
            hash.AppendData(buffer, 0, used);
            output?.Write(buffer, 0, used);
            length += used;
            used = 0;
        }
    }
}
