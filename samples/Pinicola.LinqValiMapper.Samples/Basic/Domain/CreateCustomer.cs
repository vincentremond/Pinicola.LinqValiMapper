namespace Pinicola.LinqValiMapper.Samples.Basic.Domain;

public record CreateCustomer
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string? Nickname { get; init; }
    public required int Age { get; init; }
    public required CustomerAddress Address { get; init; }
}
