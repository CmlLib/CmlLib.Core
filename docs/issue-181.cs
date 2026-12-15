#:project ../benchmark/CmlLib.Core.Benchmarks.csproj

using CmlLib.Core.Benchmarks;

var benchmark = new ThreadLocalBenchmark();
Check(benchmark.OneThreadLocal);
Check(benchmark.TwoThreadLocal);

void Check(Func<long> run)
{
    benchmark.ThreadCount = 2;
    run();

    benchmark.ThreadCount = 0;
    var result = run();
    if (result != 0)
    {
        Console.Error.WriteLine($"{run.Method.Name} retained a sum of {result}.");
        Environment.ExitCode = 1;
    }
}
