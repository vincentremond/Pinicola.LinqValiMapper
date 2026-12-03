using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public interface IValiMapperDispatcher
{
    ValueTask<ValiMapResult<TOut>> ValiMap<TIn, TOut>(TIn source, CancellationToken cancellationToken);

    ValueTask<ValiMapResult<TOut>> ValiMap<TDiscriminator, TIn, TOut>(
        TDiscriminator discriminator,
        TIn source,
        CancellationToken cancellationToken
    );
}
