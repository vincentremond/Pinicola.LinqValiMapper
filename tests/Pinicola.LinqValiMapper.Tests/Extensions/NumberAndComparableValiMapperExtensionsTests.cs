using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class NumberAndComparableValiMapperExtensionsTests
{
    public class MetricsDto
    {
        public decimal Price { get; set; }
        public long? Stock { get; set; }
        public double Weight { get; set; }
    }

    public record Metrics(decimal Price, long Stock, double Weight);

    [Test]
    public async Task PositiveAndNonNegative_AcrossNumericTypes_ReturnMappedWhenValid()
    {
        // Arrange
        var dto = new MetricsDto { Price = 19.99m, Stock = 0L, Weight = 0.5d };

        // Act
        var actual = await (
            from price in dto.Price.Positive()
            from stock in dto.Stock.NonNegative()
            from weight in dto.Weight.Positive()
            select new Metrics(price, stock, weight)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(new Metrics(19.99m, 0L, 0.5d));
    }

    [Test]
    public async Task PositiveAndNonNegative_WhenZeroNegativeOrNaN_AccumulateErrors()
    {
        // Arrange
        var dto = new MetricsDto { Price = 0m, Stock = -1L, Weight = double.NaN };

        // Act
        var actual = await (
            from price in dto.Price.Positive()
            from stock in dto.Stock.NonNegative()
            from weight in dto.Weight.Positive()
            select new Metrics(price, stock, weight)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Price", "Value must be positive."),
            new ValidationError("Stock", "Value must not be negative."),
            new ValidationError("Weight", "Value must be positive.")
        );
    }
}
