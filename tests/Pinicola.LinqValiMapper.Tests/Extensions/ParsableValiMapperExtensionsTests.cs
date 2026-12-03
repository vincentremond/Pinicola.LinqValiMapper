using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ParsableValiMapperExtensionsTests
{
    public class EventPayloadDto
    {
        public string Id { get; set; } = null!;
        public string EventDate { get; set; } = null!;
        public string Price { get; set; } = null!;
        public string Code { get; set; } = null!;
    }

    public record EventCode(string Value) : IParsable<EventCode>
    {
        public static EventCode Parse(string s, IFormatProvider? provider) =>
            TryParse(s, provider, out var result)
                ? result
                : throw new FormatException("Invalid EventCode.");

        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out EventCode result)
        {
            if (!string.IsNullOrEmpty(s) && s.StartsWith("EVT-", StringComparison.Ordinal))
            {
                result = new EventCode(s);
                return true;
            }

            result = null;
            return false;
        }
    }

    public record ValidEvent(Guid Id, DateOnly EventDate, decimal Price, EventCode Code);

    private static ValueTask<ValiMapResult<ValidEvent>> MapEvent(EventPayloadDto dto) =>
        from id in dto.Id.Parse<Guid>()
        from eventDate in dto.EventDate.NotEmpty().Parse<DateOnly>(CultureInfo.InvariantCulture)
        from price in dto.Price.Parse<decimal>(CultureInfo.InvariantCulture)
        from code in dto.Code.Parse<EventCode>()
        select new ValidEvent(id, eventDate, price, code);

    [Test]
    public async Task ValidStrings_ReturnsParsedDomainValues()
    {
        // Arrange
        var guid = Guid.Parse("d2719b1e-7c43-4f88-9b7a-1b2c3d4e5f60");
        var dto = new EventPayloadDto
        {
            Id = guid.ToString(),
            EventDate = "2026-12-03",
            Price = "49.95",
            Code = "EVT-100",
        };

        // Act
        var actual = await MapEvent(dto);

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(new ValidEvent(
            guid,
            new DateOnly(2026, 12, 3),
            49.95m,
            new EventCode("EVT-100")
        ));
    }

    [Test]
    public async Task NullOrUnparsableStrings_AccumulatesAllFailedProperties()
    {
        // Arrange
        var dto = new EventPayloadDto
        {
            Id = "not-a-guid",
            EventDate = "",
            Price = null!,
            Code = "BAD-100",
        };

        // Act
        var actual = await MapEvent(dto);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Id", "Value is not a valid Guid."),
            new ValidationError("EventDate", "Value cannot be empty."),
            new ValidationError("Price", "Value cannot be null."),
            new ValidationError("Code", "Value is not a valid EventCode.")
        );
    }
}
