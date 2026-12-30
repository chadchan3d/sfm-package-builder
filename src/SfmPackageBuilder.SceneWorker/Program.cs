using SfmPackageBuilder.Scene.Protocol;
using SfmPackageBuilder.SceneWorker.Decoding;

namespace SfmPackageBuilder.SceneWorker;

internal static class Program
{
    private static int Main(string[] arguments) => WorkerShell.Run(
        arguments,
        Console.OpenStandardInput(),
        (input, output) => WorkerShell.Analyze(input, output, new UnavailableSessionDecoder(), WorkerProtocol.WorkerBuild, WorkerProtocol.Ruleset));
}
