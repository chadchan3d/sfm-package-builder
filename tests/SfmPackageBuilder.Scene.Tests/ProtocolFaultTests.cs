using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Protocol;
using static SfmPackageBuilder.Scene.Tests.Harness;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>HC-T8 protocol faults and S1-G15, starting from one hand-written valid RESULT.</summary>
[TestClass]
public sealed class ProtocolFaultTests
{
    // Strings: 0 C, 1 arr, 2 map, 3 name, 4 path, 5 the synthetic rule.
    // Elements: 0 and 1 concrete, 2 a stub. Attributes: 0 e0.arr[3], 1 e0.map, 2 e0.name, 3 e1.map.
    private const string Valid =
        """{"schemaVersion":1,"workerBuild":"fixture-worker/1","ruleset":"fixture-ruleset/1","input":{"length":@LEN@,"sha256":"@SHA@"},"document":{"encoding":"binary","encodingVersion":5,"format":"sfm_session","formatVersion":20,"rootClass":0,"rootName":-1},"counts":{"elements":3,"stubs":1,"attributes":4,"arrayItems":3,"references":3,"passes":1},"reachability":{"reachable":2,"unreachable":1},"strings":["C","arr","map","name","path","synthetic.film-map"],"slots":[[0,1,1,2],[0,2,5,1],[0,3,5,1]],"contexts":{"elements":[[0,1,0,-1,-1],[1,1,0,-1,-1],[2,2,-1,-1,-1]],"attributes":[[0,0,1,3],[0,1,1,-1],[0,2,1,-1],[1,1,1,-1]],"maps":[[0,1,1,1,-1,0],[1,3,2,1,5,0]],"records":[[1,1,1,0,2,-1,0],[1,1,1,1,1,0,1]],"sets":[[0],[0,1],[1]],"relations":[[0,0,1,1,1,0],[0,1,1,2,2,1],[0,2,1,3,-1,2]],"channels":[[0,1,2,-1,1,3,3,-1,0]]},"occurrences":[[1,-1,1,4,0],[2,-1,1,4,1],[3,-1,3,-1,2]],"findings":[[1,1,2,-1,2]],"diagnostics":["note"]}""";

    private static Task<SceneAnalysisOutcome> Send(string json, string options = "count=3") =>
        Run($"template {options}", Encoding.Latin1.GetBytes(json));

    [TestMethod]
    public async Task HandWrittenResultIsAccepted()
    {
        var outcome = await Send(Valid);
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
        Assert.AreEqual(3, outcome.Snapshot!.OccurrenceCount);
    }

