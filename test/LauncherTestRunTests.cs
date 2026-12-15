using System.Diagnostics;
using CmlLibCoreSample;

namespace CmlLib.Core.Test;

public class LauncherTestRunTests
{
    [Fact]
    public async Task TimeoutDrainsBothStreamsBeforeTheNextRun()
    {
        Assert.SkipUnless(File.Exists("/bin/sh"), "Requires a POSIX shell.");
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            // The child inherits both pipes and writes after the shell is killed.
            await Run("first", "(sleep 2; echo late-out; echo late-err >&2) & wait", 1);
            await Run("second", "echo next-out; echo next-err >&2", 10);

            var first = File.ReadAllLines(Path.Combine(directory.FullName, "first.log"));
            var second = File.ReadAllLines(Path.Combine(directory.FullName, "second.crash.log"));
            Assert.Contains("late-out", first);
            Assert.Contains("late-err", first);
            Assert.StartsWith("!!! Success:", first[^1]);
            Assert.Contains("next-out", second);
            Assert.Contains("next-err", second);
            Assert.DoesNotContain("late-out", second);
            Assert.DoesNotContain("late-err", second);
        }
        finally
        {
            directory.Delete(true);
        }

        async Task Run(string version, string script, int aliveTimeSec)
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo("/bin/sh")
            {
                ArgumentList = { "-c", script }
            };
            await LauncherTestRun.RunAsync(
                process, "test", version, DateTime.Now, aliveTimeSec,
                Path.Combine(directory.FullName, version + ".log"));
        }
    }
}
