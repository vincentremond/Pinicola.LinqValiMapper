using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ComparableValiMapperExtensions
{
    extension<T>(T value) where T : struct, IComparable<T>
    {
        public async ValueTask<ValiMapResult<T>> GreaterThan(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            !IsNaN(value) && value.CompareTo(other) > 0
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must be greater than {other}.");

        public async ValueTask<ValiMapResult<T>> GreaterThanOrEqualTo(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            !IsNaN(value) && value.CompareTo(other) >= 0
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must be greater than or equal to {other}.");

        public async ValueTask<ValiMapResult<T>> LessThan(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            !IsNaN(value) && value.CompareTo(other) < 0
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must be less than {other}.");

        public async ValueTask<ValiMapResult<T>> LessThanOrEqualTo(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            !IsNaN(value) && value.CompareTo(other) <= 0
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value must be less than or equal to {other}.");
    }

    extension<T>(T? value) where T : struct, IComparable<T>
    {
        public async ValueTask<ValiMapResult<T>> GreaterThan(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).GreaterThan(other);

        public async ValueTask<ValiMapResult<T>> GreaterThanOrEqualTo(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).GreaterThanOrEqualTo(other);

        public async ValueTask<ValiMapResult<T>> LessThan(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).LessThan(other);

        public async ValueTask<ValiMapResult<T>> LessThanOrEqualTo(
            T other,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).LessThanOrEqualTo(other);
    }

    extension<T>(ValueTask<ValiMapResult<T>> value) where T : IComparable<T>
    {
        public async ValueTask<ValiMapResult<T>> GreaterThan(T other) =>
            await value.Must(v => !IsNaN(v) && v.CompareTo(other) > 0, $"Value must be greater than {other}.");

        public async ValueTask<ValiMapResult<T>> GreaterThanOrEqualTo(T other) =>
            await value.Must(v => !IsNaN(v) && v.CompareTo(other) >= 0, $"Value must be greater than or equal to {other}.");

        public async ValueTask<ValiMapResult<T>> LessThan(T other) =>
            await value.Must(v => !IsNaN(v) && v.CompareTo(other) < 0, $"Value must be less than {other}.");

        public async ValueTask<ValiMapResult<T>> LessThanOrEqualTo(T other) =>
            await value.Must(v => !IsNaN(v) && v.CompareTo(other) <= 0, $"Value must be less than or equal to {other}.");
    }

    private static bool IsNaN<T>(T value) =>
        (value is double d && double.IsNaN(d))
        || (value is float f && float.IsNaN(f))
        || (value is Half h && Half.IsNaN(h));
}
