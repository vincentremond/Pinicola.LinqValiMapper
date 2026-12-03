using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ObjectValiMapperExtensions
{
    extension<T>(T? value) where T : struct
    {
        public async ValueTask<ValiMapResult<T>> NotNull([CallerArgumentExpression(nameof(value))] string expression = "") =>
            value.HasValue
                ? new Mapped<T>(value.Value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), "Value cannot be null.");

        public async ValueTask<ValiMapResult<T?>> MayBeNull([CallerArgumentExpression(nameof(value))] string expression = "") =>
            new Mapped<T?>(value, PropertyPathHelper.FromExpression(expression));
    }

    extension<T>(T? value) where T : class
    {
        public async ValueTask<ValiMapResult<T>> NotNull([CallerArgumentExpression(nameof(value))] string expression = "") =>
            value is not null
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), "Value cannot be null.");

        public async ValueTask<ValiMapResult<T?>> MayBeNull([CallerArgumentExpression(nameof(value))] string expression = "") =>
            new Mapped<T?>(value, PropertyPathHelper.FromExpression(expression));

        public async ValueTask<ValiMapResult<T>> Must(
            Func<T, bool> predicate,
            string errorMessage = "The specified condition was not met.",
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Must(predicate, errorMessage);

        public async ValueTask<ValiMapResult<T>> Must(
            Func<T, Task<bool>> predicate,
            string errorMessage = "The specified condition was not met.",
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Must(predicate, errorMessage);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<T>> Must(
            Func<T, ValueTask<bool>> predicate,
            string errorMessage = "The specified condition was not met.",
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Must(predicate, errorMessage);

        public async ValueTask<ValiMapResult<T>> Must(
            Func<T, CancellationToken, Task<bool>> predicate,
            CancellationToken cancellationToken,
            string errorMessage = "The specified condition was not met.",
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Must(predicate, cancellationToken, errorMessage);

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<T>> Must(
            Func<T, CancellationToken, ValueTask<bool>> predicate,
            CancellationToken cancellationToken,
            string errorMessage = "The specified condition was not met.",
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Must(predicate, cancellationToken, errorMessage);

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            Func<T, ValueTask<ValiMapResult<TResult>>> mapper,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).ValiMap(mapper);

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            Func<T, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).ValiMap(mapper, cancellationToken);

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            IValiMapper<T, TResult> mapper,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).ValiMap(mapper, cancellationToken);

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TDiscriminator, TResult>(
            IValiMapperStrategyResolver<TDiscriminator, T, TResult> strategyResolver,
            TDiscriminator discriminator,
            CancellationToken cancellationToken,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).ValiMap(strategyResolver, discriminator, cancellationToken);
    }

    extension<TSource>(ValueTask<ValiMapResult<TSource>> sourceTask)
    {
        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, bool> predicate,
            string errorMessage = "The specified condition was not met."
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped when predicate(mapped.Value) => mapped,
                Mapped<TSource> mapped => new Failed(mapped.PropertyPath, errorMessage),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, Task<bool>> predicate,
            string errorMessage = "The specified condition was not met."
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value)
                    ? mapped
                    : new Failed(mapped.PropertyPath, errorMessage),
                Failed failed => failed,
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, ValueTask<bool>> predicate,
            string errorMessage = "The specified condition was not met."
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value)
                    ? mapped
                    : new Failed(mapped.PropertyPath, errorMessage),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, CancellationToken, Task<bool>> predicate,
            CancellationToken cancellationToken,
            string errorMessage = "The specified condition was not met."
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value, cancellationToken)
                    ? mapped
                    : new Failed(mapped.PropertyPath, errorMessage),
                Failed failed => failed,
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, CancellationToken, ValueTask<bool>> predicate,
            CancellationToken cancellationToken,
            string errorMessage = "The specified condition was not met."
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value, cancellationToken)
                    ? mapped
                    : new Failed(mapped.PropertyPath, errorMessage),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(Func<TSource, ValueTask<ValiMapResult<TResult>>> mapper) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await mapper(mapped.Value) switch
                {
                    Mapped<TResult> innerMapped => innerMapped with { PropertyPath = mapped.PropertyPath },
                    Failed innerFailed => innerFailed.WithPrefix(mapped.PropertyPath),
                },
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            Func<TSource, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await mapper(mapped.Value, cancellationToken) switch
                {
                    Mapped<TResult> innerMapped => innerMapped with { PropertyPath = mapped.PropertyPath },
                    Failed innerFailed => innerFailed.WithPrefix(mapped.PropertyPath),
                },
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            IValiMapper<TSource, TResult> mapper,
            CancellationToken cancellationToken
        ) =>
            await sourceTask.ValiMap(mapper.ValiMap, cancellationToken);

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TDiscriminator, TResult>(
            IValiMapperStrategyResolver<TDiscriminator, TSource, TResult> strategyResolver,
            TDiscriminator discriminator,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await strategyResolver.ValiMap(discriminator, mapped.Value, cancellationToken) switch
                {
                    Mapped<TResult> innerMapped => innerMapped with { PropertyPath = mapped.PropertyPath },
                    Failed innerFailed => innerFailed.WithPrefix(mapped.PropertyPath),
                },
                Failed failed => failed,
            };
    }
}
