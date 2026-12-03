using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.ValiMappers;

public class ProcessCheckoutValiMapper : IValiMapper<ProcessCheckoutDto, ProcessCheckout>
{
    private static readonly PolymorphicValiMapper<PaymentMethodDto, PaymentMethod> PaymentMapper =
        new PolymorphicValiMapper<PaymentMethodDto, PaymentMethod>()
            .Add<CardPaymentMethodDto, CardPaymentMethod>(card =>
                from cardNumber in card.CardNumber.Trimmed().HasLength(16)
                from expiryYear in card.ExpiryYear.GreaterThanOrEqualTo(2026)
                select new CardPaymentMethod(cardNumber, expiryYear)
            )
            .Add<SepaPaymentMethodDto, SepaPaymentMethod>(sepa =>
                from iban in sepa.Iban.Trimmed().MustStartWith("FR").MinLength(14)
                select new SepaPaymentMethod(iban)
            );

    public ValueTask<ValiMapResult<ProcessCheckout>> ValiMap(
        ProcessCheckoutDto dto,
        CancellationToken cancellationToken
    ) =>
        from checkoutId in dto.CheckoutId.NotEmpty()
        from amount in dto.Amount.Positive().PrecisionScale(8, 2)
        from payment in dto.Payment.ValiMap(PaymentMapper, cancellationToken)
        select new ProcessCheckout
        {
            CheckoutId = checkoutId,
            Amount = amount,
            Payment = payment,
        };
}
