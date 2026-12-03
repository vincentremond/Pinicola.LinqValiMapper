namespace Pinicola.LinqValiMapper.Samples.Api.Domain;

public record OrderLine
{
    public required string Sku { get; init; }
    public required int Quantity { get; init; }
}
