using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Samples.Collections.Domain;

public record CreateOrder
{
    public required ImmutableList<string> Tags { get; init; }
    public required ImmutableList<OrderLine> Lines { get; init; }
}
