using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.SceneWorker.Decoding;
using SfmPackageBuilder.SceneWorker.Protocol;
using D = SfmPackageBuilder.SceneWorker.Protocol.ResultDocument;

namespace SfmPackageBuilder.Scene.FixtureWorker;

/// <summary>
/// Synthetic logical graphs for S1-G01..G14 and G18. They state facts only; none of them models qualified SFM
/// behavior. The expected facts are written separately, by hand, in the tests.
/// </summary>
internal sealed class GraphFixtures(string name) : ISessionDecoder
{
    public const string SyntheticMapRule = "synthetic.film-map";
    private readonly D doc = new() { RootClass = "DmElement", RootName = "session" };
    private int nextId;

    public D Decode(byte[] document, Action<byte> reportPhase)
    {
        reportPhase(2);
        Build();
        doc.ElementTotal = Math.Max(1, nextId);
        doc.StubTotal = doc.Elements.Count(item => item.State == SceneElementState.Stub);
        doc.AttributeTotal = doc.Attributes.Count(item => item.State != SceneAttributeState.Absent);
        doc.ArrayItemTotal = doc.Attributes.Sum(item => Math.Max(0, item.Length));
        doc.ReferenceTotal = doc.Relations.Count;
        reportPhase(3);
        return doc;
    }

    private void Build()
    {
        switch (name)
        {
            case "G01": IdenticalElements(); break;
            case "G02": RepeatedArrayValues(); break;
            case "G03": SharedMaterial(); break;
            case "G04": Cycles(); break;
            case "G05": TimelineAndBin(); break;
            case "G06": OwnersInDifferentShots(); break;
            case "G07": SameNameDifferentOverrides(); break;
            case "G08": Selectors(); break;
            case "G09": Presets(); break;
            case "G10": StringLogs(); break;
            case "G11": UnresolvedChannel(); break;
            case "G12": Maps(); break;
            case "G13": ReferenceStates(); break;
            case "G14": Findings(); break;
            case "G18": DenseGraph(); break;
            default: throw new ArgumentException(name);
        }
    }

    private int Element(string type, string? label, string? identity = null) =>
        D.Add(doc.Elements, new(nextId++, SceneElementState.Concrete, type, label, identity));

    private int Stub(string identity) => D.Add(doc.Elements, new(nextId++, SceneElementState.Stub, null, null, identity));

    private int Attr(int element, string attribute, DmxValueType type, int length = -1) =>
        D.Add(doc.Attributes, new(element, attribute, type, length < 0 ? DmxValueShape.Scalar : DmxValueShape.Array, SceneAttributeState.Present, length));

    private int Missing(int element, string attribute, SceneAttributeState state) =>
        D.Add(doc.Attributes, new(element, attribute, DmxValueType.Unknown, DmxValueShape.Unknown, state, -1));

    private int UnknownMap(SceneMapUnknownReason reason = SceneMapUnknownReason.Ambiguous) =>
        D.Add(doc.Maps, new(null, null, SceneMapBindingState.Unknown, null, null, reason));

    private int Context(SceneLane lane, int? container, int? owner, int map) => D.Add(doc.Contexts, new(
        lane, lane == SceneLane.Unreachable ? SceneReachability.Unreachable : SceneReachability.Reachable,
        container is null ? (lane is SceneLane.OtherReachable or SceneLane.Unreachable ? SceneAssociationState.None : SceneAssociationState.Unknown) : SceneAssociationState.Known,
        container, owner is null ? SceneAssociationState.None : SceneAssociationState.Known, owner, map));

    private int Text(int attribute, string value, int? position, params int[] contexts) =>
        D.Add(doc.Occurrences, new(attribute, position, SceneValueState.Value, value, null, contexts));

    private int Number(int attribute, int value, int? position, params int[] contexts) =>
        D.Add(doc.Occurrences, new(attribute, position, SceneValueState.Value, null, value, contexts));

    private int Link(int attribute, int? position, SceneRelationKind kind, int target, params int[] contexts) => D.Add(doc.Relations, new(
        attribute, position, kind,
        doc.Elements[target].State == SceneElementState.Stub ? SceneReferenceState.Stub : SceneReferenceState.Concrete, target, contexts));