    [TestMethod]
    [DataRow("relation to a missing element", "[0,0,1,1,1,0]", "[0,0,1,1,9,0]", "element-index")]
    [DataRow("element id outside the document", "[1,1,0,-1,-1]", "[7,1,0,-1,-1]", "element-id")]
    [DataRow("string outside the table", "[[0,1,1,2]", "[[0,99,1,2]", "string-index")]
    [DataRow("negative reference", "[2,-1,1,4,1]", "[2,-1,1,-2,1]", "string-index")]
    [DataRow("duplicate element id", "[1,1,0,-1,-1]", "[0,1,0,-1,-1]", "element-order")]
    [DataRow("duplicate attribute", "[0,2,1,-1]", "[0,1,1,-1]", "attribute-order")]
    [DataRow("duplicate relation", "[0,1,1,2,2,1]", "[0,0,1,1,1,0]", "relation-order")]
    [DataRow("contradictory relation", "[0,1,1,2,2,1]", "[0,0,1,3,-1,1]", "relation-order")]
    [DataRow("duplicate occurrence", "[2,-1,1,4,1]", "[1,-1,1,4,1]", "occurrence-order")]
    [DataRow("array position past the end", "[0,2,1,3,-1,2]", "[0,3,1,3,-1,2]", "array-position")]
    [DataRow("array without a position", "[0,0,1,1,1,0]", "[0,-1,1,1,1,0]", "array-position")]
    [DataRow("scalar with a position", "[1,-1,1,4,0]", "[1,0,1,4,0]", "array-position")]
    [DataRow("array length above the document total", "[0,0,1,3]", "[0,0,1,4]", "attribute-length")]
    [DataRow("slot of another class", "[0,3,5,1]]", "[1,3,5,1]]", "attribute-class")]
    [DataRow("reference in a string attribute", "[0,2,1,3,-1,2]", "[1,-1,1,3,-1,2]", "relation-type")]
    [DataRow("string in a reference attribute", "[1,-1,1,4,0]", "[0,0,1,4,0]", "occurrence-kind")]
    [DataRow("unknown relationship kind", "[0,0,1,1,1,0]", "[0,0,6,1,1,0]", "relation-kind")]
    [DataRow("unknown reference state", "[0,0,1,1,1,0]", "[0,0,1,6,1,0]", "relation-kind")]
    [DataRow("unknown value type", "[0,3,5,1]]", "[0,3,15,1]]", "slot-type")]
    [DataRow("unknown lane", "[1,1,1,0,2,-1,0]", "[7,1,1,0,2,-1,0]", "context-kind")]
    [DataRow("unknown finding kind", "[1,1,2,-1,2]", "[7,1,2,-1,2]", "finding-kind")]
    [DataRow("occurrence without a context", "[1,-1,1,4,0]", "[1,-1,1,4,-1]", "context-missing")]
    [DataRow("empty context set", "[[0],[0,1]", "[[],[0,1]", "json-integer")]
    [DataRow("context set out of order", "[0,1],[1]]", "[1,0],[1]]", "set-item")]
    [DataRow("concrete reference to a stub", "[0,0,1,1,1,0]", "[0,0,1,1,2,0]", "element-kind")]
    [DataRow("stub reference to a concrete element", "[0,1,1,2,2,1]", "[0,1,1,2,1,1]", "element-kind")]
    [DataRow("null reference with a target", "[0,2,1,3,-1,2]", "[0,2,1,3,1,2]", "relation-target")]
    [DataRow("unresolved channel log with a target", "[0,1,2,-1,1,3,3,-1,0]", "[0,1,2,-1,1,3,4,1,0]", "channel-log")]
    [DataRow("channel attribute of another element", "[0,1,2,-1,1,3,3,-1,0]", "[0,1,2,-1,1,1,3,-1,0]", "channel-attribute")]
    [DataRow("stub with a class", "[2,2,-1,-1,-1]", "[2,2,0,-1,-1]", "element-stub")]
    [DataRow("unreachable lane marked reachable", "[1,1,1,0,2,-1,0]", "[5,1,1,0,2,-1,0]", "context-reachability")]
    [DataRow("shot context with no container", "[1,1,1,0,2,-1,0]", "[1,1,2,-1,2,-1,0]", "context-container")]
    [DataRow("explicit map from another element", "[0,1,1,1,-1,0]", "[0,1,1,3,-1,0]", "map-explicit")]
    [DataRow("explicit map without an established value", "[1,-1,1,4,0]", "[1,-1,3,-1,0]", "map-evidence")]
    [DataRow("inherited map with an unqualified rule", "synthetic.film-map", "zzz.other-rule", "map-rule-unqualified")]
    [DataRow("inherited map contradicting its own declaration", "[3,-1,3,-1,2]", "[3,-1,1,4,2]", "map-evidence")]
    [DataRow("unknown map naming a winner", "[1,3,2,1,5,0]", "[1,3,3,1,5,1]", "map-unknown")]
    [DataRow("finding that contradicts its subject", "[1,1,2,-1,2]", "[1,1,0,-1,2]", "finding-inconsistent")]
    [DataRow("reachability does not add up", "\"unreachable\":1", "\"unreachable\":2", "reachability-inconsistent")]
    [DataRow("more stubs than reported", "\"stubs\":1", "\"stubs\":0", "count-inconsistent")]
    [DataRow("negative count", "\"passes\":1", "\"passes\":-1", "count-negative")]
    [DataRow("string that shifts the others", "\"path\",", "\"path\",\"pathx\",", "map-rule-unqualified")]
    [DataRow("duplicate context set", "[1]],\"relations\"", "[1],[1]],\"relations\"", "set-order")]
    [DataRow("strings out of order", "\"arr\",\"map\"", "\"map\",\"arr\"", "string-order")]
    [DataRow("duplicate string", "\"arr\",\"map\"", "\"arr\",\"arr\"", "string-order")]
    public async Task G15_MalformedRelationsRejectTheWholeResult(string name, string original, string replacement, string code)
    {
        Assert.IsTrue(Valid.Contains(original, StringComparison.Ordinal), name);
        var index = Valid.IndexOf(original, StringComparison.Ordinal);
        AssertFailed(await Send(Valid[..index] + replacement + Valid[(index + original.Length)..]), SceneAnalysisClass.InternalFailure, code);
    }

