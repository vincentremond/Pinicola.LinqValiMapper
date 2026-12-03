using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using AwesomeAssertions;
using Pinicola.LinqValiMapper.AspNetCore;
using Pinicola.LinqValiMapper.DependencyInjection;

namespace Pinicola.LinqValiMapper.Samples.Api.Tests;

[TestFixture]
public class SampleExtensionCoverageTests
{
    [Test]
    public void SamplesApi_UsesEveryDistinctExtensionMethodAcrossCoreAndAspNetCoreAndDi()
    {
        // Arrange
        var coreExtensions = GetPublicExtensionMethodNames(typeof(IValiMapper<,>).Assembly);
        var aspNetCoreExtensions = GetPublicExtensionMethodNames(typeof(ValiMapperHttpResultsExtensions).Assembly);
        var sampleCalledMembers = GetReferencedMemberNames(typeof(Program).Assembly.Location);

        // Act
        var missingCore = coreExtensions.Except(sampleCalledMembers, StringComparer.Ordinal).OrderBy(x => x).ToArray();
        var missingAspNetCore = aspNetCoreExtensions.Except(sampleCalledMembers, StringComparer.Ordinal).OrderBy(x => x).ToArray();

        // Assert
        missingCore.Should().BeEmpty("Samples.Api should showcase every distinct core validation/mapping extension");
        missingAspNetCore.Should().BeEmpty("Samples.Api should showcase every distinct AspNetCore validation extension");
        sampleCalledMembers.Should().Contain(nameof(ValiMapperServiceCollectionExtensions.AddValiMappersFromAssemblyContaining));
    }

    private static HashSet<string> GetPublicExtensionMethodNames(Assembly assembly) =>
        assembly
            .GetExportedTypes()
            .Where(static t => t.IsAbstract && t.IsSealed && t.Name.EndsWith("Extensions", StringComparison.Ordinal))
            .SelectMany(static t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(static m => !m.IsSpecialName)
            .Select(static m => m.Name)
            .ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> GetReferencedMemberNames(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var peReader = new PEReader(stream);
        var metadataReader = peReader.GetMetadataReader();

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var handle in metadataReader.MemberReferences)
        {
            var memberRef = metadataReader.GetMemberReference(handle);
            names.Add(metadataReader.GetString(memberRef.Name));
        }

        return names;
    }
}
