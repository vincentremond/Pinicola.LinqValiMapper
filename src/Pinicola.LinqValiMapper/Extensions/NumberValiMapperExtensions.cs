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

    extension(decimal value)
    {
        public async ValueTask<ValiMapResult<decimal>> PrecisionScale(
            int precision,
            int scale,
            bool ignoreTrailingZeros = false,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            ValidatePrecisionScaleArguments(precision, scale);
            return HasValidPrecisionScale(value, precision, scale, ignoreTrailingZeros)
                ? new Mapped<decimal>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(
                    PropertyPathHelper.FromExpression(expression),
                    $"Value must not be more than {precision} digits in total, with allowance for {scale} decimals."
                );
        }
    }

    extension(decimal? value)
    {
        public async ValueTask<ValiMapResult<decimal>> PrecisionScale(
            int precision,
            int scale,
            bool ignoreTrailingZeros = false,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        )
        {
            ValidatePrecisionScaleArguments(precision, scale);
            return await value.NotNull(expression).PrecisionScale(precision, scale, ignoreTrailingZeros);
        }
    }

    extension(ValueTask<ValiMapResult<decimal>> value)
    {
        public async ValueTask<ValiMapResult<decimal>> PrecisionScale(
            int precision,
            int scale,
            bool ignoreTrailingZeros = false
        )
        {
            ValidatePrecisionScaleArguments(precision, scale);
            return await value.Must(
                v => HasValidPrecisionScale(v, precision, scale, ignoreTrailingZeros),
                $"Value must not be more than {precision} digits in total, with allowance for {scale} decimals."
            );
        }
    }

    private static void ValidatePrecisionScaleArguments(int precision, int scale)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(precision);
        ArgumentOutOfRangeException.ThrowIfNegative(scale);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(scale, precision);
    }

    private static bool HasValidPrecisionScale(decimal value, int maxPrecision, int maxScale, bool ignoreTrailingZeros)
    {
        Span<int> bits = stackalloc int[4];
        decimal.GetBits(value, bits);
        var mantissa = new UInt128((uint)bits[2], ((ulong)(uint)bits[1] << 32) | (uint)bits[0]);
        var actualScale = value.Scale;

        if (ignoreTrailingZeros)
        {
            while (actualScale > 0 && mantissa % 10 == 0)
            {
                mantissa /= 10;
                actualScale--;
            }
        }

        var actualPrecision = 0;
        while (mantissa > 0)
        {
            actualPrecision++;
            mantissa /= 10;
        }

        var actualIntegerDigits = actualPrecision - actualScale;
        var maxIntegerDigits = maxPrecision - maxScale;
        return actualScale <= maxScale && actualIntegerDigits <= maxIntegerDigits;
    }
}
