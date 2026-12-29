using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ValiMapResultLinqExtensions
{
    extension(string? source)
    {
        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<string>> Where(
            Func<string, bool> predicate,
            [CallerArgumentExpression(nameof(source))] string expression = ""
        ) =>
            await source.NotNull(expression).Where(predicate);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> Select<TResult>(
            Func<string, TResult> selector,
            [CallerArgumentExpression(nameof(source))] string expression = ""
        ) =>
            await source.NotNull(expression).Select(selector);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<string, ValueTask<ValiMapResult<TCollection>>> collectionSelector,
            Func<string, TCollection, TResult> resultSelector,
            [CallerArgumentExpression(nameof(source))] string expression = ""
        ) =>
            await source.NotNull(expression).SelectMany(collectionSelector, resultSelector);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<string, TCollection?> collectionSelector,
            Func<string, TCollection, TResult> resultSelector,
            [CallerArgumentExpression(nameof(source))] string sourceExpression = "",
            [CallerArgumentExpression(nameof(collectionSelector))] string collectionExpression = ""
        ) where TCollection : class =>
            await source.NotNull(sourceExpression).SelectMany(
                x => collectionSelector(x).NotNull(collectionExpression),
                resultSelector
            );
    }

    extension<TSource>(TSource? source) where TSource : class
    {
        public async ValueTask<ValiMapResult<TSource>> Where(
            Func<TSource, bool> predicate,
            [CallerArgumentExpression(nameof(source))] string expression = ""
        ) =>
            await source.NotNull(expression).Where(predicate);

        public async ValueTask<ValiMapResult<TResult>> Select<TResult>(
            Func<TSource, TResult> selector,
            [CallerArgumentExpression(nameof(source))] string expression = ""
        ) =>
            await source.NotNull(expression).Select(selector);

        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<TSource, ValueTask<ValiMapResult<TCollection>>> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector,
            [CallerArgumentExpression(nameof(source))] string expression = ""
        ) =>
            await source.NotNull(expression).SelectMany(collectionSelector, resultSelector);

        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<TSource, TCollection?> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector,
            [CallerArgumentExpression(nameof(source))] string sourceExpression = "",
            [CallerArgumentExpression(nameof(collectionSelector))] string collectionExpression = ""
        ) where TCollection : class =>
            await source.NotNull(sourceExpression).SelectMany(
                x => collectionSelector(x).NotNull(collectionExpression),
                resultSelector
            );
    }

    extension<TSource>(ValueTask<ValiMapResult<TSource>> sourceTask)
    {
        public async ValueTask<ValiMapResult<TSource>> Where(Func<TSource, bool> predicate) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped when predicate(mapped.Value) => mapped,
                Mapped<TSource> mapped => new Failed(mapped.PropertyPath, "The specified condition was not met.")
                {
                    PartialValue = mapped.Value,
                },
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Select<TResult>(Func<TSource, TResult> selector) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => new Mapped<TResult>(selector(mapped.Value), mapped.PropertyPath),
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
                Failed failedSource => await AccumulateErrors(failedSource, collectionSelector, resultSelector),
            };

        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<TSource, TCollection?> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector,
            [CallerArgumentExpression(nameof(collectionSelector))] string expression = ""
        ) where TCollection : class =>
            await sourceTask.SelectMany(
                x => collectionSelector(x).NotNull(expression),
                resultSelector
            );

        public async ValueTask<ValiMapResult<TResult>> SelectMany<TCollection, TResult>(
            Func<TSource, TCollection?> collectionSelector,
            Func<TSource, TCollection, TResult> resultSelector,
            [CallerArgumentExpression(nameof(collectionSelector))] string expression = ""
        ) where TCollection : struct =>
            await sourceTask.SelectMany(
                x => collectionSelector(x).NotNull(expression),
                resultSelector
            );
    }

    private static async ValueTask<ValiMapResult<TResult>> AccumulateErrors<TSource, TCollection, TResult>(
        Failed failedSource,
        Func<TSource, ValueTask<ValiMapResult<TCollection>>> collectionSelector,
        Func<TSource, TCollection, TResult> resultSelector
    )
    {
        var partialSource = failedSource.PartialValue is TSource typedPartial
            ? typedPartial
            : default!;

        try
        {
            return await collectionSelector(partialSource) switch
            {
                Mapped<TCollection> mappedCollection => failedSource with
                {
                    PartialValue = SafeProjectPartial(resultSelector, partialSource, mappedCollection.Value),
                },
                Failed failedCollection => failedSource.Merge(failedCollection),
            };
        }
        catch (NullReferenceException)
        {
            return failedSource with { PartialValue = null };
        }
    }

    private static object? SafeProjectPartial<TSource, TCollection, TResult>(
        Func<TSource, TCollection, TResult> resultSelector,
        TSource partialSource,
        TCollection collectionValue
    )
    {
        if (!AnonymousTypeCache<TResult>.IsAnonymousType)
        {
            return null;
        }

        try
        {
            return resultSelector(partialSource, collectionValue);
        }
        catch (NullReferenceException)
        {
            return null;
        }
    }

    private static class AnonymousTypeCache<T>
    {
        public static readonly bool IsAnonymousType =
            typeof(T).IsClass
            && typeof(T).IsSealed
            && typeof(T).IsGenericType
            && string.IsNullOrEmpty(typeof(T).Namespace)
            && typeof(T).Name.Contains("AnonymousType", StringComparison.Ordinal)
            && Attribute.IsDefined(typeof(T), typeof(CompilerGeneratedAttribute), inherit: false);
    }
}
