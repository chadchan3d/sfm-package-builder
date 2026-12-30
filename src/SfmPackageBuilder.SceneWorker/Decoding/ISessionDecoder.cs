using SfmPackageBuilder.SceneWorker.Protocol;

namespace SfmPackageBuilder.SceneWorker.Decoding;

/// <summary>Failure of DMX loading, forced attribute access, a damaged name or a missing root (E6 §7.6 step 3).</summary>
internal sealed class DamagedSessionException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The one place parser code may be used. Implementations return protocol facts, never parser types.
/// </summary>
internal interface ISessionDecoder
{
    ResultDocument Decode(byte[] document, Action<byte> reportPhase);
}
