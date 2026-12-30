using SfmPackageBuilder.SceneWorker.Protocol;

namespace SfmPackageBuilder.SceneWorker.Decoding;

/// <summary>
/// Stage 1 has no DMX decoder (Freeze Errata C13). This fails every analysis. It only confirms that the pinned
/// parser assembly is deployed with the worker; it never gives the parser any document.
/// </summary>
internal sealed class UnavailableSessionDecoder : ISessionDecoder
{
    public ResultDocument Decode(byte[] document, Action<byte> reportPhase)
    {
        var parser = typeof(Datamodel.Datamodel).Assembly.GetName();
        throw new NotSupportedException($"Session decoding is not implemented. Parser present: {parser.Name} {parser.Version}.");
    }
}
