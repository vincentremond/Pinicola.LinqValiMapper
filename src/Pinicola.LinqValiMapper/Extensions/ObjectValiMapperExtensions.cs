using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ObjectValiMapperExtensions
{
    extension<T>(T? value) where T : class
    {
        public async ValueTask<ValiMapResult<T>> NotNull() =>
            value is not null
                ? new Mapped<T>(value)
                : new Failed();
    }

    extension<TSource>(ValueTask<ValiMapResult<TSource>> sourceTask)
    {
        public async ValueTask<ValiMapResult<TSource>> Must(Func<TSource, bool> predicate) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped when predicate(mapped.Value) => mapped,
                Mapped<TSource> => new Failed(),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TSource>> Must(Func<TSource, Task<bool>> predicate) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value)
                    ? mapped
                    : new Failed(),
                Failed failed => failed,
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TSource>> Must(Func<TSource, ValueTask<bool>> predicate) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value)
                    ? mapped
                    : new Failed(),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, CancellationToken, Task<bool>> predicate,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value, cancellationToken)
                    ? mapped
                    : new Failed(),
                Failed failed => failed,
            };

        [OverloadResolutionPriority(1)]
        public async ValueTask<ValiMapResult<TSource>> Must(
            Func<TSource, CancellationToken, ValueTask<bool>> predicate,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await predicate(mapped.Value, cancellationToken)
                    ? mapped
                    : new Failed(),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(Func<TSource, ValueTask<ValiMapResult<TResult>>> mapper) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await mapper(mapped.Value),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            Func<TSource, CancellationToken, ValueTask<ValiMapResult<TResult>>> mapper,
            CancellationToken cancellationToken
        ) =>
            await sourceTask switch
            {
                Mapped<TSource> mapped => await mapper(mapped.Value, cancellationToken),
                Failed failed => failed,
            };

        public async ValueTask<ValiMapResult<TResult>> ValiMap<TResult>(
            IValiMapper<TSource, TResult> mapper,
            CancellationToken cancellationToken
        ) =>
            await sourceTask.ValiMap(mapper.ValiMap, cancellationToken);
    }
}
