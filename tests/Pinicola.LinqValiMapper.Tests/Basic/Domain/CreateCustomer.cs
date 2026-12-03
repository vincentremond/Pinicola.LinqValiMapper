namespace Pinicola.LinqValiMapper.Tests.Basic.Domain;

public record CreateCustomer
{
    public required string Name { get; init; }
    public required int Age { get; init; }
    public required CustomerAddress Address { get; init; }
}
