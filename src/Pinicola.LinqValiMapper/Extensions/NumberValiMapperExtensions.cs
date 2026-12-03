using System.Numerics;
using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class NumberValiMapperExtensions
{
    extension<T>(T value) where T : struct, INumber<T>
    {
        public async ValueTask<ValiMapResult<T>> Positive([CallerArgumentExpression(nameof(value))] string expression = "") =>
            value > T.Zero
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), "Value must be positive.");

        public async ValueTask<ValiMapResult<T>> NonNegative([CallerArgumentExpression(nameof(value))] string expression = "") =>
            value >= T.Zero
                ? new Mapped<T>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), "Value must not be negative.");
    }

    extension<T>(T? value) where T : struct, INumber<T>
    {
        public async ValueTask<ValiMapResult<T>> Positive([CallerArgumentExpression(nameof(value))] string expression = "") =>
            await value.NotNull(expression).Positive();

        public async ValueTask<ValiMapResult<T>> NonNegative([CallerArgumentExpression(nameof(value))] string expression = "") =>
            await value.NotNull(expression).NonNegative();
    }

    extension<T>(ValueTask<ValiMapResult<T>> value) where T : struct, INumber<T>
    {
        public async ValueTask<ValiMapResult<T>> Positive() =>
            await value.Must(static v => v > T.Zero, "Value must be positive.");

        public async ValueTask<ValiMapResult<T>> NonNegative() =>
            await value.Must(static v => v >= T.Zero, "Value must not be negative.");
    }
}
