namespace SfmPackageBuilder.Scene.Protocol;

/// <summary>
/// Version 1 constants shared by the host and the worker. This file is compiled into both sides, so
/// neither has to reference the other. See docs/scene-package/STAGE1_WORKER_PROTOCOL_V1.md.
/// </summary>
internal static class WorkerProtocol
{
    public const ushort Version = 1;
    public const int SchemaVersion = 1;
    public const string CommandToken = "--spb-protocol=1";
    public const string WorkerFileName = "SfmPackageBuilder.SceneWorker.exe";

    /// <summary>Identity of the bundled worker. Stage 1 ships no decoder, and the names say so.</summary>
    public const string WorkerBuild = "SfmPackageBuilder.SceneWorker/1.0.4+stage1-scaffold";
    public const string Ruleset = "none/stage1-scaffold";

    public const long MaximumInputBytes = 268_435_456;
    public const long MaximumOutputBytes = 268_435_456;

    public const int InputHeaderLength = 16;
    public const int HashLength = 32;
    public const int FrameHeaderLength = 5;
    public const int EndPayloadLength = HashLength + sizeof(ulong);

    public const byte PhaseFrame = 0x01;
    public const byte ResultFrame = 0x02;
    public const byte EndFrame = 0x03;

    public const byte PhaseInputReceived = 1;
    public const byte PhaseDecoded = 2;
    public const byte PhaseTraversed = 3;

    public const int ExitSuccess = 0;
    public const int ExitMemoryExhausted = 0x5350_4201;
    public const int ExitDamagedDocument = 0x5350_4202;
    public const int ExitInputFailure = 0x5350_4203;

    /// <summary>Not a reserved status: the host treats it like any other unsuccessful exit.</summary>
    public const int ExitWorkerFailure = 0x5350_4210;

    /// <summary>Status the host gives a worker it terminates.</summary>
    public const int HostTerminationStatus = 0x5350_4281;

    public static ReadOnlySpan<byte> Magic => "SPBI"u8;

    /// <summary>The only accepted session header (binary 5, sfm_session 20).</summary>
    public static ReadOnlySpan<byte> SessionHeader => "<!-- dmx encoding binary 5 format sfm_session 20 -->\n"u8;
}
