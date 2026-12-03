using System.Text.Json.Serialization;

namespace Pinicola.LinqValiMapper.Samples.Api.Domain;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CardPaymentMethod), "card")]
[JsonDerivedType(typeof(SepaPaymentMethod), "sepa")]
public abstract record PaymentMethod;

public sealed record CardPaymentMethod(string CardNumber, int ExpiryYear) : PaymentMethod;

public sealed record SepaPaymentMethod(string Iban) : PaymentMethod;

public record ProcessCheckout
{
    public required Guid CheckoutId { get; init; }
    public required decimal Amount { get; init; }
    public required PaymentMethod Payment { get; init; }
}
