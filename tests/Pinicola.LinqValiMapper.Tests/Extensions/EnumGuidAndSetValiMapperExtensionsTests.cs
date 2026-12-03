using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Basic.Domain;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class EnumGuidAndSetValiMapperExtensionsTests
{
    public class RawEnumDto
    {
        public CountryCode Country { get; set; }
        public CountryCode? OptionalCountry { get; set; }
    }

    [Test]
    public async Task IsDefined_WhenDefinedEnumValues_ReturnsMapped()
    {
        // Arrange
        var dto = new RawEnumDto { Country = CountryCode.France, OptionalCountry = CountryCode.Krakozhia };

        // Act
        var actual = await (
            from country in dto.Country.IsDefined()
            from optionalCountry in dto.OptionalCountry.IsDefined()
            select (country, optionalCountry)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be((CountryCode.France, CountryCode.Krakozhia));
    }

    [Test]
    public async Task IsDefined_WhenUndefinedCastIntegerOrNull_AccumulatesErrors()
    {
        // Arrange
        var dto = new RawEnumDto { Country = (CountryCode)999, OptionalCountry = null };

        // Act
        var actual = await (
            from country in dto.Country.IsDefined()
            from optionalCountry in dto.OptionalCountry.IsDefined()
            select (country, optionalCountry)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Country", "Value is not a valid CountryCode."),
            new ValidationError("OptionalCountry", "Value cannot be null.")
        );
    }
}
