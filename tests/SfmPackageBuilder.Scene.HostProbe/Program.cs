using System.Reflection;
using System.Runtime.Versioning;
using SfmPackageBuilder.Scene.Domain;
using SfmPackageBuilder.Scene.Hosting;
using SfmPackageBuilder.Scene.Protocol;

[assembly: SupportedOSPlatform("windows")]

// Arguments: worker path, session path. Prints the worker's process id, the outcome, then the isolation facts.
// Or: "measure", fixture worker path, session path, warm-up session path. Prints one memory measurement.
if (args is ["measure", var fixture, var measured, var warmUp])
{
    return await MemoryMeasurement.RunAsync(fixture, measured, warmUp);
}

var hooks = new SceneAnalysisTestHooks
{
    Launching = (step, worker) =>
    {
        if (step == LaunchStep.Resumed)
        {
            Console.WriteLine($"PID {worker.ProcessId}");
        }
    }
};
using var host = new SceneAnalysisHost(args[0], WorkerExpectation.Bundled, new SceneAnalysisLimits(), hooks);
var outcome = await host.AnalyzeAsync(new SceneAnalysisRequest(new ScenePackageRecipe(Guid.NewGuid(), args[1])));
Console.WriteLine($"OUTCOME {outcome.Class} {outcome.Code}");
Console.WriteLine($"DIAGNOSTICS {outcome.WorkerDiagnostics.ReplaceLineEndings(" ")}");
foreach (var name in new[] { "Datamodel.NET", "KeyValues2", "ElementFactoryGenerator" })
{
    try
    {
        Assembly.Load(name);
        Console.WriteLine($"LOADED {name}");
    }
    catch (FileNotFoundException)
    {
        Console.WriteLine($"UNAVAILABLE {name}");
    }
}

Console.WriteLine($"ASSEMBLIES {string.Join(',', AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetName().Name))}");
return 0;
