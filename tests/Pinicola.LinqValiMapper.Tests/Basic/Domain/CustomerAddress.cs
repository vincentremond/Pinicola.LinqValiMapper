namespace Pinicola.LinqValiMapper.Tests.Basic.Domain;

public record CustomerAddress
{
    public required string Street { get; init; }
    public required string City { get; init; }
    public required CountryCode CountryCode { get; init; }
}
