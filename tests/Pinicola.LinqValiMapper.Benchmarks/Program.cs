using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Pinicola.LinqValiMapper.Benchmarks;

var isShortRun = args.Contains("--short", StringComparer.OrdinalIgnoreCase);
var filteredArgs = args.Where(a => !string.Equals(a, "--short", StringComparison.OrdinalIgnoreCase)).ToArray();

var baseJob = isShortRun ? Job.ShortRun : Job.Default;

var config = DefaultConfig.Instance
    .WithOptions(ConfigOptions.DisableParallelBuild)
    .AddDiagnoser(MemoryDiagnoser.Default)
    .AddJob(baseJob
        .WithId("CompilerAsync")
        .WithArguments([new MsBuildArgument("/p:UseRuntimeAsync=false")])
        .AsBaseline())
    .AddJob(baseJob
        .WithId("RuntimeAsync")
        .WithArguments([new MsBuildArgument("/p:UseRuntimeAsync=true")]));

BenchmarkRunner.Run<ValiMapperBenchmarks>(config, filteredArgs);
