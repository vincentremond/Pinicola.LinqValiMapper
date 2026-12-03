using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ValiMapResultLinqExtensions
{
    extension<TSource>(ValueTask<ValiMapResult<TSource>> sourceTask)
    {
        public async ValueTask<ValiMapResult<TResult>> Select<TResult>(Func<TSource, TResult> selector) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => new Mapped<TResult>(selector(mapped.Value)),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<TSource, ValueTask<ValiMapResult<TCollection>>> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mappedSource => await collectionSelector(mappedSource.Value) switch
                {
                    Mapped<TCollection> mappedCollection => new Mapped<TResult>(resultSelector(mappedSource.Value, mappedCollection.Value)),
                    Failed failedCollection => failedCollection,
                },
                Failed failedSource => await AccumulateErrors<TSource, TCollection, TResult>(failedSource, collectionSelector),
            };
    }

    private static async ValueTask<ValiMapResult<TResult>> AccumulateErrors<TSource, TCollection, TResult>(
        Failed failedSource,
        Func<TSource, ValueTask<ValiMapResult<TCollection>>> collectionSelector
    )
    {
        try
        {
            return await collectionSelector(default!) switch
            {
                Mapped<TCollection> => failedSource,
                Failed failedCollection => failedSource.Merge(failedCollection),
            };
        }
        catch (NullReferenceException)
        {
            return failedSource;
        }
    }
}
