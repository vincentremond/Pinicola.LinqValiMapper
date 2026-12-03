using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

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

    public class ScheduleDto
    {
        public int Priority { get; set; }
        public DateOnly StartDate { get; set; }
        public DateTimeOffset? Deadline { get; set; }
        public TimeSpan Duration { get; set; }
    }

    public record Schedule(int Priority, DateOnly StartDate, DateTimeOffset Deadline, TimeSpan Duration);

    [Test]
    public async Task ComparisonRules_AcrossNumbersDatesAndTimeSpans_ValidateCorrectly()
    {
        // Arrange
        var minDate = new DateOnly(2026, 1, 1);
        var maxDeadline = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var maxDuration = TimeSpan.FromHours(8);

        var validDto = new ScheduleDto
        {
            Priority = 2,
            StartDate = minDate,
            Deadline = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
            Duration = maxDuration,
        };

        var invalidDto = new ScheduleDto
        {
            Priority = 1,
            StartDate = new DateOnly(2025, 12, 31),
            Deadline = maxDeadline,
            Duration = TimeSpan.FromHours(9),
        };

        // Act
        var validResult = await (
            from priority in validDto.Priority.GreaterThan(1)
            from startDate in validDto.StartDate.GreaterThanOrEqualTo(minDate)
            from deadline in validDto.Deadline.LessThan(maxDeadline)
            from duration in validDto.Duration.LessThanOrEqualTo(maxDuration)
            select new Schedule(priority, startDate, deadline, duration)
        );

        var invalidResult = await (
            from priority in invalidDto.Priority.GreaterThan(1)
            from startDate in invalidDto.StartDate.GreaterThanOrEqualTo(minDate)
            from deadline in invalidDto.Deadline.LessThan(maxDeadline)
            from duration in invalidDto.Duration.LessThanOrEqualTo(maxDuration)
            select new Schedule(priority, startDate, deadline, duration)
        );

        // Assert
        validResult.Should().BeValid(out _);

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Priority", "Value must be greater than 1."),
            new ValidationError("StartDate", $"Value must be greater than or equal to {minDate}."),
            new ValidationError("Deadline", $"Value must be less than {maxDeadline}."),
            new ValidationError("Duration", $"Value must be less than or equal to {maxDuration}.")
        );
    }

    [TestCase(1, 5, true)]
    [TestCase(10, 9, true)]
    [TestCase(0, 1, false)]
    [TestCase(11, 10, false)]
    public async Task BetweenAndExclusiveBetween_ValidateBoundaries(int inclusiveValue, int exclusiveValue, bool expectedValid)
    {
        // Arrange
        var dto = new ScheduleDto { Priority = inclusiveValue, Duration = TimeSpan.FromMinutes(exclusiveValue) };

        // Act
        var actual = await (
            from priority in dto.Priority.Between(1, 10)
            from duration in dto.Duration.ExclusiveBetween(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10))
            select (priority, duration)
        );

        // Assert
        if (expectedValid)
        {
            actual.Should().BeValid(out _);
        }
        else
        {
            actual.Should().BeFailed(out var failed);
            failed.Errors.Should().Equal(
                new ValidationError("Priority", "Value must be between 1 and 10."),
                new ValidationError("Duration", $"Value must be exclusively between {TimeSpan.FromMinutes(1)} and {TimeSpan.FromMinutes(10)}.")
            );
        }
    }

    [TestCase("123.45", false, true)]
    [TestCase("-999.99", false, true)]
    [TestCase("0.05", false, true)]
    [TestCase("123.4500", false, false)]
    [TestCase("123.4500", true, true)]
    [TestCase("1234.5", false, false)]
    [TestCase("12.345", false, false)]
    public async Task PrecisionScale_ValidatesDigitsAndScale(string rawDecimal, bool ignoreTrailingZeros, bool expectedValid)
    {
        // Arrange
        var amount = decimal.Parse(rawDecimal, System.Globalization.CultureInfo.InvariantCulture);
        var dto = new MetricsDto { Price = amount };

        // Act
        var actual = await (
            from price in dto.Price.PrecisionScale(precision: 5, scale: 2, ignoreTrailingZeros)
            select price
        );

        // Assert
        if (expectedValid)
        {
            actual.Should().BeValid(out var result);
            result.Should().Be(amount);
        }
        else
        {
            actual.Should().BeFailed(out var failed);
            failed.Errors.Should().Equal(
                new ValidationError("Price", "Value must not be more than 5 digits in total, with allowance for 2 decimals.")
            );
        }
    }

    [Test]
    public async Task NullableStructAndChainedNumericComparableOverloads_ValidateCorrectly()
    {
        // Arrange
        int? nullablePositive = 5;
        decimal? nullableAmount = 12.34m;
        int? nullableBound = 5;

        // Act
        var validChained = await (
            from pos in nullablePositive.Positive().GreaterThan(1).GreaterThanOrEqualTo(5).LessThan(10).LessThanOrEqualTo(5).Between(1, 5).ExclusiveBetween(4, 6)
            from nonNeg in 0.NonNegative()
            from chainedPos in "7".Parse<int>().Positive().NonNegative()
            from amount in nullableAmount.PrecisionScale(5, 2)
            from chainedAmount in "99.95".Parse<decimal>(System.Globalization.CultureInfo.InvariantCulture).PrecisionScale(5, 2)
            from nb in nullableBound.GreaterThan(1)
            from nbGe in nullableBound.GreaterThanOrEqualTo(5)
            from nbLe in nullableBound.LessThanOrEqualTo(5)
            from nbBet in nullableBound.Between(1, 5)
            from nbEx in nullableBound.ExclusiveBetween(4, 6)
            select (pos, nonNeg, chainedPos, amount, chainedAmount, nb, nbGe, nbLe, nbBet, nbEx)
        );

        // Assert
        validChained.Should().BeValid(out _);
    }
}
