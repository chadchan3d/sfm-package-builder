using System.Runtime.InteropServices;
using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("windows")]

namespace SfmPackageBuilder.SceneWorker;

/// <summary>
/// Ends the process with a protocol status. The path is resolved at startup and allocates nothing, so it still
/// works when memory has run out (E6 §7.6 step 4).
/// </summary>
internal static unsafe partial class WorkerExit
{
    private const uint FailCriticalErrors = 0x1, NoGpFaultErrorBox = 0x2, NoOpenFileErrorBox = 0x8000;
    private static delegate* unmanaged<nint, uint, int> terminate;

    /// <summary>Suppresses every Windows error dialog and prepares <see cref="Now"/>.</summary>
    public static void Prepare()
    {
        SetErrorMode(FailCriticalErrors | NoGpFaultErrorBox | NoOpenFileErrorBox);
        terminate = (delegate* unmanaged<nint, uint, int>)NativeLibrary.GetExport(NativeLibrary.Load("kernel32"), "TerminateProcess");
    }

    public static void Now(int status) => terminate(-1, unchecked((uint)status));

    [LibraryImport("kernel32")]
    private static partial uint SetErrorMode(uint mode);
}
