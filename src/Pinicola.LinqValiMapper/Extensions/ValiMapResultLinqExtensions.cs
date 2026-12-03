using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ValiMapResultLinqExtensions
{
    extension<TSource>(ValiMapResult<TSource> source)
    {
        public ValiMapResult<TResult> Select<TResult>(Func<TSource, TResult> selector) =>
            source switch
            {
                Mapped<TSource> mapped => new Mapped<TResult>(selector(mapped.Value)),
                Failed failed => failed,
            };
    }
}
