using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class NullableProjectionValiMapperExtensions
{
    extension<T>(T? value) where T : class
    {
        public async ValueTask<ValiMapResult<TResult?>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TResult : struct
        {
            var path = PropertyPathHelper.FromExpression(expression);
            if (value is null)
            {
                return new Mapped<TResult?>(null, path);
            }

            return await mapper(value) switch
            {
                Mapped<TResult> innerMapped => new Mapped<TResult?>(innerMapped.Value, path),
                Failed innerFailed => innerFailed.WithPrefix(path),
            };
        }

        public async ValueTask<ValiMapResult<TResult?>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TResult : struct
        {
            var path = PropertyPathHelper.FromExpression(expression);
            if (value is null)
            {
                return new Mapped<TResult?>(null, path);
            }

            return await mapper(value, cancellationToken) switch
            {
                Mapped<TResult> innerMapped => new Mapped<TResult?>(innerMapped.Value, path),
                Failed innerFailed => innerFailed.WithPrefix(path),
            };
        }

        public async ValueTask<ValiMapResult<TResult?>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TResult : struct =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, expression);

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            Func<TResult> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return value is null
                ? new Mapped<TResult>(onNull(), path)
                : await MapWithPath(mapper(value), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            Func<Task<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return value is null
                ? new Mapped<TResult>(await onNull(), path)
                : await MapWithPath(mapper(value), path);
        }

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            Func<ValueTask<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return value is null
                ? new Mapped<TResult>(await onNull(), path)
                : await MapWithPath(mapper(value), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            Func<TResult> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return value is null
                ? new Mapped<TResult>(onNull(), path)
                : await MapWithPath(mapper(value, cancellationToken), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, Task<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return value is null
                ? new Mapped<TResult>(await onNull(cancellationToken), path)
                : await MapWithPath(mapper(value, cancellationToken), path);
        }

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, ValueTask<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return value is null
                ? new Mapped<TResult>(await onNull(cancellationToken), path)
                : await MapWithPath(mapper(value, cancellationToken), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            Func<TResult> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, onNull, expression);

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, Task<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, onNull, expression);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, ValueTask<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, onNull, expression);
    }

    extension<T>(T? value) where T : struct
    {
        public async ValueTask<ValiMapResult<TResult?>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TResult : class
        {
            var path = PropertyPathHelper.FromExpression(expression);
            if (!value.HasValue)
            {
                return new Mapped<TResult?>(null, path);
            }

            return await mapper(value.Value) switch
            {
                Mapped<TResult> innerMapped => new Mapped<TResult?>(innerMapped.Value, path),
                Failed innerFailed => innerFailed.WithPrefix(path),
            };
        }

        public async ValueTask<ValiMapResult<TResult?>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TResult : class
        {
            var path = PropertyPathHelper.FromExpression(expression);
            if (!value.HasValue)
            {
                return new Mapped<TResult?>(null, path);
            }

            return await mapper(value.Value, cancellationToken) switch
            {
                Mapped<TResult> innerMapped => new Mapped<TResult?>(innerMapped.Value, path),
                Failed innerFailed => innerFailed.WithPrefix(path),
            };
        }

        public async ValueTask<ValiMapResult<TResult?>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TResult : class =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, expression);

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            Func<TResult> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return !value.HasValue
                ? new Mapped<TResult>(onNull(), path)
                : await MapWithPath(mapper(value.Value), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            Func<Task<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return !value.HasValue
                ? new Mapped<TResult>(await onNull(), path)
                : await MapWithPath(mapper(value.Value), path);
        }

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            Func<ValueTask<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return !value.HasValue
                ? new Mapped<TResult>(await onNull(), path)
                : await MapWithPath(mapper(value.Value), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            Func<TResult> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return !value.HasValue
                ? new Mapped<TResult>(onNull(), path)
                : await MapWithPath(mapper(value.Value, cancellationToken), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, Task<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return !value.HasValue
                ? new Mapped<TResult>(await onNull(cancellationToken), path)
                : await MapWithPath(mapper(value.Value, cancellationToken), path);
        }

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, ValueTask<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            var path = PropertyPathHelper.FromExpression(expression);
            return !value.HasValue
                ? new Mapped<TResult>(await onNull(cancellationToken), path)
                : await MapWithPath(mapper(value.Value, cancellationToken), path);
        }

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            Func<TResult> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, onNull, expression);

        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, Task<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, onNull, expression);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> MayBeNull<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            Func<CancellationToken, ValueTask<TResult>> onNull,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.MayBeNull(mapper.ValiMap, cancellationToken, onNull, expression);
    }

    extension<T>(ValueTask<ValiMapResult<T?>> sourceTask) where T : class
    {
        public async ValueTask<ValiMapResult<T>> DefaultIfNull(T fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? fallback, mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<T>> DefaultIfNull(Func<T> fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? fallback(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<T>> DefaultIfNull(Func<Task<T>> fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<T>> DefaultIfNull(Func<ValueTask<T>> fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<T>> DefaultIfNull(
            Func<CancellationToken, Task<T>> fallback,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<T>> DefaultIfNull(
            Func<CancellationToken, ValueTask<T>> fallback,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            TResult onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(onNull, mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<TResult> onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(onNull(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<Task<TResult>> onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<ValueTask<TResult>> onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<CancellationToken, Task<TResult>> onNull,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<CancellationToken, ValueTask<TResult>> onNull,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };
    }

    extension<T>(ValueTask<ValiMapResult<T?>> sourceTask) where T : struct
    {
        public async ValueTask<ValiMapResult<T>> DefaultIfNull(T fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? fallback, mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<T>> DefaultIfNull(Func<T> fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? fallback(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<T>> DefaultIfNull(Func<Task<T>> fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<T>> DefaultIfNull(Func<ValueTask<T>> fallback) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<T>> DefaultIfNull(
            Func<CancellationToken, Task<T>> fallback,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<T>> DefaultIfNull(
            Func<CancellationToken, ValueTask<T>> fallback,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> mapped => new Mapped<T>(mapped.Value ?? await fallback(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            TResult onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(onNull, mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<TResult> onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(onNull(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<Task<TResult>> onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<ValueTask<TResult>> onNull
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<CancellationToken, Task<TResult>> onNull,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TResult>> Match<TResult>(
            Func<T, TResult> onValue,
            Func<CancellationToken, ValueTask<TResult>> onNull,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<T?> { Value: { } value } mapped => new Mapped<TResult>(onValue(value), mapped.PropertyPath),
                Mapped<T?> mapped => new Mapped<TResult>(await onNull(cancellationToken), mapped.PropertyPath),
                Failed failed => failed.SealRuleOverride(),
            };
    }

    private static async ValueTask<ValiMapResult<TResult>> MapWithPath<TResult>(
        ValueTask<ValiMapResult<TResult>> innerTask,
        string path
    ) =>
        await innerTask switch
        {
            Mapped<TResult> innerMapped => new Mapped<TResult>(innerMapped.Value, path),
            Failed innerFailed => innerFailed.WithPrefix(path),
        };
}
