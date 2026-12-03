using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class CollectionValiMapperExtensions
{
    extension<TItem>(IEnumerable<TItem?>? items) where TItem : class
    {
        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> ValiMapEach(
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await ValiMapEachCore<TItem?, TItem>(
                items,
                PropertyPathHelper.FromExpression(expression),
                static async (item, _) => new Mapped<TItem>(item!),
                CancellationToken.None
            );
    }

    extension<TItem>(IEnumerable<TItem>? items)
    {
        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> NotEmpty(
            [CallerArgumentExpression(nameof(items))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            if (items is null)
            {
                return new Failed(path, "Value cannot be null.");
            }

            var list = items as ImmutableList<TItem> ?? items.ToImmutableList();
            return list.Count > 0
                ? new Mapped<ImmutableList<TItem>>(list, path)
                : new Failed(path, "Value cannot be empty.");
        }

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> MinCount(
            int minCount,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await MaterializeCollection(items, expression).MinCount(minCount);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> MaxCount(
            int maxCount,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await MaterializeCollection(items, expression).MaxCount(maxCount);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> HasCount(
            int exactCount,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await MaterializeCollection(items, expression).Count(exactCount);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> HasCount(
            int minCount,
            int maxCount,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await MaterializeCollection(items, expression).Count(minCount, maxCount);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> Unique(
            IEqualityComparer<TItem>? comparer = null,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await MaterializeCollection(items, expression).Unique(comparer);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> UniqueBy<TKey>(
            Func<TItem, TKey> keySelector,
            IEqualityComparer<TKey>? comparer = null,
            [CallerArgumentExpression(nameof(items))] string expression = "",
            [CallerArgumentExpression(nameof(keySelector))] string keyExpression = ""
        ) =>
            await MaterializeCollection(items, expression).UniqueBy(keySelector, comparer, keyExpression);

        public async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEach<TResult>(
            Func<TItem, ValueTask<ValiMapResult<TResult>>> itemMapper,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await ValiMapEachCore(
                items,
                PropertyPathHelper.FromExpression(expression),
                (item, _) => itemMapper(item),
                CancellationToken.None
            );

        public async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEach<TResult>(
            Func<TItem, CancellationToken, ValueTask<ValiMapResult<TResult>>> itemMapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await ValiMapEachCore(
                items,
                PropertyPathHelper.FromExpression(expression),
                itemMapper,
                cancellationToken
            );

        public async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEach<TResult>(
            IValiMapper<TItem, TResult> itemMapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(items))] string expression = ""
        ) =>
            await ValiMapEachCore(
                items,
                PropertyPathHelper.FromExpression(expression),
                itemMapper.ValiMap,
                cancellationToken
            );
    }

    extension<TItem>(ValueTask<ValiMapResult<ImmutableList<TItem?>>> sourceTask) where TItem : class
    {
        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> ValiMapEach() =>
            await sourceTask switch
            {
                Mapped<ImmutableList<TItem?>> mapped => await ValiMapEachCore<TItem?, TItem>(
                    mapped.Value,
                    mapped.PropertyPath,
                    static async (item, _) => new Mapped<TItem>(item!),
                    CancellationToken.None
                ),
                Failed failed => failed,
            };
    }

    extension<TItem>(ValueTask<ValiMapResult<ImmutableList<TItem>>> sourceTask)
    {
        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> MinCount(int minCount) =>
            await sourceTask.Must(
                list => list.Count >= minCount,
                $"Collection must contain at least {minCount} items."
            );

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> MaxCount(int maxCount) =>
            await sourceTask.Must(
                list => list.Count <= maxCount,
                $"Collection must contain at most {maxCount} items."
            );

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> Count(int exactCount) =>
            await sourceTask.Must(
                list => list.Count == exactCount,
                $"Collection must contain {exactCount} items."
            );

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> Count(int minCount, int maxCount) =>
            await sourceTask.Must(
                list => list.Count >= minCount && list.Count <= maxCount,
                $"Collection count must be between {minCount} and {maxCount} items."
            );

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> HasCount(int exactCount) =>
            await sourceTask.Count(exactCount);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> HasCount(int minCount, int maxCount) =>
            await sourceTask.Count(minCount, maxCount);

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> Unique(IEqualityComparer<TItem>? comparer = null) =>
            await sourceTask switch
            {
                Mapped<ImmutableList<TItem>> mapped => ValidateUniqueBy(
                    mapped.Value,
                    mapped.PropertyPath,
                    static x => x,
                    string.Empty,
                    comparer,
                    isSelfKey: true
                ),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<ImmutableList<TItem>>> UniqueBy<TKey>(
            Func<TItem, TKey> keySelector,
            IEqualityComparer<TKey>? comparer = null,
            [CallerArgumentExpression(nameof(keySelector))] string keyExpression = ""
        ) =>
            await sourceTask switch
            {
                Mapped<ImmutableList<TItem>> mapped => ValidateUniqueBy(
                    mapped.Value,
                    mapped.PropertyPath,
                    keySelector,
                    PropertyPathHelper.FromExpression(keyExpression),
                    comparer,
                    isSelfKey: false
                ),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEach<TResult>(
            Func<TItem, ValueTask<ValiMapResult<TResult>>> itemMapper
        ) =>
            await sourceTask switch
            {
                Mapped<ImmutableList<TItem>> mapped => await ValiMapEachCore(
                    mapped.Value,
                    mapped.PropertyPath,
                    (item, _) => itemMapper(item),
                    CancellationToken.None
                ),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEach<TResult>(
            Func<TItem, CancellationToken, ValueTask<ValiMapResult<TResult>>> itemMapper,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<ImmutableList<TItem>> mapped => await ValiMapEachCore(
                    mapped.Value,
                    mapped.PropertyPath,
                    itemMapper,
                    cancellationToken
                ),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEach<TResult>(
            IValiMapper<TItem, TResult> itemMapper,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<ImmutableList<TItem>> mapped => await ValiMapEachCore(
                    mapped.Value,
                    mapped.PropertyPath,
                    itemMapper.ValiMap,
                    cancellationToken
                ),
                Failed failed => failed,
            };
    }

    private static async ValueTask<ValiMapResult<ImmutableList<TItem>>> MaterializeCollection<TItem>(
        IEnumerable<TItem>? items,
        string expression
    )
    {
        var path = PropertyPathHelper.FromExpression(expression);
        if (items is null)
        {
            return new Failed(path, "Value cannot be null.");
        }

        var list = items as ImmutableList<TItem> ?? items.ToImmutableList();
        return new Mapped<ImmutableList<TItem>>(list, path);
    }

    private static ValiMapResult<ImmutableList<TItem>> ValidateUniqueBy<TItem, TKey>(
        ImmutableList<TItem> items,
        string collectionPath,
        Func<TItem, TKey> keySelector,
        string keySubPath,
        IEqualityComparer<TKey>? comparer,
        bool isSelfKey
    )
    {
        var seen = new HashSet<TKey>(comparer ?? EqualityComparer<TKey>.Default);
        ImmutableList<ValidationError>.Builder? errorsBuilder = null;

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var itemPath = string.IsNullOrEmpty(collectionPath)
                ? $"[{index}]"
                : $"{collectionPath}[{index}]";

            if (item is null)
            {
                errorsBuilder ??= ImmutableList.CreateBuilder<ValidationError>();
                errorsBuilder.Add(new ValidationError(itemPath, "Value cannot be null."));
                continue;
            }

            var key = keySelector(item);
            if (!seen.Add(key))
            {
                errorsBuilder ??= ImmutableList.CreateBuilder<ValidationError>();
                var errorPath = string.IsNullOrEmpty(keySubPath)
                    ? itemPath
                    : $"{itemPath}.{keySubPath}";
                var message = isSelfKey
                    ? $"Duplicate value '{key}'."
                    : $"Duplicate key '{key}'.";
                errorsBuilder.Add(new ValidationError(errorPath, message));
            }
        }

        return errorsBuilder is null
            ? new Mapped<ImmutableList<TItem>>(items, collectionPath)
            : new Failed(errorsBuilder.ToImmutable());
    }

    private static async ValueTask<ValiMapResult<ImmutableList<TResult>>> ValiMapEachCore<TItem, TResult>(
        IEnumerable<TItem>? items,
        string collectionPath,
        Func<TItem, CancellationToken, ValueTask<ValiMapResult<TResult>>> itemMapper,
        CancellationToken cancellationToken
    )
    {
        if (items is null)
        {
            return new Failed(collectionPath, "Value cannot be null.");
        }

        var resultsBuilder = ImmutableList.CreateBuilder<TResult>();
        ImmutableList<ValidationError>.Builder? errorsBuilder = null;

        var index = 0;
        foreach (var item in items)
        {
            var itemPath = string.IsNullOrEmpty(collectionPath)
                ? $"[{index}]"
                : $"{collectionPath}[{index}]";

            if (item is null)
            {
                errorsBuilder ??= ImmutableList.CreateBuilder<ValidationError>();
                errorsBuilder.Add(new ValidationError(itemPath, "Value cannot be null."));
            }
            else
            {
                switch (await itemMapper(item, cancellationToken))
                {
                    case Mapped<TResult> mapped:
                        if (errorsBuilder is null)
                        {
                            resultsBuilder.Add(mapped.Value);
                        }
                        break;

                    case Failed failed:
                        errorsBuilder ??= ImmutableList.CreateBuilder<ValidationError>();
                        errorsBuilder.AddRange(failed.WithPrefix(itemPath).Errors);
                        break;
                }
            }

            index++;
        }

        return errorsBuilder is null
            ? new Mapped<ImmutableList<TResult>>(resultsBuilder.ToImmutable(), collectionPath)
            : new Failed(errorsBuilder.ToImmutable());
    }
}
