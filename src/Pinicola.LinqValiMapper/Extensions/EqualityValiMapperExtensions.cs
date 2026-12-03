using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class EqualityValiMapperExtensions
{
    extension<T>(T value) where T : struct
    {
        public async ValueTask<ValiMapResult<T>> Equal(
            T expected,
            IEqualityComparer<T>? comparer = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            (comparer ?? EqualityComparer<T>.Default).Equals(value, expected)
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must equal '{expected}'.");

        public async ValueTask<ValiMapResult<T>> NotEqual(
            T unexpected,
            IEqualityComparer<T>? comparer = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            !(comparer ?? EqualityComparer<T>.Default).Equals(value, unexpected)
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must not equal '{unexpected}'.");

        public async ValueTask<ValiMapResult<T>> OneOf(
            IEnumerable<T> allowedValues,
            IEqualityComparer<T>? comparer = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            allowedValues.Contains(value, comparer ?? EqualityComparer<T>.Default)
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must be one of [{string.Join(", ", allowedValues)}].");
    }

    extension<T>(T? value) where T : struct
    {
        public async ValueTask<ValiMapResult<T>> Equal(
            T expected,
            IEqualityComparer<T>? comparer = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Equal(expected, comparer);

        public async ValueTask<ValiMapResult<T>> NotEqual(
            T unexpected,
            IEqualityComparer<T>? comparer = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).NotEqual(unexpected, comparer);

        public async ValueTask<ValiMapResult<T>> OneOf(
            IEnumerable<T> allowedValues,
            IEqualityComparer<T>? comparer = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).OneOf(allowedValues, comparer);
    }

    extension<TSource>(ValueTask<ValiMapResult<TSource>> sourceTask)
    {
        public async ValueTask<ValiMapResult<TSource>> Equal(
            TSource expected,
            IEqualityComparer<TSource>? comparer = null
        ) =>
            await sourceTask.Must(
                v => (comparer ?? EqualityComparer<TSource>.Default).Equals(v, expected),
                $"Value must equal '{expected}'."
            );

        public async ValueTask<ValiMapResult<TSource>> NotEqual(
            TSource unexpected,
            IEqualityComparer<TSource>? comparer = null
        ) =>
            await sourceTask.Must(
                v => !(comparer ?? EqualityComparer<TSource>.Default).Equals(v, unexpected),
                $"Value must not equal '{unexpected}'."
            );

        public async ValueTask<ValiMapResult<TSource>> OneOf(params IEnumerable<TSource> allowedValues)
        {
            var list = allowedValues as IReadOnlyCollection<TSource> ?? allowedValues.ToArray();
            return await sourceTask.Must(
                v => list.Contains(v),
                $"Value must be one of [{string.Join(", ", list)}]."
            );
        }

        public async ValueTask<ValiMapResult<TSource>> OneOf(
            IEnumerable<TSource> allowedValues,
            IEqualityComparer<TSource>? comparer
        )
        {
            var list = allowedValues as IReadOnlyCollection<TSource> ?? allowedValues.ToArray();
            var eq = comparer ?? EqualityComparer<TSource>.Default;
            return await sourceTask.Must(
                v => list.Contains(v, eq),
                $"Value must be one of [{string.Join(", ", list)}]."
            );
        }
    }
}