    private void IdenticalElements()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        foreach (var identity in new[] { "id-1", "id-2" })
        {
            var element = Element("DmeThing", "same", identity);
            Text(Attr(element, "value", DmxValueType.String), "equal", null, context);
        }
    }

    private void RepeatedArrayValues()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        var source = Element("DmeList", "source");
        var target = Element("DmeThing", "target");
        var names = Attr(source, "names", DmxValueType.String, 4);
        Text(names, "x", 0, context);
        Text(names, "y", 1, context);
        Text(names, "x", 2, context);
        Text(names, "X", 3, context);
        var items = Attr(source, "items", DmxValueType.Element, 3);
        Link(items, 0, SceneRelationKind.Reference, target, context);
        Link(items, 1, SceneRelationKind.Reference, source, context);
        Link(items, 2, SceneRelationKind.Reference, target, context);
    }

    private void SharedMaterial()
    {
        var map = UnknownMap();
        var material = Element("DmeMaterial", "shared");
        var contexts = new List<int>();
        foreach (var label in new[] { "ModelA", "ModelB" })
        {
            var model = Element("DmeGameModel", label);
            var context = Context(SceneLane.OtherReachable, null, model, map);
            contexts.Add(context);
            Link(Attr(model, "materials", DmxValueType.Element, 1), 0, SceneRelationKind.MaterialOwnership, material, context);
        }

        Text(Attr(material, "mtlName", DmxValueType.String), "models/shared", null, [.. contexts]);
    }

    private void Cycles()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        int a = Element("DmeNode", "A"), b = Element("DmeNode", "B"), self = Element("DmeNode", "Self");
        Link(Attr(a, "next", DmxValueType.Element), null, SceneRelationKind.Reference, b, context);
        Link(Attr(b, "next", DmxValueType.Element), null, SceneRelationKind.Reference, a, context);
        Link(Attr(self, "next", DmxValueType.Element), null, SceneRelationKind.Reference, self, context);
    }

    private void TimelineAndBin()
    {
        var map = UnknownMap();
        int shot = Element("DmeFilmClip", "shot1"), bin = Element("DmeFilmClip", "binClip"), model = Element("DmeGameModel", "hero");
        Text(Attr(model, "modelName", DmxValueType.String), "models/hero.mdl", null,
            Context(SceneLane.ActiveTimelineShot, shot, null, map), Context(SceneLane.Bin, bin, null, map));
    }

    private void OwnersInDifferentShots()
    {
        var material = Element("DmeMaterial", "M");
        var contexts = new List<int>();
        foreach (var (owner, shotName, mapName) in new[] { ("ModelA", "Shot1", "maps/one.bsp"), ("ModelB", "Shot2", "maps/two.bsp") })
        {
            int model = Element("DmeGameModel", owner), shot = Element("DmeFilmClip", shotName);
            var declaration = Attr(shot, "mapname", DmxValueType.String);
            var map = D.Add(doc.Maps, new(shot, declaration, SceneMapBindingState.Explicit, declaration, null, SceneMapUnknownReason.None));
            var context = Context(SceneLane.ActiveTimelineShot, shot, model, map);
            contexts.Add(context);
            Text(declaration, mapName, null, context);
            Link(Attr(model, "materials", DmxValueType.Element, 1), 0, SceneRelationKind.MaterialOwnership, material, context);
        }

        Text(Attr(material, "mtlName", DmxValueType.String), "m", null, [.. contexts]);
    }

    private void SameNameDifferentOverrides()
    {
        var map = UnknownMap();
        foreach (var (owner, mask, tint) in new[] { ("ModelA", "masks/a", 0.25f), ("ModelB", "masks/b", 0.5f) })
        {
            int model = Element("DmeGameModel", owner), material = Element("DmeMaterial", $"{owner}-material");
            var context = Context(SceneLane.OtherReachable, null, model, map);
            Link(Attr(model, "materials", DmxValueType.Element, 1), 0, SceneRelationKind.MaterialOwnership, material, context);
            Text(Attr(material, "mtlName", DmxValueType.String), "models/same", null, context);
            Text(Attr(material, "$envmapmask", DmxValueType.String), mask, null, context);
            Text(Attr(material, "$envmaptint", DmxValueType.Vector3), D.CanonicalText(tint, 1f, -0.1f), null, context);
        }
    }

    private void Selectors()
    {
        var map = UnknownMap();
        int fixedModel = Element("DmeGameModel", "static"), driven = Element("DmeGameModel", "driven"), unclear = Element("DmeGameModel", "unclear");
        var fixedContext = Context(SceneLane.OtherReachable, null, fixedModel, map);
        var drivenContext = Context(SceneLane.OtherReachable, null, driven, map);
        var unclearContext = Context(SceneLane.OtherReachable, null, unclear, map);
        Number(Attr(fixedModel, "skin", DmxValueType.Int32), 2, null, fixedContext);
        Number(Attr(fixedModel, "body", DmxValueType.Int32), 5, null, fixedContext);
        var skin = Attr(driven, "skin", DmxValueType.Int32);
        Number(skin, 1, null, drivenContext);
        int channel = Element("DmeChannel", "skin_channel"), log = Element("DmeIntLog", "skin log");
        doc.Channels.Add(new(channel, SceneReferenceState.Concrete, driven, "skin", skin, null, SceneReferenceState.Concrete, log, [drivenContext]));
        var unknownSkin = Missing(unclear, "skin", SceneAttributeState.Indeterminate);
        var occurrence = D.Add(doc.Occurrences, new(unknownSkin, null, SceneValueState.Indeterminate, null, null, [unclearContext]));
        doc.Findings.Add(new(SceneFindingKind.Indeterminate, SceneFindingSubject.Occurrence, occurrence, null, [unclearContext]));
    }

    private void Presets()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        foreach (var kind in new[] { "empty", "nonempty", "absent", "damaged", "indeterminate" })
        {
            var group = Element("DmePresetGroupInfo", kind);
            Text(Attr(group, "filenameBase", DmxValueType.String), $"presets/{kind}", null, context);
            switch (kind)
            {
                case "empty":
                    Attr(group, "presetGroups", DmxValueType.Element, 0);
                    break;
                case "nonempty":
                    Link(Attr(group, "presetGroups", DmxValueType.Element, 1), 0, SceneRelationKind.Reference, Element("DmePresetGroup", "face"), context);
                    break;
                default:
                    Missing(group, "presetGroups", kind switch
                    {
                        "absent" => SceneAttributeState.Absent,
                        "damaged" => SceneAttributeState.Damaged,
                        _ => SceneAttributeState.Indeterminate
                    });
                    break;
            }
        }
    }

    private void StringLogs()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        int log = Element("DmeStringLog", "shared log"), layer = Element("DmeStringLogLayer", "layer0");
        Text(Attr(log, "defaultvalue", DmxValueType.String), "default/path", null, context);
        Link(Attr(log, "layers", DmxValueType.Element, 1), 0, SceneRelationKind.LogLayer, layer, context);
        var values = Attr(layer, "values", DmxValueType.String, 2);
        Text(values, "layer/one", 0, context);
        Text(values, "layer/two", 1, context);

        var model = Element("DmeGameModel", "target");
        var modelName = Attr(model, "modelName", DmxValueType.String);
        Text(modelName, "static/path", null, context);
        var parts = Attr(model, "parts", DmxValueType.String, 3);
        doc.Channels.Add(new(Element("DmeChannel", "c-model"), SceneReferenceState.Concrete, model, "modelName", modelName, null, SceneReferenceState.Concrete, log, [context]));
        doc.Channels.Add(new(Element("DmeChannel", "c-part"), SceneReferenceState.Concrete, model, "parts", parts, 2, SceneReferenceState.Concrete, log, [context]));
    }

    private void UnresolvedChannel()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        var log = Element("DmeStringLog", "log");
        var unresolved = D.Add(doc.Channels, new(Element("DmeChannel", "unresolved"), SceneReferenceState.Unresolved, null, "lost", null, null, SceneReferenceState.Concrete, log, [context]));
        var unsupported = D.Add(doc.Channels, new(Element("DmeChannel", "unsupported"), SceneReferenceState.Unsupported, null, null, null, null, SceneReferenceState.Null, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.Indeterminate, SceneFindingSubject.Channel, unresolved, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.Unsupported, SceneFindingSubject.Channel, unsupported, "channel target kind", [context]));
    }

    private void Maps()
    {
        var film = Element("DmeFilmClip", "film");
        var filmMap = Attr(film, "mapname", DmxValueType.String);
        var filmBinding = D.Add(doc.Maps, new(film, filmMap, SceneMapBindingState.Explicit, filmMap, null, SceneMapUnknownReason.None));
        var filmContext = Context(SceneLane.ActiveClipOutsideShot, film, null, filmBinding);
        Text(filmMap, "maps/film.bsp", null, filmContext);
        var order = Attr(film, "shots", DmxValueType.Element, 4);
        var position = 0;
        foreach (var kind in new[] { "explicit", "inherits", "ambiguous", "missing" })
        {
            var shot = Element("DmeFilmClip", kind);
            Link(order, position++, SceneRelationKind.Reference, shot, filmContext);
            var own = kind == "missing" ? Missing(shot, "mapname", SceneAttributeState.Absent) : Attr(shot, "mapname", DmxValueType.String);
            var binding = D.Add(doc.Maps, kind switch
            {
                "explicit" => new(shot, own, SceneMapBindingState.Explicit, own, null, SceneMapUnknownReason.None),
                "inherits" => new(shot, own, SceneMapBindingState.Inherited, filmMap, SyntheticMapRule, SceneMapUnknownReason.None),
                "ambiguous" => new(shot, own, SceneMapBindingState.Unknown, null, null, SceneMapUnknownReason.EmptyDeclaration),
                _ => new D.MapBinding(shot, own, SceneMapBindingState.Unknown, null, null, SceneMapUnknownReason.MissingDeclaration)
            });
            var context = Context(SceneLane.ActiveTimelineShot, shot, null, binding);
            if (kind == "missing")
            {
                doc.Findings.Add(new(SceneFindingKind.Indeterminate, SceneFindingSubject.MapBinding, binding, null, [context]));
            }
            else
            {
                Text(own, kind == "explicit" ? "maps/shot.bsp" : string.Empty, null, context);
            }
        }
    }

    private void ReferenceStates()
    {
        var context = Context(SceneLane.OtherReachable, null, null, UnknownMap());
        var source = Element("DmeHolder", "holder");
        var stub = Stub("stub-guid");
        doc.Relations.Add(new(Attr(source, "nothing", DmxValueType.Element), null, SceneRelationKind.Reference, SceneReferenceState.Null, null, [context]));
        Link(Attr(source, "external", DmxValueType.Element), null, SceneRelationKind.Reference, stub, context);
        var unknown = Link(Attr(source, "mystery", DmxValueType.Element), null, SceneRelationKind.Unknown, source, context);
        var unresolved = D.Add(doc.Relations, new(Attr(source, "lost", DmxValueType.Element), null, SceneRelationKind.Reference, SceneReferenceState.Unresolved, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.Stub, SceneFindingSubject.Element, stub, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.Indeterminate, SceneFindingSubject.Relation, unknown, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.Indeterminate, SceneFindingSubject.Relation, unresolved, null, [context]));
    }

    private void Findings()
    {
        var map = UnknownMap();
        var shot = Element("DmeFilmClip", "shot");
        var context = Context(SceneLane.ActiveTimelineShot, shot, null, map);
        var element = Element("DmeMystery", "mystery");
        var unclassified = Text(Attr(element, "somePath", DmxValueType.String), "maybe/a/file.vtf", null, context);
        var blob = Attr(element, "blob", DmxValueType.Binary);
        doc.Occurrences.Add(new(blob, null, SceneValueState.NotCarried, null, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.UnclassifiedString, SceneFindingSubject.Occurrence, unclassified, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.UnqualifiedBinary, SceneFindingSubject.Attribute, blob, null, [context]));
        doc.Findings.Add(new(SceneFindingKind.Unsupported, SceneFindingSubject.Element, element, "loader DmeMystery", [context]));
        for (var i = 0; i < 40; i++)
        {
            doc.Diagnostics.Add(new string((char)('a' + i % 26), 4096)); // 160 KiB, past the 64 KiB retention
        }
    }

    /// <summary>60 nodes, each linked to every node (cycles included), all in the same 40 contexts.</summary>
    private void DenseGraph()
    {
        const int nodes = 60;
        var map = UnknownMap();
        var elements = Enumerable.Range(0, nodes).Select(i => Element("DmeNode", $"n{i}")).ToArray();
        int[] contexts = [.. elements.Take(40).Select(owner => Context(SceneLane.OtherReachable, null, owner, map))];
        foreach (var element in elements)
        {
            var links = Attr(element, "links", DmxValueType.Element, nodes);
            for (var i = 0; i < nodes; i++)
            {
                Link(links, i, SceneRelationKind.Reference, elements[i], contexts);
            }
        }
    }
}
