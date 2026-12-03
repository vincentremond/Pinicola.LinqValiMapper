using Microsoft.Extensions.DependencyInjection;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public class ValiMapperDispatcher(IServiceProvider serviceProvider) : IValiMapperDispatcher
{
    public async ValueTask<ValiMapResult<TOut>> ValiMap<TIn, TOut>(TIn source, CancellationToken cancellationToken)
    {
        if (source is null)
        {
            return new Failed(string.Empty, "Value cannot be null.");
        }

        var mapper = serviceProvider.GetRequiredService<IValiMapper<TIn, TOut>>();
        return await mapper.ValiMap(source, cancellationToken);
    }

    public async ValueTask<ValiMapResult<TOut>> ValiMap<TDiscriminator, TIn, TOut>(
        TDiscriminator discriminator,
        TIn source,
        CancellationToken cancellationToken
    )
    {
        if (source is null)
        {
            return new Failed(string.Empty, "Value cannot be null.");
        }

        var resolver = serviceProvider.GetRequiredService<IValiMapperStrategyResolver<TDiscriminator, TIn, TOut>>();
        return await resolver.ValiMap(discriminator, source, cancellationToken);
    }
}
