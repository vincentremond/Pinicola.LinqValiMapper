namespace Pinicola.LinqValiMapper.Samples.Api.Domain;

public record CustomerAddress
{
    public required string Street { get; init; }
    public required string City { get; init; }
    public required CountryCode Country { get; init; }
    public required ZipCode ZipCode { get; init; }
}
