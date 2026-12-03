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
    }
}
