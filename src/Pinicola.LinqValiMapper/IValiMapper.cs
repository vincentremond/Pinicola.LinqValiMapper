using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public interface IValiMapper<in TIn, TOut>
{
    ValueTask<ValiMapResult<TOut>> ValiMap(TIn source, CancellationToken cancellationToken);
}
