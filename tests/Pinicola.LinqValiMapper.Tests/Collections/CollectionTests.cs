using System.Collections.Immutable;
using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Collections;

[TestFixture]
public class CollectionTests
{
    public class CreateOrderDto
    {
        public List<string> Tags { get; set; } = null!;
        public List<OrderLineDto> Lines { get; set; } = null!;
    }

    public class OrderLineDto
    {
        public string Sku { get; set; } = null!;
        public int Quantity { get; set; }
    }

    public record CreateOrder
    {
        public required ImmutableList<string> Tags { get; init; }
        public required ImmutableList<OrderLine> Lines { get; init; }
    }

    public record OrderLine
    {
        public required string Sku { get; init; }
        public required int Quantity { get; init; }
    }

    public class OrderLineValiMapper : IValiMapper<OrderLineDto, OrderLine>
    {
        public ValueTask<ValiMapResult<OrderLine>> ValiMap(OrderLineDto dto, CancellationToken cancellationToken) =>
            from sku in dto.Sku.NotEmpty()
            from quantity in dto.Quantity.Positive()
            select new OrderLine
            {
                Sku = sku,
                Quantity = quantity,
            };
    }

    public class CreateOrderValiMapper(IValiMapper<OrderLineDto, OrderLine> lineMapper)
        : IValiMapper<CreateOrderDto, CreateOrder>
    {
        public ValueTask<ValiMapResult<CreateOrder>> ValiMap(CreateOrderDto dto, CancellationToken cancellationToken) =>
            from tags in dto.Tags.ValiMapEach(tag => tag.NotEmpty())
            from lines in dto.Lines.NotEmpty().ValiMapEach(lineMapper, cancellationToken)
            select new CreateOrder
            {
                Tags = tags,
                Lines = lines,
            };
    }

    private CreateOrderValiMapper _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new CreateOrderValiMapper(new OrderLineValiMapper());
    }

    [Test]
    public async Task ValidOrder_ReturnsMappedOrder()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["priority", "fragile"],
            Lines =
            [
                new OrderLineDto { Sku = "SKU-1", Quantity = 2 },
                new OrderLineDto { Sku = "SKU-2", Quantity = 5 },
            ],
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.Tags.Should().Equal("priority", "fragile");
        result.Lines.Should().Equal(
            new OrderLine { Sku = "SKU-1", Quantity = 2 },
            new OrderLine { Sku = "SKU-2", Quantity = 5 }
        );
    }

    [Test]
    public async Task EmptyTagsAllowed_WhenNotUsingNotEmpty()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = [],
            Lines = [new OrderLineDto { Sku = "SKU-1", Quantity = 1 }],
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.Tags.Should().BeEmpty();
    }

    [Test]
    public async Task NullCollections_ReturnsFailedWithCollectionPaths()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = null!,
            Lines = null!,
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Tags", "Value cannot be null."),
            new ValidationError("Lines", "Value cannot be null.")
        );
    }

    [Test]
    public async Task EmptyLines_ReturnsFailedBecauseOfNotEmpty()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["ok"],
            Lines = [],
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Lines", "Value cannot be empty.")
        );
    }

    [Test]
    public async Task InvalidElementsAcrossCollections_AccumulatesIndexedPaths()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["valid", "", null!],
            Lines =
            [
                new OrderLineDto { Sku = "SKU-1", Quantity = 2 },
                new OrderLineDto { Sku = "", Quantity = 0 },
                null!,
            ],
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Tags[1]", "Value cannot be empty."),
            new ValidationError("Tags[2]", "Value cannot be null."),
            new ValidationError("Lines[1].Sku", "Value cannot be empty."),
            new ValidationError("Lines[1].Quantity", "Value must be positive."),
            new ValidationError("Lines[2]", "Value cannot be null.")
        );
    }

    [Test]
    public async Task MinCountMaxCountAndCount_ValidateCollectionSizes()
    {
        // Arrange
        var validDto = new CreateOrderDto
        {
            Tags = ["a", "b"],
            Lines = [new OrderLineDto { Sku = "SKU-1", Quantity = 1 }],
        };

        var invalidDto = new CreateOrderDto
        {
            Tags = ["only-one"],
            Lines =
            [
                new OrderLineDto { Sku = "SKU-1", Quantity = 1 },
                new OrderLineDto { Sku = "SKU-2", Quantity = 1 },
                new OrderLineDto { Sku = "SKU-3", Quantity = 1 },
            ],
        };

        // Act
        var validResult = await (
            from tags in validDto.Tags.MinCount(2).MaxCount(5).ValiMapEach(t => t.NotEmpty())
            from lines in validDto.Lines.HasCount(1, 2).ValiMapEach(new OrderLineValiMapper(), CancellationToken.None).Count(1)
            select new CreateOrder { Tags = tags, Lines = lines }
        );

        var invalidResult = await (
            from tags in invalidDto.Tags.MinCount(2)
            from lines in invalidDto.Lines.MaxCount(2)
            select (tags, lines)
        );

        // Assert
        validResult.Should().BeValid(out _);

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Tags", "Collection must contain at least 2 items."),
            new ValidationError("Lines", "Collection must contain at most 2 items.")
        );
    }

    [Test]
    public async Task UniqueAndUniqueBy_ReportIndexedDuplicatePaths()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["alpha", "beta", "ALPHA"],
            Lines =
            [
                new OrderLineDto { Sku = "SKU-1", Quantity = 1 },
                new OrderLineDto { Sku = "SKU-2", Quantity = 2 },
                new OrderLineDto { Sku = "SKU-1", Quantity = 5 },
            ],
        };

        // Act
        var actual = await (
            from tags in dto.Tags.ValiMapEach(t => t.NotEmpty()).Unique(StringComparer.OrdinalIgnoreCase)
            from lines in dto.Lines.ValiMapEach(new OrderLineValiMapper(), CancellationToken.None).UniqueBy(x => x.Sku)
            select new CreateOrder { Tags = tags, Lines = lines }
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Tags[2]", "Duplicate value 'ALPHA'."),
            new ValidationError("Lines[2].Sku", "Duplicate key 'SKU-1'.")
        );
    }
}