    /// <summary>E6 §7.3. Each result is valid in every other respect: one entry is simply never used.</summary>
    [TestMethod]
    [DataRow("string-unreferenced", "\"synthetic.film-map\"]", "\"synthetic.film-map\",\"zzz\"]")]
    [DataRow("slot-unreferenced", "[0,3,5,1]]", "[0,3,5,1],[0,4,5,1]]")]
    [DataRow("element-unreferenced", "[2,2,-1,-1,-1]]", "[2,2,-1,-1,-1],[3,1,0,-1,-1]]", "\"elements\":3", "\"elements\":4", "\"reachable\":2", "\"reachable\":3")]
    [DataRow("map-unreferenced", "[1,3,2,1,5,0]]", "[1,3,2,1,5,0],[1,3,3,-1,-1,4]]")]
    [DataRow("context-unreferenced", "[1,1,1,1,1,0,1]]", "[1,1,1,1,1,0,1],[1,1,1,1,2,-1,1]]")]
    [DataRow("context-set-unreferenced", "[1,1,1,1,1,0,1]]", "[1,1,1,1,1,0,1],[1,1,1,1,2,-1,1]]", "[0,1],[1]]", "[0,1],[1],[2]]")]
    public async Task EveryUnreferencedEntryKindIsRejected(string code, params string[] changes)
    {
        var text = Change(Valid, changes);
        AssertFailed(await Send(text), SceneAnalysisClass.InternalFailure, code);

        // The same entry, used: accepted. So nothing but the missing use caused the rejection.
        string[] use = code switch
        {
            "string-unreferenced" => ["[1,1,2,-1,2]", "[1,1,2,6,2]"],
            "slot-unreferenced" => ["[1,1,1,-1]]", "[1,1,1,-1],[1,3,1,-1]]", "\"attributes\":4", "\"attributes\":5"],
            "element-unreferenced" => ["[1,1,2,-1,2]]", "[1,1,2,-1,2],[5,1,3,4,2]]"],
            "map-unreferenced" => ["[1,1,2,-1,2]]", "[1,1,2,-1,2],[6,6,2,-1,2]]"],
            "context-unreferenced" => ["[0,1],[1]]", "[0,1],[1,2]]"],
            _ => ["[1,1,2,-1,2]", "[1,1,2,-1,3]"]
        };
        var used = await Send(Change(text, use));
        Assert.AreEqual(SceneAnalysisClass.Accepted, used.Class, $"{code}: {used.Code}");
    }

    private static string Change(string text, params string[] changes)
    {
        for (var i = 0; i < changes.Length; i += 2)
        {
            var index = text.IndexOf(changes[i], StringComparison.Ordinal);
            Assert.IsTrue(index >= 0, changes[i]);
            text = text[..index] + changes[i + 1] + text[(index + changes[i].Length)..];
        }

        return text;
    }

    private const string Channel = "[0,1,2,-1,1,3,3,-1,0]";
    private const string Relations = "\"relations\":[[0,0,1,1,1,0],[0,1,1,2,2,1],[0,2,1,3,-1,2]]";

    /// <summary>
    /// The target table of the protocol specification (section 3.3). Each row is the channel [element, target, name, position, state, link, log state, log, set]
    /// and, by hand, the facts that must survive to the snapshot: target, attribute name, position, link.
    /// </summary>
    [TestMethod]
    [DataRow("0,1,2,-1,1,3,3,-1,0", 1, "map", null, 3, DisplayName = "concrete, linked")]
    [DataRow("0,1,2,-1,1,-1,3,-1,0", 1, "map", null, null, DisplayName = "concrete, not linked")]
    [DataRow("0,0,1,2,1,0,3,-1,0", 0, "arr", 2, 0, DisplayName = "concrete, linked array item")]
    [DataRow("0,0,1,2,1,-1,3,-1,0", 0, "arr", 2, null, DisplayName = "concrete, array item, not linked")]
    [DataRow("0,0,1,-1,1,0,3,-1,0", 0, "arr", null, 0, DisplayName = "concrete, linked array, no item asserted")]
    [DataRow("0,1,4,7,1,-1,3,-1,0", 1, "path", 7, null, DisplayName = "concrete, item of an attribute nothing is known about")]
    [DataRow("0,2,-1,-1,2,-1,3,-1,0", 2, null, null, null, DisplayName = "stub")]
    [DataRow("0,2,4,-1,2,-1,3,-1,0", 2, "path", null, null, DisplayName = "stub, name")]
    [DataRow("0,2,4,5,2,-1,3,-1,0", 2, "path", 5, null, DisplayName = "stub, name and position")]
    [DataRow("0,-1,-1,-1,3,-1,3,-1,0", null, null, null, null, DisplayName = "null")]
    [DataRow("0,-1,4,-1,3,-1,3,-1,0", null, "path", null, null, DisplayName = "null, name")]
    [DataRow("0,-1,4,5,3,-1,3,-1,0", null, "path", 5, null, DisplayName = "null, name and position")]
    [DataRow("0,-1,-1,-1,4,-1,3,-1,0", null, null, null, null, DisplayName = "unresolved")]
    [DataRow("0,-1,4,-1,4,-1,1,1,0", null, "path", null, null, DisplayName = "unresolved, name, concrete log")]
    [DataRow("0,-1,4,0,4,-1,4,-1,0", null, "path", 0, null, DisplayName = "unresolved, name and position zero, unresolved log")]
    [DataRow("0,-1,-1,-1,5,-1,3,-1,0", null, null, null, null, DisplayName = "unsupported")]
    [DataRow("0,1,4,1,5,-1,3,-1,0", 1, "path", 1, null, DisplayName = "unsupported, known element, name and position")]
    [DataRow("0,2,4,-1,5,-1,2,2,0", 2, "path", null, null, DisplayName = "unsupported, known stub, stub log")]
    public async Task ChannelTargetFactsSurviveInEveryState(string row, int? target, string? name, int? position, int? link)
    {
        var outcome = await Send(Change(Valid, Channel, $"[{row}]"));
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
        var channel = outcome.Snapshot!.GetChannel(0);
        var columns = row.Split(',').Select(int.Parse).ToArray();
        Assert.AreEqual((SceneReferenceState)columns[4], channel.TargetState);
        Assert.AreEqual((target, name, position, link), (channel.Target, channel.TargetAttributeName, channel.TargetPosition, channel.TargetAttribute));
        Assert.AreEqual(((SceneReferenceState)columns[6], columns[7] < 0 ? null : (int?)columns[7]), (channel.LogState, channel.Log));
        CollectionAssert.AreEqual(new[] { 0 }, outcome.Snapshot.GetContextSet(channel.ContextSet).ToArray());
    }

