using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public interface IValiMapperStrategyResolver<in TDiscriminator, in TIn, TOut>
{
    ValueTask<ValiMapResult<TOut>> ValiMap(
        TDiscriminator discriminator,
        TIn source,
        CancellationToken cancellationToken
    );
}
