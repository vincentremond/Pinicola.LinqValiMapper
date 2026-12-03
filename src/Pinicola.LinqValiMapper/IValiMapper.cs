using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public interface IValiMapper<in TIn, TOut>
{
    ValiMapResult<TOut> ValiMap(TIn source);
}