    [TestMethod]
    [DataRow("0,1,-1,-1,1,-1,3,-1,0", "string-index", DisplayName = "concrete without a name")]
    [DataRow("0,1,-1,0,1,-1,3,-1,0", "string-index", DisplayName = "concrete, position without a name")]
    [DataRow("0,2,-1,0,2,-1,3,-1,0", "channel-selector", DisplayName = "stub, position without a name")]
    [DataRow("0,-1,-1,0,3,-1,3,-1,0", "channel-selector", DisplayName = "null, position without a name")]
    [DataRow("0,-1,-1,0,4,-1,3,-1,0", "channel-selector", DisplayName = "unresolved, position without a name")]
    [DataRow("0,-1,-1,0,5,-1,3,-1,0", "channel-selector", DisplayName = "unsupported, position without a name")]
    [DataRow("0,-1,4,-2,4,-1,3,-1,0", "channel-selector", DisplayName = "position below -1")]
    [DataRow("0,-1,-2,-1,4,-1,3,-1,0", "string-index", DisplayName = "name below -1")]
    [DataRow("0,2,2,-1,2,3,3,-1,0", "channel-attribute", DisplayName = "stub with a link")]
    [DataRow("0,-1,2,-1,3,3,3,-1,0", "channel-attribute", DisplayName = "null with a link")]
    [DataRow("0,-1,2,-1,4,3,3,-1,0", "channel-attribute", DisplayName = "unresolved with a link")]
    [DataRow("0,1,2,-1,5,3,3,-1,0", "channel-attribute", DisplayName = "unsupported with a link")]
    [DataRow("0,1,2,-1,1,-2,3,-1,0", "channel-attribute", DisplayName = "link below -1")]
    [DataRow("0,1,2,-1,1,9,3,-1,0", "channel-attribute", DisplayName = "dangling link")]
    [DataRow("0,1,2,-1,1,1,3,-1,0", "channel-attribute", DisplayName = "link to another element's attribute")]
    [DataRow("0,1,4,-1,1,3,3,-1,0", "channel-attribute", DisplayName = "link under another name")]
    [DataRow("0,9,2,-1,1,-1,3,-1,0", "element-index", DisplayName = "dangling target")]
    [DataRow("0,2,2,-1,1,-1,3,-1,0", "element-kind", DisplayName = "concrete state, stub element")]
    [DataRow("0,1,2,-1,2,-1,3,-1,0", "element-kind", DisplayName = "stub state, concrete element")]
    [DataRow("0,1,2,-1,3,-1,3,-1,0", "channel-target", DisplayName = "null with a target")]
    [DataRow("0,1,2,-1,4,-1,3,-1,0", "channel-target", DisplayName = "unresolved with a target")]
    [DataRow("0,-2,2,-1,5,-1,3,-1,0", "channel-target", DisplayName = "unsupported, target below -1")]
    [DataRow("0,1,2,0,1,3,3,-1,0", "channel-position", DisplayName = "item of a scalar, linked")]
    [DataRow("0,1,2,0,1,-1,3,-1,0", "channel-position", DisplayName = "item of a scalar, link omitted")]
    [DataRow("0,0,1,3,1,0,3,-1,0", "channel-position", DisplayName = "item past the end, linked")]
    [DataRow("0,0,1,3,1,-1,3,-1,0", "channel-position", DisplayName = "item past the end, link omitted")]
    public async Task ContradictoryChannelTargetsAreRejected(string row, string code) =>
        AssertFailed(await Send(Change(Valid, Channel, $"[{row}]")), SceneAnalysisClass.InternalFailure, code);

