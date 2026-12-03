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
}
