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

    public sealed class EntryValiMapper : IValiMapper<EntryDto, Entry>
    {
        public ValueTask<ValiMapResult<Entry>> ValiMap(EntryDto source, CancellationToken cancellationToken) =>
            from key in source.Key.NotEmpty()
            select new Entry(key);
    }

    [Test]
    public async Task ParameterlessValiMapEach_RejectsNullCollectionsAndNullItemsWithIndexedPaths()
    {
        // Arrange
        var validDto = new BatchDto { Labels = ["A", "B"] };
        var invalidDto = new BatchDto { Labels = ["A", null, "C"] };
        var nullCollectionDto = new BatchDto { Labels = null! };

        // Act
        var validResult = await validDto.Labels.NotEmpty().ValiMapEach();
        var invalidResult = await invalidDto.Labels.ValiMapEach();
        var nullNotEmptyChained = await nullCollectionDto.Labels.NotEmpty().ValiMapEach();
        var nullDirect = await nullCollectionDto.Labels.ValiMapEach();

        // Assert
        validResult.Should().BeValid().Which.Should().Equal("A", "B");
        invalidResult.Should().HaveErrorFor("Labels[1]", "Value cannot be null.");
        nullNotEmptyChained.Should().HaveErrorFor("Labels", "Value cannot be null.");
        nullDirect.Should().HaveErrorFor("Labels", "Value cannot be null.");
    }

    [Test]
    public async Task MinCountMaxCountCountAndHasCount_ValidateCollectionBoundsAndNulls()
    {
        // Arrange
        var entryMapper = new EntryValiMapper();
        var ct = CancellationToken.None;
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

        var nullDto = new BatchDto { Labels = null!, Entries = null! };

        // Act
        var validResult = await (
            from labels in validDto.Labels.HasCount(2).MinCount(2).MaxCount(5).HasCount(1, 5).ValiMapEach((l, _) => l.NotEmpty(), ct)
            from entries in validDto.Entries.HasCount(1, 2).ValiMapEach(entryMapper, ct).HasCount(1)
            select (labels, entries)
        );

        var directOverloadsValid = await (
            from labels in validDto.Labels.ValiMapEach((l, _) => l.NotEmpty(), ct)
            from entries in validDto.Entries.ValiMapEach(entryMapper, ct)
            select (labels, entries)
        );

        var invalidResult = await (
            from labels in invalidDto.Labels.MinCount(2)
            from entries in invalidDto.Entries.MaxCount(2)
            select (labels, entries)
        );

        var nullShortCircuited = await (
            from labels in nullDto.Labels.MinCount(1).ValiMapEach(l => l.NotEmpty()).Unique()
            from entries in nullDto.Entries.NotEmpty().ValiMapEach(entryMapper, ct).UniqueBy(e => e.Key)
            from entriesCt in nullDto.Entries.NotEmpty().ValiMapEach((e, _) => entryMapper.ValiMap(e, ct), ct)
            select (labels, entries, entriesCt)
        );

        // Assert
        validResult.Should().BeValid(out _);
        directOverloadsValid.Should().BeValid(out _);
        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Labels", "Collection must contain at least 2 items."),
            new ValidationError("Entries", "Collection must contain at most 2 items.")
        );
        nullShortCircuited.Should().HaveErrorFor("Labels", "Value cannot be null.");
    }

    [Test]
    public async Task UniqueAndUniqueBy_ReportIndexedDuplicateAndNullItemPaths()
    {
        // Arrange
        var dto = new BatchDto
        {
            Labels = ["alpha", "beta", "ALPHA"],
            Entries =
            [
                new EntryDto { Key = "K-1" },
                null!,
                new EntryDto { Key = "K-1" },
            ],
        };

        // Act
        var chainedActual = await (
            from labels in dto.Labels.ValiMapEach(l => l.NotEmpty()).Unique(StringComparer.OrdinalIgnoreCase)
            from entries in dto.Entries.UniqueBy(x => x.Key)
            select (labels, entries)
        );

        var directUnique = await dto.Labels.Unique(StringComparer.OrdinalIgnoreCase);

        // Assert
        chainedActual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Labels[2]", "Duplicate value 'ALPHA'."),
            new ValidationError("Entries[1]", "Value cannot be null."),
            new ValidationError("Entries[2].Key", "Duplicate key 'K-1'.")
        );
        directUnique.Should().HaveErrorFor("Labels[2]", "Duplicate value 'ALPHA'.");
    }
}
