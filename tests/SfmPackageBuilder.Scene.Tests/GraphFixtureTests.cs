using System.Globalization;
using SfmPackageBuilder.Scene.Analysis;
using static SfmPackageBuilder.Scene.Tests.Harness;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>
/// S1-G01..G14 and G18 through the real serializer, pipes, host validation and handoff. Expected facts are
/// hand-written statements, so matching serializer and reader defects cannot hide a lost association.
/// </summary>
[TestClass]
public sealed class GraphFixtureTests
{
    private const string Any = "OtherReachable map=Unknown";

    [TestMethod]
    public async Task G01_IdenticalElementsStayDistinct() => await Expect("G01",
        "element DmeThing 'same' id-1", "element DmeThing 'same' id-2",
        "attribute id-1.value String Scalar Present", "attribute id-2.value String Scalar Present",
        $"value id-1.value = 'equal' @ {Any}", $"value id-2.value = 'equal' @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G02_ArrayMultiplicityPositionAndDirectionSurvive() => await Expect("G02",
        "element DmeList 'source'", "element DmeThing 'target'",
        "attribute source.names String Array Present length=4", "attribute source.items Element Array Present length=3",
        $"value source.names[0] = 'x' @ {Any}", $"value source.names[1] = 'y' @ {Any}",
        $"value source.names[2] = 'x' @ {Any}", $"value source.names[3] = 'X' @ {Any}",
        $"relation source.items[0] Reference Concrete target @ {Any}", $"relation source.items[1] Reference Concrete source @ {Any}",
        $"relation source.items[2] Reference Concrete target @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G03_SharedMaterialKeepsBothOwners() => await Expect("G03",
        "element DmeMaterial 'shared'", "element DmeGameModel 'ModelA'", "element DmeGameModel 'ModelB'",
        "attribute ModelA.materials Element Array Present length=1", "attribute ModelB.materials Element Array Present length=1",
        "attribute shared.mtlName String Scalar Present",
        "relation ModelA.materials[0] MaterialOwnership Concrete shared @ OtherReachable owner=ModelA map=Unknown",
        "relation ModelB.materials[0] MaterialOwnership Concrete shared @ OtherReachable owner=ModelB map=Unknown",
        "value shared.mtlName = 'models/shared' @ OtherReachable owner=ModelA map=Unknown | OtherReachable owner=ModelB map=Unknown",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G04_CyclesAndSelfReferencesAreAccepted() => await Expect("G04",
        "element DmeNode 'A'", "element DmeNode 'B'", "element DmeNode 'Self'",
        "attribute A.next Element Scalar Present", "attribute B.next Element Scalar Present", "attribute Self.next Element Scalar Present",
        $"relation A.next Reference Concrete B @ {Any}", $"relation B.next Reference Concrete A @ {Any}", $"relation Self.next Reference Concrete Self @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G05_TimelineAndBinContextsBothSurvive() => await Expect("G05",
        "element DmeFilmClip 'shot1'", "element DmeFilmClip 'binClip'", "element DmeGameModel 'hero'",
        "attribute hero.modelName String Scalar Present",
        "value hero.modelName = 'models/hero.mdl' @ ActiveTimelineShot in=shot1 map=Unknown | Bin in=binClip map=Unknown",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G06_OwnerShotAndMapCombinationsAreNotInvented() => await Expect("G06",
        "element DmeMaterial 'M'", "element DmeGameModel 'ModelA'", "element DmeGameModel 'ModelB'", "element DmeFilmClip 'Shot1'", "element DmeFilmClip 'Shot2'",
        "attribute Shot1.mapname String Scalar Present", "attribute Shot2.mapname String Scalar Present",
        "attribute ModelA.materials Element Array Present length=1", "attribute ModelB.materials Element Array Present length=1",
        "attribute M.mtlName String Scalar Present",
        "map Explicit subject=Shot1 own=Shot1.mapname from=Shot1.mapname rule=- None", "map Explicit subject=Shot2 own=Shot2.mapname from=Shot2.mapname rule=- None",
        "value Shot1.mapname = 'maps/one.bsp' @ ActiveTimelineShot in=Shot1 owner=ModelA map=Explicit:Shot1.mapname",
        "value Shot2.mapname = 'maps/two.bsp' @ ActiveTimelineShot in=Shot2 owner=ModelB map=Explicit:Shot2.mapname",
        "relation ModelA.materials[0] MaterialOwnership Concrete M @ ActiveTimelineShot in=Shot1 owner=ModelA map=Explicit:Shot1.mapname",
        "relation ModelB.materials[0] MaterialOwnership Concrete M @ ActiveTimelineShot in=Shot2 owner=ModelB map=Explicit:Shot2.mapname",
        "value M.mtlName = 'm' @ ActiveTimelineShot in=Shot1 owner=ModelA map=Explicit:Shot1.mapname | ActiveTimelineShot in=Shot2 owner=ModelB map=Explicit:Shot2.mapname");

    [TestMethod]
    public async Task G07_OverridesStayWithTheirMaterialAndModel() => await Expect("G07",
        "element DmeGameModel 'ModelA'", "element DmeGameModel 'ModelB'", "element DmeMaterial 'ModelA-material'", "element DmeMaterial 'ModelB-material'",
        "attribute ModelA.materials Element Array Present length=1", "attribute ModelB.materials Element Array Present length=1",
        "attribute ModelA-material.mtlName String Scalar Present", "attribute ModelB-material.mtlName String Scalar Present",
        "attribute ModelA-material.$envmapmask String Scalar Present", "attribute ModelB-material.$envmapmask String Scalar Present",
        "attribute ModelA-material.$envmaptint Vector3 Scalar Present", "attribute ModelB-material.$envmaptint Vector3 Scalar Present",
        "relation ModelA.materials[0] MaterialOwnership Concrete ModelA-material @ OtherReachable owner=ModelA map=Unknown",
        "relation ModelB.materials[0] MaterialOwnership Concrete ModelB-material @ OtherReachable owner=ModelB map=Unknown",
        "value ModelA-material.mtlName = 'models/same' @ OtherReachable owner=ModelA map=Unknown",
        "value ModelB-material.mtlName = 'models/same' @ OtherReachable owner=ModelB map=Unknown",
        "value ModelA-material.$envmapmask = 'masks/a' @ OtherReachable owner=ModelA map=Unknown",
        "value ModelB-material.$envmapmask = 'masks/b' @ OtherReachable owner=ModelB map=Unknown",
        "value ModelA-material.$envmaptint = '0.25 1 -0.1' @ OtherReachable owner=ModelA map=Unknown",
        "value ModelB-material.$envmaptint = '0.5 1 -0.1' @ OtherReachable owner=ModelB map=Unknown",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G08_StaticDrivenAndIndeterminateSelectorsDiffer() => await Expect("G08",
        "element DmeGameModel 'static'", "element DmeGameModel 'driven'", "element DmeGameModel 'unclear'", "element DmeChannel 'skin_channel'", "element DmeIntLog 'skin log'",
        "attribute static.skin Int32 Scalar Present", "attribute static.body Int32 Scalar Present", "attribute driven.skin Int32 Scalar Present",
        "attribute unclear.skin Unknown Unknown Indeterminate",
        "value static.skin = 2 @ OtherReachable owner=static map=Unknown", "value static.body = 5 @ OtherReachable owner=static map=Unknown",
        "value driven.skin = 1 @ OtherReachable owner=driven map=Unknown", "value unclear.skin Indeterminate @ OtherReachable owner=unclear map=Unknown",
        "channel skin_channel Concrete driven 'skin' -> driven.skin log=Concrete:skin log @ OtherReachable owner=driven map=Unknown",
        "finding Indeterminate Occurrence unclear.skin - @ OtherReachable owner=unclear map=Unknown",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G09_PresetGroupStatesStayWithTheirFile() => await Expect("G09",
        "element DmePresetGroupInfo 'empty'", "element DmePresetGroupInfo 'nonempty'", "element DmePresetGroupInfo 'absent'",
        "element DmePresetGroupInfo 'damaged'", "element DmePresetGroupInfo 'indeterminate'", "element DmePresetGroup 'face'",
        "attribute empty.filenameBase String Scalar Present", "attribute nonempty.filenameBase String Scalar Present", "attribute absent.filenameBase String Scalar Present",
        "attribute damaged.filenameBase String Scalar Present", "attribute indeterminate.filenameBase String Scalar Present",
        "attribute empty.presetGroups Element Array Present length=0", "attribute nonempty.presetGroups Element Array Present length=1",
        "attribute absent.presetGroups Unknown Unknown Absent", "attribute damaged.presetGroups Unknown Unknown Damaged",
        "attribute indeterminate.presetGroups Unknown Unknown Indeterminate",
        $"value empty.filenameBase = 'presets/empty' @ {Any}", $"value nonempty.filenameBase = 'presets/nonempty' @ {Any}", $"value absent.filenameBase = 'presets/absent' @ {Any}",
        $"value damaged.filenameBase = 'presets/damaged' @ {Any}", $"value indeterminate.filenameBase = 'presets/indeterminate' @ {Any}",
        $"relation nonempty.presetGroups[0] Reference Concrete face @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G10_SharedStringLogKeepsEachTarget() => await Expect("G10",
        "element DmeStringLog 'shared log'", "element DmeStringLogLayer 'layer0'", "element DmeGameModel 'target'", "element DmeChannel 'c-model'", "element DmeChannel 'c-part'",
        "attribute shared log.defaultvalue String Scalar Present", "attribute shared log.layers Element Array Present length=1", "attribute layer0.values String Array Present length=2",
        "attribute target.modelName String Scalar Present", "attribute target.parts String Array Present length=3",
        $"value shared log.defaultvalue = 'default/path' @ {Any}", $"value layer0.values[0] = 'layer/one' @ {Any}", $"value layer0.values[1] = 'layer/two' @ {Any}",
        $"value target.modelName = 'static/path' @ {Any}", $"relation shared log.layers[0] LogLayer Concrete layer0 @ {Any}",
        $"channel c-model Concrete target 'modelName' -> target.modelName log=Concrete:shared log @ {Any}",
        $"channel c-part Concrete target 'parts'[2] -> target.parts log=Concrete:shared log @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G11_UnresolvedChannelTargetStaysExplicit() => await Expect("G11",
        "element DmeStringLog 'log'", "element DmeChannel 'unresolved'", "element DmeChannel 'unsupported'",
        $"channel unresolved Unresolved - 'lost' -> - log=Concrete:log @ {Any}", $"channel unsupported Unsupported - - -> - log=Null:- @ {Any}",
        $"finding Indeterminate Channel unresolved - @ {Any}", $"finding Unsupported Channel unsupported 'channel target kind' @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G12_MapDeclarationsAndBindingsStaySeparate() => await Expect("G12",
        "element DmeFilmClip 'film'", "element DmeFilmClip 'explicit'", "element DmeFilmClip 'inherits'", "element DmeFilmClip 'ambiguous'", "element DmeFilmClip 'missing'",
        "attribute film.mapname String Scalar Present", "attribute film.shots Element Array Present length=4", "attribute explicit.mapname String Scalar Present",
        "attribute inherits.mapname String Scalar Present", "attribute ambiguous.mapname String Scalar Present", "attribute missing.mapname Unknown Unknown Absent",
        "map Explicit subject=film own=film.mapname from=film.mapname rule=- None", "map Explicit subject=explicit own=explicit.mapname from=explicit.mapname rule=- None",
        "map Inherited subject=inherits own=inherits.mapname from=film.mapname rule='synthetic.film-map' None",
        "map Unknown subject=ambiguous own=ambiguous.mapname from=- rule=- EmptyDeclaration", "map Unknown subject=missing own=missing.mapname from=- rule=- MissingDeclaration",
        "value film.mapname = 'maps/film.bsp' @ ActiveClipOutsideShot in=film map=Explicit:film.mapname",
        "value explicit.mapname = 'maps/shot.bsp' @ ActiveTimelineShot in=explicit map=Explicit:explicit.mapname",
        "value inherits.mapname = '' @ ActiveTimelineShot in=inherits map=Inherited:film.mapname", "value ambiguous.mapname = '' @ ActiveTimelineShot in=ambiguous map=Unknown",
        "relation film.shots[0] Reference Concrete explicit @ ActiveClipOutsideShot in=film map=Explicit:film.mapname",
        "relation film.shots[1] Reference Concrete inherits @ ActiveClipOutsideShot in=film map=Explicit:film.mapname",
        "relation film.shots[2] Reference Concrete ambiguous @ ActiveClipOutsideShot in=film map=Explicit:film.mapname",
        "relation film.shots[3] Reference Concrete missing @ ActiveClipOutsideShot in=film map=Explicit:film.mapname",
        "finding Indeterminate MapBinding missing - @ ActiveTimelineShot in=missing map=Unknown");

    [TestMethod]
    public async Task G13_NullStubUnknownAndUnresolvedReferencesDiffer() => await Expect("G13",
        "element DmeHolder 'holder'", "stub stub-guid",
        "attribute holder.nothing Element Scalar Present", "attribute holder.external Element Scalar Present", "attribute holder.mystery Element Scalar Present", "attribute holder.lost Element Scalar Present",
        $"relation holder.nothing Reference Null - @ {Any}", $"relation holder.external Reference Stub stub-guid @ {Any}",
        $"relation holder.mystery Unknown Concrete holder @ {Any}", $"relation holder.lost Reference Unresolved - @ {Any}",
        $"finding Stub Element stub-guid - @ {Any}", $"finding Indeterminate Relation holder.mystery - @ {Any}", $"finding Indeterminate Relation holder.lost - @ {Any}",
        "map Unknown subject=- own=- from=- rule=- Ambiguous");

    [TestMethod]
    public async Task G14_FindingsSurviveDiagnosticTruncation()
    {
        const string shot = "ActiveTimelineShot in=shot map=Unknown";
        var snapshot = await Expect("G14",
            "element DmeFilmClip 'shot'", "element DmeMystery 'mystery'",
            "attribute mystery.somePath String Scalar Present", "attribute mystery.blob Binary Scalar Present",
            $"value mystery.somePath = 'maybe/a/file.vtf' @ {shot}", $"value mystery.blob NotCarried @ {shot}",
            $"finding UnclassifiedString Occurrence mystery.somePath - @ {shot}", $"finding UnqualifiedBinary Attribute mystery.blob - @ {shot}",
            $"finding Unsupported Element mystery 'loader DmeMystery' @ {shot}",
            "map Unknown subject=- own=- from=- rule=- Ambiguous");
        Assert.AreEqual(40 * 4096, snapshot.DiagnosticBytes);
        Assert.AreEqual(64 * 1024, snapshot.Diagnostics.Length);
    }

    [TestMethod]
    public async Task G18_DenseSharedGraphStaysCompact()
    {
        var snapshot = await Accept("graph name=G18");
        Assert.AreEqual(60 * 60, snapshot.RelationCount);
        Assert.AreEqual(40, snapshot.ContextCount);
        Assert.AreEqual(1, snapshot.ContextSetCount, "One shared set, not 3,600 copies or enumerated paths.");
        Assert.AreEqual(40, snapshot.GetContextSet(0).Length);
        for (var i = 0; i < snapshot.RelationCount; i++)
        {
            var relation = snapshot.GetRelation(i);
            Assert.AreEqual(i / 60, snapshot.GetAttribute(relation.Attribute).Element);
            Assert.AreEqual(i % 60, relation.Position);
            Assert.AreEqual(i % 60, relation.Target);
        }

        Assert.IsTrue(snapshot.RetainedBytes < 8 * 1024 * 1024, $"{snapshot.RetainedBytes}");
    }

    private static async Task<SceneAnalysisSnapshot> Expect(string fixture, params string[] expected)
    {
        var snapshot = await Accept($"graph name={fixture}");
        CollectionAssert.AreEquivalent(expected, Facts.Describe(snapshot), string.Join('\n', Facts.Describe(snapshot)));
        return snapshot;
    }
}

/// <summary>States a snapshot's facts by name, with no row numbers.</summary>
internal static class Facts
{
    public static string[] Describe(SceneAnalysisSnapshot s)
    {
        var facts = new List<string>();
        for (var i = 0; i < s.ElementCount; i++)
        {
            var element = s.GetElement(i);
            facts.Add(element.State == SceneElementState.Stub
                ? $"stub {element.Identity}"
                : $"element {element.ClassName} '{element.Name}'{(element.Identity is null ? "" : " " + element.Identity)}");
        }

        for (var i = 0; i < s.AttributeCount; i++)
        {
            var a = s.GetAttribute(i);
            facts.Add($"attribute {Attribute(s, i)} {a.Type} {a.Shape} {a.State}{(a.ArrayLength is { } length ? $" length={length}" : "")}");
        }

        for (var i = 0; i < s.OccurrenceCount; i++)
        {
            var o = s.GetOccurrence(i);
            var value = o.State != SceneValueState.Value ? $" {o.State}" : o.Integer is { } number ? $" = {number.ToString(CultureInfo.InvariantCulture)}" : $" = '{o.Text}'";
            facts.Add($"value {Attribute(s, o.Attribute)}{Position(o.Position)}{value} @ {Contexts(s, o.ContextSet)}");
        }

        for (var i = 0; i < s.RelationCount; i++)
        {
            var r = s.GetRelation(i);
            facts.Add($"relation {Attribute(s, r.Attribute)}{Position(r.Position)} {r.Kind} {r.State} {Element(s, r.Target)} @ {Contexts(s, r.ContextSet)}");
        }

        for (var i = 0; i < s.ChannelCount; i++)
        {
            var c = s.GetChannel(i);
            facts.Add($"channel {Element(s, c.Element)} {c.TargetState} {Element(s, c.Target)} {Quote(c.TargetAttributeName)}{Position(c.TargetPosition)} -> "
                + $"{Attribute(s, c.TargetAttribute)} log={c.LogState}:{Element(s, c.Log)} @ {Contexts(s, c.ContextSet)}");
        }

        for (var i = 0; i < s.MapBindingCount; i++)
        {
            var m = s.GetMapBinding(i);
            facts.Add($"map {m.State} subject={Element(s, m.Subject)} own={Attribute(s, m.OwnDeclaration)} from={Attribute(s, m.Declaration)} rule={Quote(m.Rule)} {m.Reason}");
        }

        for (var i = 0; i < s.FindingCount; i++)
        {
            var f = s.GetFinding(i);
            var subject = f.Subject switch
            {
                SceneFindingSubject.Element => Element(s, f.SubjectIndex),
                SceneFindingSubject.Attribute => Attribute(s, f.SubjectIndex),
                SceneFindingSubject.Occurrence => Attribute(s, s.GetOccurrence(f.SubjectIndex!.Value).Attribute),
                SceneFindingSubject.Relation => Attribute(s, s.GetRelation(f.SubjectIndex!.Value).Attribute),
                SceneFindingSubject.Channel => Element(s, s.GetChannel(f.SubjectIndex!.Value).Element),
                SceneFindingSubject.MapBinding => Element(s, s.GetMapBinding(f.SubjectIndex!.Value).Subject),
                _ => "-"
            };
            facts.Add($"finding {f.Kind} {f.Subject} {subject} {Quote(f.Detail)} @ {Contexts(s, f.ContextSet!.Value)}");
        }

        return [.. facts];
    }

    private static string Quote(string? value) => value is null ? "-" : $"'{value}'";

    private static string Position(int? position) => position is { } value ? $"[{value}]" : "";

    private static string Element(SceneAnalysisSnapshot s, int? index) => index is { } i ? s.GetElement(i).Identity ?? s.GetElement(i).Name! : "-";

    private static string Attribute(SceneAnalysisSnapshot s, int? index) =>
        index is { } i ? $"{Element(s, s.GetAttribute(i).Element)}.{s.GetAttribute(i).Name}" : "-";

    private static string Contexts(SceneAnalysisSnapshot s, int set) => string.Join(" | ", s.GetContextSet(set).Select(index =>
    {
        var c = s.GetContext(index);
        var map = s.GetMapBinding(c.MapBinding);
        return $"{c.Lane}{(c.Container is null ? "" : $" in={Element(s, c.Container)}")}{(c.Owner is null ? "" : $" owner={Element(s, c.Owner)}")}"
            + $" map={map.State}{(map.Declaration is null ? "" : $":{Attribute(s, map.Declaration)}")}";
    }).Order(StringComparer.Ordinal));
}