    [TestMethod]
    [DataRow("1,0", "0", "channel-position", DisplayName = "item of an empty array, linked")]
    [DataRow("1,0", "-1", "channel-position", DisplayName = "item of an empty array, link omitted")]
    [DataRow("3,-1", "0", "channel-position", DisplayName = "item of an array of unknown extent, linked")]
    [DataRow("3,-1", "-1", null, DisplayName = "item of an array of unknown extent, not linked")]
    public async Task ChannelItemsRespectTheKnownExtent(string stateAndLength, string link, string? code)
    {
        var outcome = await Send(Change(Valid, "[0,0,1,3]", $"[0,0,{stateAndLength}]", Relations, "\"relations\":[]", Channel, $"[0,0,1,0,1,{link},3,-1,0]"));
        if (code is null)
        {
            Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
        }
        else
        {
            AssertFailed(outcome, SceneAnalysisClass.InternalFailure, code);
        }
    }

    [TestMethod]
    public async Task ChannelsThatShareALogStaySeparate()
    {
        var outcome = await Send(Change(Valid, Channel, "[0,-1,4,-1,4,-1,1,1,0],[0,1,2,-1,1,3,1,1,1]"));
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
        SceneChannel first = outcome.Snapshot!.GetChannel(0), second = outcome.Snapshot.GetChannel(1);
        Assert.AreEqual((1, 1), (first.Log, second.Log));
        Assert.AreEqual((SceneReferenceState.Unresolved, "path", 0), (first.TargetState, first.TargetAttributeName, first.ContextSet));
        Assert.AreEqual((SceneReferenceState.Concrete, "map", 1), (second.TargetState, second.TargetAttributeName, second.ContextSet));
    }

    /// <summary>
    /// Cuts the stream after every byte of the "input" member. The expected answer comes only from comparing texts:
    /// the first byte that differs from the true member decides, once it has arrived.
    /// </summary>
    [TestMethod]
    [DataRow("9312", 0, DisplayName = "true length and hash")]
    [DataRow("93", 0, DisplayName = "shorter number")]
    [DataRow("93120", 0, DisplayName = "longer number")]
    [DataRow("9322", 0, DisplayName = "other number")]
    [DataRow("-9312", 0, DisplayName = "negative number")]
    [DataRow("9312", 1, DisplayName = "first hash digit wrong")]
    [DataRow("9312", 64, DisplayName = "last hash digit wrong")]
    [DataRow("9312", -1, DisplayName = "lower-case hash")]
    public void InputIdentityIsJudgedByteByByte(string length, int wrongDigit)
    {
        const string head = "{\"schemaVersion\":1,\"workerBuild\":\"fixture-worker/1\",\"ruleset\":\"fixture-ruleset/1\"";
        var hash = SHA256.HashData("input"u8);
        var trueHash = Convert.ToHexString(hash);
        var digits = trueHash.ToCharArray();
        if (wrongDigit > 0)
        {
            digits[wrongDigit - 1] = digits[wrongDigit - 1] == '0' ? '1' : '0';
        }

        var text = $",\"input\":{{\"length\":{length},\"sha256\":\"{(wrongDigit < 0 ? trueHash.ToLowerInvariant() : new string(digits))}\"";
        var truth = $",\"input\":{{\"length\":9312,\"sha256\":\"{trueHash}\"";
        var differs = Enumerable.Range(0, text.Length).Where(i => i >= truth.Length || text[i] != truth[i]).Append(int.MaxValue).First();
        var hashStart = text.IndexOf("sha256\":\"", StringComparison.Ordinal) + 9;
        for (var cut = 0; cut <= text.Length; cut++)
        {
            foreach (var order in new[] { "host first", "host last", "host never" })
            {
                var identity = new InputIdentityCheck(9312);
                if (order == "host first")
                {
                    Assert.IsTrue(identity.SetStreamed(hash));
                }

                var bytes = Encoding.ASCII.GetBytes(head + text[..cut]);
                using var reader = new WorkerOutputReader(new Trickle([2, 0, 0, 1, 0, .. bytes], 3), WorkerProtocol.MaximumOutputBytes, CancellationToken.None);
                var rejected = false;
                try
                {
                    new ResultReader(reader, Fixture, identity).Read();
                }
                catch (ProtocolViolationException)
                {
                    rejected = true;
                }
                catch (IncompleteOutputException)
                {
                    rejected = order == "host last" && !identity.SetStreamed(hash);
                }

                // Without the host's hash, a well-formed but wrong hash cannot be contradicted.
                var provable = order != "host never" || differs < hashStart || wrongDigit < 0;
                Assert.AreEqual(provable && cut > differs, rejected, $"{order}, cut after '{text[..cut]}'");
            }
        }
    }

