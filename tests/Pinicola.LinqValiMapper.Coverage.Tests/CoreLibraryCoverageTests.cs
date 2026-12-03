using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using AwesomeAssertions;

namespace Pinicola.LinqValiMapper.Coverage.Tests;

[TestFixture]
public class CoreLibraryCoverageTests
{
    private const double MinimumLineRate = 0.95;

    [Test]
    public async Task PinicolaLinqValiMapper_CoveredByUnitTests_MeetsMinimumLineCoverageThreshold()
    {
        // Arrange
        var repoRoot = FindRepositoryRoot();
        var unitTestProject = Path.Combine(
            repoRoot,
            "tests",
            "Pinicola.LinqValiMapper.Tests",
            "Pinicola.LinqValiMapper.Tests.csproj"
        );
        var resultsDirectory = Path.Combine(
            Path.GetTempPath(),
            "Pinicola.LinqValiMapper.Coverage",
            Guid.NewGuid().ToString("N")
        );

        try
        {
            // Act
            var (exitCode, output) = await RunDotnetTestWithCoverageAsync(unitTestProject, resultsDirectory);
            exitCode.Should().Be(0, $"dotnet test should succeed, output:{Environment.NewLine}{output}");

            var coberturaFile = Directory
                .EnumerateFiles(resultsDirectory, "coverage.cobertura.xml", SearchOption.AllDirectories)
                .SingleOrDefault();

            coberturaFile.Should().NotBeNull($"coverage.cobertura.xml should be generated under '{resultsDirectory}'");

            var document = XDocument.Load(coberturaFile!);
            var corePackage = document
                .Descendants("package")
                .SingleOrDefault(p => string.Equals(p.Attribute("name")?.Value, "Pinicola.LinqValiMapper", StringComparison.Ordinal));

            corePackage.Should().NotBeNull("Cobertura report should contain package 'Pinicola.LinqValiMapper'");

            var lineRate = double.Parse(
                corePackage!.Attribute("line-rate")!.Value,
                CultureInfo.InvariantCulture
            );
            var branchRate = double.Parse(
                corePackage.Attribute("branch-rate")!.Value,
                CultureInfo.InvariantCulture
            );

            await TestContext.Out.WriteLineAsync(
                $"Pinicola.LinqValiMapper coverage by Pinicola.LinqValiMapper.Tests: line-rate={lineRate:P2}, branch-rate={branchRate:P2}"
            );

            var uncoveredSummary = BuildUncoveredSummary(corePackage, lineRate);

            // Assert
            lineRate.Should().BeGreaterThanOrEqualTo(MinimumLineRate, uncoveredSummary);
        }
        finally
        {
            if (Directory.Exists(resultsDirectory))
            {
                Directory.Delete(resultsDirectory, recursive: true);
            }
        }
    }

    private static async Task<(int ExitCode, string Output)> RunDotnetTestWithCoverageAsync(
        string projectPath,
        string resultsDirectory
    )
    {
#if DEBUG
        const string configuration = "Debug";
#else
        const string configuration = "Release";
#endif

        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add("test");
        startInfo.ArgumentList.Add(projectPath);
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add(configuration);
        startInfo.ArgumentList.Add("--no-build");
        startInfo.ArgumentList.Add("--collect:XPlat Code Coverage");
        startInfo.ArgumentList.Add("--results-directory");
        startInfo.ArgumentList.Add(resultsDirectory);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start 'dotnet test' process.");

        var stdOutTask = process.StandardOutput.ReadToEndAsync();
        var stdErrTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        var stdOut = await stdOutTask;
        var stdErr = await stdErrTask;
        return (process.ExitCode, $"{stdOut}{Environment.NewLine}{stdErr}");
    }

    private static string BuildUncoveredSummary(XElement corePackage, double lineRate)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"actual line coverage is {lineRate:P2} (required >= {MinimumLineRate:P0}). Uncovered lines by file:");

        var uncoveredByFile = corePackage
            .Descendants("class")
            .SelectMany(c =>
            {
                var file = c.Attribute("filename")?.Value ?? c.Attribute("name")?.Value ?? "<unknown>";
                return c.Descendants("line")
                    .Select(l => (
                        File: file,
                        Line: int.Parse(l.Attribute("number")!.Value, CultureInfo.InvariantCulture),
                        Hits: int.Parse(l.Attribute("hits")!.Value, CultureInfo.InvariantCulture)
                    ));
            })
            .GroupBy(x => (x.File, x.Line))
            .Where(g => g.Max(x => x.Hits) == 0)
            .GroupBy(g => g.Key.File, g => g.Key.Line)
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        foreach (var fileGroup in uncoveredByFile)
        {
            var lines = string.Join(", ", fileGroup.OrderBy(n => n));
            sb.AppendLine(CultureInfo.InvariantCulture, $"  - {fileGroup.Key}: lines [{lines}]");
        }

        return sb.ToString();
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Pinicola.LinqValiMapper.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root containing 'Pinicola.LinqValiMapper.slnx'.");
    }
}
