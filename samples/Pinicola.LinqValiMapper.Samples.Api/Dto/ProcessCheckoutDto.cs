using System.Text.Json.Serialization;

namespace Pinicola.LinqValiMapper.Samples.Api.Dto;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CardPaymentMethodDto), "card")]
[JsonDerivedType(typeof(SepaPaymentMethodDto), "sepa")]
[JsonDerivedType(typeof(UnsupportedCashPaymentMethodDto), "cash")]
public abstract class PaymentMethodDto;

public sealed class CardPaymentMethodDto : PaymentMethodDto
{
    public string CardNumber { get; set; } = null!;
    public int ExpiryYear { get; set; }
}

public sealed class SepaPaymentMethodDto : PaymentMethodDto
{
    public string Iban { get; set; } = null!;
}

public sealed class UnsupportedCashPaymentMethodDto : PaymentMethodDto;

public class ProcessCheckoutDto
{
    public Guid CheckoutId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethodDto Payment { get; set; } = null!;
}