    [TestMethod]
    [DataRow("duplicate key", "\"ruleset\":", "\"workerBuild\":", "json-member")]
    [DataRow("unknown member", "\"diagnostics\":", "\"extra\":[],\"diagnostics\":", "json-member")]
    [DataRow("wrong schema", "\"schemaVersion\":1", "\"schemaVersion\":2", "schema-version")]
    [DataRow("wrong build", "fixture-worker/1", "fixture-worker/2", "worker-build")]
    [DataRow("wrong ruleset", "fixture-ruleset/1", "fixture-ruleset/1x", "worker-ruleset")]
    [DataRow("wrong profile", "\"formatVersion\":20", "\"formatVersion\":21", "document-profile")]
    [DataRow("wrong input hash", "@SHA@", "0000000000000000000000000000000000000000000000000000000000000000", "input-identity")]
    [DataRow("wrong input length", "@LEN@", "5", "input-identity")]
    [DataRow("fraction", "\"passes\":1", "\"passes\":1.0", "json-member")]
    [DataRow("exponent", "\"passes\":1", "\"passes\":1e0", "json-member")]
    [DataRow("leading zero", "\"passes\":1", "\"passes\":01", "json-integer")]
    [DataRow("negative zero", "\"passes\":1", "\"passes\":-0", "json-integer")]
    [DataRow("above int32", "\"passes\":1", "\"passes\":2147483648", "json-integer")]
    [DataRow("far above int64", "\"passes\":1", "\"passes\":99999999999999999999999", "json-integer")]
    [DataRow("null", "\"rootName\":-1", "\"rootName\":null", "json-integer")]
    [DataRow("whitespace", "\"passes\":1", "\"passes\": 1", "json-integer")]
    [DataRow("nested value", "[0,1,2,-1,1,3,3,-1,0]", "[[0],1,2,-1,1,3,3,-1,0]", "json-integer")]
    [DataRow("long row", "[1,1,2,-1,2]", "[1,1,2,-1,2,0]", "json-structure")]
    [DataRow("invalid UTF-8", "\"note\"", "\"no\u00FFte\"", "json-utf8")]
    [DataRow("overlong UTF-8", "\"note\"", "\"\u00C0\u0080\"", "json-utf8")]
    [DataRow("UTF-8 surrogate", "\"note\"", "\"\u00ED\u00A0\u0080\"", "json-utf8")]
    [DataRow("cut UTF-8 sequence", "\"note\"", "\"\u00E2\u0082\"", "json-utf8")]
    [DataRow("lone surrogate escape", "\"note\"", "\"\\ud800\"", "json-control-character|json-escape")]
    [DataRow("unknown escape", "\"note\"", "\"\\x\"", "json-escape")]
    [DataRow("raw control character", "\"note\"", "\"\u0001\"", "json-control-character")]
    [DataRow("data after the value", "[\"note\"]}", "[\"note\"]} ", "payload-trailing-data")]
    [DataRow("value ends early", "[\"note\"]}", "[\"note\"]", "payload-truncated")]
    public async Task InvalidJsonOrIdentityIsRejected(string name, string original, string replacement, string code)
    {
        Assert.IsTrue(Valid.Contains(original, StringComparison.Ordinal), name);
        var outcome = await Send(Valid.Replace(original, replacement, StringComparison.Ordinal));
        AssertFailed(outcome, SceneAnalysisClass.InternalFailure);
        CollectionAssert.Contains(code.Split('|'), outcome.Code);
    }

