using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public class ValiMapperStrategyResolver<TDiscriminator, TIn, TOut>(
    IEnumerable<IValiMapperStrategy<TDiscriminator, TIn, TOut>> strategies
) : IValiMapperStrategyResolver<TDiscriminator, TIn, TOut>
{
    private readonly IValiMapperStrategy<TDiscriminator, TIn, TOut>[] _strategies = [.. strategies];

    public async ValueTask<ValiMapResult<TOut>> ValiMap(
        TDiscriminator discriminator,
        TIn source,
        CancellationToken cancellationToken
    )
    {
        foreach (var strategy in _strategies)
        {
            if (strategy.CanHandle(discriminator))
            {
                return await strategy.ValiMap(source, cancellationToken);
            }
        }

        return new Failed(string.Empty, $"No validation strategy registered for '{discriminator}'.");
    }
}
