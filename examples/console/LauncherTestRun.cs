using System.Diagnostics;
using CmlLib.Core.ProcessBuilder;

namespace CmlLibCoreSample;

internal static class LauncherTestRun
{
    public static async Task RunAsync(
        Process process,
        string id, string version,
        DateTime started, int aliveTimeSec,
        string outputPath)
    {
        var tempPath = Path.GetTempFileName();
        bool crashed;
        using (var output = TextWriter.Synchronized(new StreamWriter(tempPath)))
        {
            output.WriteLine($"!!! Test: {id}/{version}, {started}");
            Console.WriteLine(process.StartInfo.FileName);
            Console.WriteLine(process.StartInfo.Arguments);
            output.WriteLine(process.StartInfo.FileName);
            output.WriteLine(process.StartInfo.Arguments);

            Console.WriteLine($"Launch: {version}");
            var wrapper = new ProcessWrapper(process);
            wrapper.OutputReceived += (sender, msg) =>
            {
                Console.WriteLine(msg);
                output.WriteLine(msg);
            };
            wrapper.StartWithEvents();
            var exit = wrapper.WaitForExitTaskAsync();
            await Task.WhenAny(exit, Task.Delay(aliveTimeSec * 1000));

            crashed = process.HasExited;
            if (!crashed)
                process.Kill();

            // WaitForExit also drains both redirected streams after a kill.
            await exit;
            if (crashed)
            {
                Console.WriteLine($"Crashed: {version}");
            }
            else
            {
                output.WriteLine($"!!! Success: has been alive for {aliveTimeSec}, kill it");
                Console.WriteLine($"Success: {version}, has been alive for {aliveTimeSec} seconds");
            }
        }

        if (crashed)
            File.Move(tempPath, Path.ChangeExtension(outputPath, ".crash.log"), true);
        else
            File.Move(tempPath, outputPath);
    }
}