    [TestMethod]
    [DataRow("second RESULT", "send=RRE count=3", "frame-order")]
    [DataRow("END before RESULT", "send=ERE count=3", "frame-order")]
    [DataRow("second END", "send=REE count=3", "bytes-after-end")]
    [DataRow("bytes after END", "send=REx count=3", "bytes-after-end")]
    [DataRow("unknown frame", "frame=9 count=3", "frame-unknown")]
    [DataRow("oversize frame", "frame=2 length=4294967295 count=3", "frame-oversize")]
    [DataRow("repeated phase", "phases=1,1 count=3", "phase-order")]
    [DataRow("phases out of order", "phases=2,1 count=3", "phase-order")]
    [DataRow("unknown phase", "phases=4 count=3", "phase-order")]
    [DataRow("wrong END hash", "badhash=1 count=3", "end-hash")]
    [DataRow("wrong END count", "count=4", "end-count")]
    public async Task InvalidFramingIsRejected(string name, string options, string code)
    {
        var outcome = await Send(Valid, options);
        AssertFailed(outcome, SceneAnalysisClass.InternalFailure, code);
        Assert.IsNotNull(name);
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("phases= ", 5)]
    public async Task PhasesAreOptional(string options, int unused)
    {
        var outcome = await Send(Valid, $"{options}{(options.Length > 0 ? "" : "phases=1 ")}count=3");
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, $"{outcome.Code} {unused}");
    }

    /// <summary>Every prefix of a valid stream is "incomplete", never "corrupt", and is never accepted.</summary>
    [TestMethod]
    public void EveryPrefixIsIncompleteAndEveryBitFlipIsRejected()
    {
        var stream = ValidStream();
        Assert.AreEqual(3, Read(stream, 1).Occurrences.Count, "One byte per read must give the same result.");
        for (var length = 0; length < stream.Length; length++)
        {
            Assert.ThrowsExactly<IncompleteOutputException>(() => Read(stream[..length], 7), $"prefix {length}");
        }

        for (var index = 0; index < stream.Length; index++)
        {
            var damaged = (byte[])stream.Clone();
            damaged[index] ^= 1;
            try
            {
                Read(damaged, 4096);
                Assert.Fail($"accepted a flipped bit at {index}");
            }
            catch (Exception exception) when (exception is ProtocolViolationException or IncompleteOutputException)
            {
                // Rejected, as required.
            }
        }
    }

    [TestMethod]
    public void EveryPossibleOutputLimitIsEnforcedAtItsExactByte()
    {
        var stream = ValidStream();
        var frames = new List<(int Start, int Payload)>();
        for (var at = 0; at < stream.Length; at += 5 + frames[^1].Payload)
        {
            frames.Add((at, BinaryPrimitives.ReadInt32LittleEndian(stream.AsSpan(at + 1))));
        }

        foreach (var chunk in new[] { 1, 40, 65536 })
        {
            Assert.AreEqual(3, Read(stream, chunk, stream.Length).Occurrences.Count, "Exactly the limit is allowed.");
            for (var limit = 0; limit <= stream.Length; limit++)
            {
                var sent = limit < stream.Length ? stream : [.. stream, 0];
                using var reader = new WorkerOutputReader(new Trickle(sent, chunk), limit, CancellationToken.None);
                var code = Assert.ThrowsExactly<ProtocolViolationException>(() => new ResultReader(reader, Fixture, new InputIdentityCheck(5)).Read()).Code;

                // A header that arrives whole but promises more than is left is refused at once. Otherwise the crossing byte decides.
                var promised = frames.Any(frame => frame.Start + 5 <= limit && frame.Start + 5 + frame.Payload > limit);
                Assert.AreEqual(promised ? "frame-oversize" : "output-limit", code, $"limit {limit}");
                Assert.IsTrue(promised ? reader.BytesReceived <= limit : reader.BytesReceived == limit + 1, $"limit {limit}: {reader.BytesReceived}");
            }
        }
    }

    [TestMethod]
    public void EscapesAndUnicodeDecodeExactly()
    {
        var text = Valid.Replace("[\"note\"]", "[\"\\\"\\\\\\/\\b\\f\\n\\r\\t\\u00e9\\ud83d\\ude00\u00E2\u0082\u00AC\"]", StringComparison.Ordinal);
        foreach (var chunk in new[] { 1, 2, 3, 5, 65536 })
        {
            var tables = Read(Frames(text), chunk);
            Assert.AreEqual("\"\\/\b\f\n\r\té😀€\n", Encoding.UTF8.GetString(tables.Diagnostics));
        }
    }

    [TestMethod]
    public void EscapesAreDecodedWithoutAllocatingForEach()
    {
        var escapes = string.Concat(Enumerable.Repeat("\\u00e9\\u00E9", 200_000));
        var stream = Frames(Valid.Replace("[\"note\"]", $"[\"{escapes}\"]", StringComparison.Ordinal));
        Read(stream, 65536);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var tables = Read(stream, 65536);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.AreEqual(800_000, tables.DiagnosticBytes);
        Assert.IsTrue(allocated < 6 * 1024 * 1024, $"{allocated}"); // the fixed segments; four strings per escape would add over 50 MB
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void RetainedTextNeverEndsInsideACharacter(int lead)
    {
        foreach (var character in new[] { "\u00e9", "\u20ac", "\U0001F600" })
        {
            var text = new string('a', lead) + string.Concat(Enumerable.Repeat(character, 40_000));
            var json = Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));
            var tables = Read(Frames(Valid.Replace("[\"note\"]", $"[\"{json}\"]", StringComparison.Ordinal)), 65536);
            var kept = Encoding.UTF8.GetString(tables.Diagnostics);
            Assert.IsTrue(text.StartsWith(kept, StringComparison.Ordinal), "Ends in a replacement character.");
            Assert.IsTrue(tables.Diagnostics.Length is > 64 * 1024 - 4 and <= 64 * 1024);
        }

        Assert.AreEqual(3, Utf8.WithoutPartialEnd("a\u00e9"u8).Length, "A complete character is kept.");
    }

    [TestMethod]
    public void LongStringsMaterializeAcrossSegments()
    {
        var text = string.Concat(Enumerable.Repeat("a\u00e9\u20ac\U0001F600", 350_000)); // 3.5 MB: characters straddle the 1 MiB segments
        var arena = new StringArena();
        arena.BeginString();
        arena.Append("x"u8);
        arena.BeginString();
        arena.Append(Encoding.UTF8.GetBytes(text));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = arena.Materialize(1);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.AreEqual(text, result);
        Assert.IsTrue(allocated < 2L * text.Length + 10_000, $"{allocated}: a second full copy was made.");
    }

    [TestMethod]
    public void WireEnumsAreContiguous()
    {
        foreach (var type in new[]
        {
            typeof(SceneElementState), typeof(DmxValueType), typeof(DmxValueShape), typeof(SceneAttributeState), typeof(SceneValueState), typeof(SceneRelationKind),
            typeof(SceneReferenceState), typeof(SceneLane), typeof(SceneReachability), typeof(SceneAssociationState), typeof(SceneMapBindingState),
            typeof(SceneMapUnknownReason), typeof(SceneFindingKind), typeof(SceneFindingSubject)
        })
        {
            var values = Enum.GetValues(type).Cast<int>().Order().ToArray();
            Assert.AreEqual(values.Length - 1, values[^1] - values[0], type.Name);
        }
    }

    [TestMethod]
    public void ReservedStatusesAvoidKnownExitCodes()
    {
        int[] reserved = [WorkerProtocol.ExitMemoryExhausted, WorkerProtocol.ExitDamagedDocument, WorkerProtocol.ExitInputFailure];
        Assert.AreEqual(3, reserved.Distinct().Count());
        foreach (var status in reserved)
        {
            CollectionAssert.DoesNotContain(new[] { 0, 1, 259, WorkerProtocol.HostTerminationStatus, WorkerProtocol.ExitWorkerFailure }, status);
            Assert.IsTrue(status > 0, "NTSTATUS and HRESULT failures have the high bit set.");
        }
    }

    private static byte[] ValidStream() => Frames(Valid);

    private static byte[] Frames(string template)
    {
        var json = Encoding.Latin1.GetBytes(template.Replace("@LEN@", "5", StringComparison.Ordinal).Replace("@SHA@", new string('A', 64), StringComparison.Ordinal));
        using var stream = new MemoryStream();
        void Frame(byte type, byte[] payload)
        {
            Span<byte> length = stackalloc byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, payload.Length);
            stream.WriteByte(type);
            stream.Write(length);
            stream.Write(payload);
        }

        Frame(1, [1]);
        Frame(1, [2]);
        Frame(1, [3]);
        Frame(2, json);
        Frame(3, [.. SHA256.HashData(json), 3, 0, 0, 0, 0, 0, 0, 0]);
        return stream.ToArray();
    }

    private static ResultTables Read(byte[] bytes, int chunk, long limit = WorkerProtocol.MaximumOutputBytes)
    {
        using var reader = new WorkerOutputReader(new Trickle(bytes, chunk), limit, CancellationToken.None);
        return new ResultReader(reader, Fixture, new InputIdentityCheck(5)).Read();
    }

    private sealed class Trickle(byte[] bytes, int chunk) : MemoryStream(bytes)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, chunk));
    }
}
