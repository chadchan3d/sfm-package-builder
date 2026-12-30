using SfmPackageBuilder.Scene.Protocol;
using SfmPackageBuilder.SceneWorker.Decoding;
using SfmPackageBuilder.SceneWorker.Protocol;

namespace SfmPackageBuilder.SceneWorker;

/// <summary>Reads the input, runs one decoder, writes one result and maps failures to protocol statuses.</summary>
internal static class WorkerShell
{
    public static int Run(string[] arguments, Stream input, Func<WorkerInput, Stream, int> body)
    {
        WorkerExit.Prepare();
        try
        {
            if (arguments is not [WorkerProtocol.CommandToken])
            {
                return WorkerProtocol.ExitWorkerFailure;
            }

            // Only protocol frames may reach stdout, whatever a library prints.
            var output = Console.OpenStandardOutput();
            Console.SetOut(Console.Error);
            return body(WorkerInput.Read(input), output);
        }
        catch (Exception exception) when (IsMemoryExhaustion(exception))
        {
            WorkerExit.Now(WorkerProtocol.ExitMemoryExhausted);
            return WorkerProtocol.ExitMemoryExhausted;
        }
        catch (WorkerInputException exception)
        {
            Console.Error.WriteLine($"input: {exception.Message}");
            return WorkerProtocol.ExitInputFailure;
        }
        catch (DamagedSessionException exception)
        {
            Console.Error.WriteLine($"damaged: {exception.Message}");
            return WorkerProtocol.ExitDamagedDocument;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return WorkerProtocol.ExitWorkerFailure;
        }
    }

    public static int Analyze(WorkerInput input, Stream output, ISessionDecoder decoder, string workerBuild, string ruleset)
    {
        WorkerOutput.WritePhase(output, WorkerProtocol.PhaseInputReceived);
        var document = decoder.Decode(input.Document, phase => WorkerOutput.WritePhase(output, phase));
        using var result = new MemoryStream();
        ResultSerializer.Write(result, document, workerBuild, ruleset, input.Document.Length, input.Sha256);
        WorkerOutput.WriteResult(output, result.GetBuffer().AsSpan(0, (int)result.Length), document.Occurrences.Count);
        return WorkerProtocol.ExitSuccess;
    }

    /// <summary>Allocation-free, so it is safe as an exception filter. Libraries may wrap the original exception.</summary>
    private static bool IsMemoryExhaustion(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is OutOfMemoryException)
            {
                return true;
            }
        }

        return false;
    }
}
