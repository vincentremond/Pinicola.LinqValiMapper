using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class EnumGuidAndSetValiMapperExtensionsTests
{
    public enum OrderStatus
    {
        Pending,
        Shipped,
    }

    public class RawEnumDto
    {
        public OrderStatus Status { get; set; }
        public OrderStatus? OptionalStatus { get; set; }
        public string RawStatus { get; set; } = null!;
    }

    [Test]
    public async Task ToEnum_ParsesCaseSensitiveAndCaseInsensitiveAndRejectsInvalidOrNumericStrings()
    {
        // Arrange
        var validDto = new RawEnumDto { RawStatus = "shipped" };

        // Act
        var sensitiveResult = await validDto.RawStatus.ToEnum<OrderStatus>();
        var insensitiveResult = await validDto.RawStatus.ToEnum<OrderStatus>(ignoreCase: true);
        var numericResult = await "999".ToEnum<OrderStatus>();
        var nullResult = await ((string?)null).ToEnum<OrderStatus>();

        // Assert
        sensitiveResult.Should().HaveErrorFor("RawStatus", "Value is not a valid OrderStatus.");
        insensitiveResult.Should().BeValid().Which.Should().Be(OrderStatus.Shipped);
        numericResult.Should().HaveErrorFor("", "Value is not a valid OrderStatus.");
        nullResult.Should().HaveErrorFor("", "Value cannot be null.");
    }

    [Test]
    public async Task IsDefined_WhenDefinedEnumValues_ReturnsMapped()
    {
        // Arrange
        var dto = new RawEnumDto { Status = OrderStatus.Pending, OptionalStatus = OrderStatus.Shipped };

        // Act
        var actual = await (
            from status in dto.Status.IsDefined()
            from optionalStatus in dto.OptionalStatus.IsDefined()
            select (status, optionalStatus)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be((OrderStatus.Pending, OrderStatus.Shipped));
    }

    [Test]
    public async Task IsDefined_WhenUndefinedCastIntegerOrNull_AccumulatesErrors()
    {
        // Arrange
        var dto = new RawEnumDto { Status = (OrderStatus)999, OptionalStatus = null };

        // Act
        var actual = await (
            from status in dto.Status.IsDefined()
            from optionalStatus in dto.OptionalStatus.IsDefined()
            select (status, optionalStatus)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Status", "Value is not a valid OrderStatus."),
            new ValidationError("OptionalStatus", "Value cannot be null.")
        );
    }

    public class GuidPayloadDto
    {
        public Guid TenantId { get; set; }
        public Guid? CorrelationId { get; set; }
        public string RawUserId { get; set; } = null!;
    }

    [Test]
    public async Task GuidNotEmpty_ValidatesDirectNullableAndChainedGuids()
    {
        // Arrange
        var g1 = Guid.NewGuid();
        var g2 = Guid.NewGuid();
        var g3 = Guid.NewGuid();

        var validDto = new GuidPayloadDto { TenantId = g1, CorrelationId = g2, RawUserId = g3.ToString() };
        var invalidDto = new GuidPayloadDto { TenantId = Guid.Empty, CorrelationId = null, RawUserId = Guid.Empty.ToString() };

        // Act
        var validResult = await (
            from tenantId in validDto.TenantId.NotEmpty()
            from correlationId in validDto.CorrelationId.NotEmpty()
            from userId in validDto.RawUserId.Parse<Guid>().NotEmpty()
            select (tenantId, correlationId, userId)
        );

        var invalidResult = await (
            from tenantId in invalidDto.TenantId.NotEmpty()
            from correlationId in invalidDto.CorrelationId.NotEmpty()
            from userId in invalidDto.RawUserId.Parse<Guid>().NotEmpty()
            select (tenantId, correlationId, userId)
        );

        // Assert
        validResult.Should().BeValid(out var mapped);
        mapped.Should().Be((g1, g2, g3));

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("TenantId", "Value cannot be empty."),
            new ValidationError("CorrelationId", "Value cannot be null."),
            new ValidationError("RawUserId", "Value cannot be empty.")
        );
    }

    public class PaymentConfigDto
    {
        public string Currency { get; set; } = null!;
        public string Confirmation { get; set; } = null!;
        public int Retries { get; set; }
    }

    [Test]
    public async Task OneOfEqualAndNotEqual_ValidateExpectedAndDisallowedValues()
    {
        // Arrange
        var validDto = new PaymentConfigDto { Currency = "eur", Confirmation = "CONFIRM", Retries = 3 };
        var invalidDto = new PaymentConfigDto { Currency = "GBP", Confirmation = "NOPE", Retries = 13 };

        // Act
        var validResult = await (
            from currency in validDto.Currency.OneOf(["EUR", "USD"], StringComparer.OrdinalIgnoreCase)
            from confirmation in validDto.Confirmation.Equal("CONFIRM")
            from retries in validDto.Retries.NotEqual(13).OneOf(1, 2, 3)
            select (currency, confirmation, retries)
        );

        var invalidResult = await (
            from currency in invalidDto.Currency.OneOf(["EUR", "USD"])
            from confirmation in invalidDto.Confirmation.Equal("CONFIRM")
            from retries in invalidDto.Retries.NotEqual(13)
            select (currency, confirmation, retries)
        );

        // Assert
        validResult.Should().BeValid(out var mapped);
        mapped.Should().Be(("eur", "CONFIRM", 3));

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Currency", "Value must be one of [EUR, USD]."),
            new ValidationError("Confirmation", "Value must equal 'CONFIRM'."),
            new ValidationError("Retries", "Value must not equal '13'.")
        );
    }

    [Test]
    public async Task StructAndChainedEqualityOverloads_ValidateExpectedValues()
    {
        // Arrange
        int? optionalCode = 10;

        // Act
        var valid = await (
            from directEq in 10.Equal(10)
            from directOneOf in 10.OneOf([10, 20])
            from nullableEq in optionalCode.Equal(10)
            from nullableNe in optionalCode.NotEqual(99)
            from nullableOneOf in optionalCode.OneOf([10, 20])
            from chainedNe in "10".Parse<int>().NotEqual(99)
            from chainedStr in "eur".NotEmpty().OneOf(["EUR", "USD"], StringComparer.OrdinalIgnoreCase)
            select (directEq, directOneOf, nullableEq, nullableNe, nullableOneOf, chainedNe, chainedStr)
        );

        // Assert
        valid.Should().BeValid(out _);
    }
}
