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

    public class CashPaymentDto : PaymentDto;

    public abstract record Payment;
    public sealed record CardPayment(string CardNumber) : Payment;
    public sealed record SepaPayment(string Iban) : Payment;

    public class CheckoutDto
    {
        public List<PaymentDto> Payments { get; set; } = null!;
    }

    public record Checkout(ImmutableList<Payment> Payments);

    private static PolymorphicValiMapper<PaymentDto, Payment> CreatePaymentMapper() =>
        new PolymorphicValiMapper<PaymentDto, Payment>()
            .Add<CardPaymentDto, CardPayment>(card =>
                from cardNumber in card.CardNumber.HasLength(16)
                select new CardPayment(cardNumber)
            )
            .Add<SepaPaymentDto, SepaPayment>(sepa =>
                from iban in sepa.Iban.MustStartWith("FR")
                select new SepaPayment(iban)
            );

    [Test]
    public async Task PolymorphicMapper_DispatchesValidSubtypes()
    {
        // Arrange
        var paymentMapper = CreatePaymentMapper();
        var dto = new CheckoutDto
        {
            Payments =
            [
                new CardPaymentDto { CardNumber = "1234567812345678" },
                new SepaPaymentDto { Iban = "FR761234567890" },
            ],
        };

        // Act
        var actual = await (
            from payments in dto.Payments.ValiMapEach(paymentMapper, CancellationToken.None)
            select new Checkout(payments)
        );

        // Assert
        actual.Should().BeValid(out var checkout);
        checkout.Payments.Should().Equal(
            new CardPayment("1234567812345678"),
            new SepaPayment("FR761234567890")
        );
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
