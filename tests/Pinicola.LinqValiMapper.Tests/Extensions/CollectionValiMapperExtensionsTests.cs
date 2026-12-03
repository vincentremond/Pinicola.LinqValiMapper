using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class CollectionValiMapperExtensionsTests
{
    public class BatchDto
    {
        public List<string?> Labels { get; set; } = null!;
        public List<EntryDto> Entries { get; set; } = null!;
    }

    public class EntryDto
    {
        public string Key { get; set; } = null!;
    }

    public record Entry(string Key);

    [Test]
    public async Task ParameterlessValiMapEach_RejectsNullItemsWithIndexedPaths()
    {
        // Arrange
        var validDto = new BatchDto { Labels = ["A", "B"] };
        var invalidDto = new BatchDto { Labels = ["A", null, "C"] };

        // Act
        var validResult = await validDto.Labels.NotEmpty().ValiMapEach();
        var invalidResult = await invalidDto.Labels.ValiMapEach();

        // Assert
        validResult.Should().BeValid().Which.Should().Equal("A", "B");
        invalidResult.Should().HaveErrorFor("Labels[1]", "Value cannot be null.");
    }

    [Test]
    public async Task MinCountMaxCountCountAndHasCount_ValidateCollectionBounds()
    {
        // Arrange
        var validDto = new BatchDto
        {
            Labels = ["a", "b"],
            Entries = [new EntryDto { Key = "K1" }],
        };

        var invalidDto = new BatchDto
        {
            Labels = ["only-one"],
            Entries =
            [
                new EntryDto { Key = "K1" },
                new EntryDto { Key = "K2" },
                new EntryDto { Key = "K3" },
            ],
        };

        // Act
        var validResult = await (
            from labels in validDto.Labels.MinCount(2).MaxCount(5).ValiMapEach(l => l.NotEmpty())
            from entries in validDto.Entries.HasCount(1, 2).ValiMapEach(e => from k in e.Key.NotEmpty() select new Entry(k)).Count(1)
            select (labels, entries)
        );

        var invalidResult = await (
            from labels in invalidDto.Labels.MinCount(2)
            from entries in invalidDto.Entries.MaxCount(2)
            select (labels, entries)
        );

        // Assert
        validResult.Should().BeValid(out _);
        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Labels", "Collection must contain at least 2 items."),
            new ValidationError("Entries", "Collection must contain at most 2 items.")
        );
    }

    [Test]
    public async Task UniqueAndUniqueBy_ReportIndexedDuplicatePaths()
    {
        // Arrange
        var dto = new BatchDto
        {
            Labels = ["alpha", "beta", "ALPHA"],
            Entries =
            [
                new EntryDto { Key = "K-1" },
                new EntryDto { Key = "K-2" },
                new EntryDto { Key = "K-1" },
            ],
        };

        // Act
        var actual = await (
            from labels in dto.Labels.ValiMapEach(l => l.NotEmpty()).Unique(StringComparer.OrdinalIgnoreCase)
            from entries in dto.Entries.ValiMapEach(e => from k in e.Key.NotEmpty() select new Entry(k)).UniqueBy(x => x.Key)
            select (labels, entries)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Labels[2]", "Duplicate value 'ALPHA'."),
            new ValidationError("Entries[2].Key", "Duplicate key 'K-1'.")
        );
    }
}
