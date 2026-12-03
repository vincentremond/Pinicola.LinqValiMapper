using System.Collections.Immutable;
using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class PolymorphicValiMapperTests
{
    public abstract class PaymentDto;

    public class CardPaymentDto : PaymentDto
    {
        public string CardNumber { get; set; } = null!;
    }

    public class SepaPaymentDto : PaymentDto
    {
        public string Iban { get; set; } = null!;
    }

    public class VoucherPaymentDto : PaymentDto
    {
        public string Code { get; set; } = null!;
    }

    public class CashPaymentDto : PaymentDto;

    public abstract record Payment;
    public sealed record CardPayment(string CardNumber) : Payment;
    public sealed record SepaPayment(string Iban) : Payment;
    public sealed record VoucherPayment(string Code) : Payment;
    public sealed record RawVoucherCode(string Code);

    public class CheckoutDto
    {
        public List<PaymentDto> Payments { get; set; } = null!;
    }

    public record Checkout(ImmutableList<Payment> Payments);

    private sealed class CardPaymentValiMapper : IValiMapper<CardPaymentDto, CardPayment>
    {
        public ValueTask<ValiMapResult<CardPayment>> ValiMap(CardPaymentDto card, CancellationToken cancellationToken) =>
            from cardNumber in card.CardNumber.HasLength(16)
            select new CardPayment(cardNumber);
    }

    private sealed class RawVoucherValiMapper : IValiMapper<VoucherPaymentDto, RawVoucherCode>
    {
        public ValueTask<ValiMapResult<RawVoucherCode>> ValiMap(VoucherPaymentDto voucher, CancellationToken cancellationToken) =>
            from code in voucher.Code.NotEmpty()
            select new RawVoucherCode(code);
    }

    private static PolymorphicValiMapper<PaymentDto, Payment> CreatePaymentMapper() =>
        new PolymorphicValiMapper<PaymentDto, Payment>()
            .Add(new CardPaymentValiMapper())
            .Add<SepaPaymentDto, SepaPayment>((sepa, _) =>
                from iban in sepa.Iban.MustStartWith("FR")
                select new SepaPayment(iban)
            )
            .Add(new RawVoucherValiMapper(), raw => new VoucherPayment(raw.Code));

    [Test]
    public async Task PolymorphicMapper_DispatchesValidSubtypesAndHandlesNullRoot()
    {
        // Arrange
        var paymentMapper = CreatePaymentMapper();
        var projectedLambdaMapper = new PolymorphicValiMapper<PaymentDto, Payment>()
            .Add<CardPaymentDto, string>(card => card.CardNumber.HasLength(16), num => new CardPayment(num))
            .Add<SepaPaymentDto, SepaPayment>(sepa => from iban in sepa.Iban.MustStartWith("FR") select new SepaPayment(iban));

        var dto = new CheckoutDto
        {
            Payments =
            [
                new CardPaymentDto { CardNumber = "1234567812345678" },
                new SepaPaymentDto { Iban = "FR761234567890" },
                new VoucherPaymentDto { Code = "GIFT-10" },
            ],
        };

        // Act
        var actual = await (
            from payments in dto.Payments.ValiMapEach(paymentMapper, CancellationToken.None)
            select new Checkout(payments)
        );
        var projectedResult = await projectedLambdaMapper.ValiMap(new CardPaymentDto { CardNumber = "1234567812345678" }, CancellationToken.None);
        var nullRootResult = await paymentMapper.ValiMap(null!, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var checkout);
        checkout.Payments.Should().Equal(
            new CardPayment("1234567812345678"),
            new SepaPayment("FR761234567890"),
            new VoucherPayment("GIFT-10")
        );
        projectedResult.Should().BeValid().Which.Should().Be(new CardPayment("1234567812345678"));
        nullRootResult.Should().HaveErrorFor("", "Value cannot be null.");
    }

    [Test]
    public async Task PolymorphicMapper_AccumulatesSubtypeAndUnsupportedErrorsWithIndexedPaths()
    {
        // Arrange
        var paymentMapper = CreatePaymentMapper();
        var dto = new CheckoutDto
        {
            Payments =
            [
                new CardPaymentDto { CardNumber = "short" },
                new SepaPaymentDto { Iban = "DE0000" },
                new CashPaymentDto(),
            ],
        };

        // Act
        var actual = await (
            from payments in dto.Payments.ValiMapEach(paymentMapper, CancellationToken.None)
            select new Checkout(payments)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Payments[0].CardNumber", "Value must be 16 characters long."),
            new ValidationError("Payments[1].Iban", "Value must start with 'FR'."),
            new ValidationError("Payments[2]", "Unsupported subtype 'CashPaymentDto'.")
        );
    }
}
