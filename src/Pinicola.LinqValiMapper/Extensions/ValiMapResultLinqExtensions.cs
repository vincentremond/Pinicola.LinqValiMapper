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

        public ValiMapResult<TResult> SelectMany<TCollection, TResult>(
            Func<TSource, ValiMapResult<TCollection>> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector
        ) =>
            source switch
            {
                Mapped<TSource> mappedSource => collectionSelector(mappedSource.Value) switch
                {
                    Mapped<TCollection> mappedCollection => new Mapped<TResult>(resultSelector(mappedSource.Value, mappedCollection.Value)),
                    Failed failed => failed,
                },
                Failed failed => failed,
            };
    }
}
