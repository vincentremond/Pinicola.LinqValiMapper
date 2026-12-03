using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class EnumValiMapperExtensions
{
    extension(string? value)
    {
        public async ValueTask<ValiMapResult<TEnum>> ToEnum<TEnum>(
            bool ignoreCase = false,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where TEnum : struct, Enum =>
            await value.NotNull(expression).ToEnum<TEnum>(ignoreCase);
    }

    extension(ValueTask<ValiMapResult<string>> sourceTask)
    {
        public async ValueTask<ValiMapResult<TEnum>> ToEnum<TEnum>(bool ignoreCase = false)
            where TEnum : struct, Enum =>
            await sourceTask switch
            {
                Mapped<string> mapped => Enum.TryParse<TEnum>(mapped.Value, ignoreCase, out var parsed) && Enum.IsDefined(parsed)
                    ? new Mapped<TEnum>(parsed, mapped.PropertyPath)
                    : new Failed(mapped.PropertyPath, $"Value is not a valid {typeof(TEnum).Name}."),
                Failed failed => failed.SealRuleOverride(),
            };
    }

    extension<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        public async ValueTask<ValiMapResult<TEnum>> IsDefined(
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            Enum.IsDefined(value)
                ? new Mapped<TEnum>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), $"Value is not a valid {typeof(TEnum).Name}.");
    }

    extension<TEnum>(TEnum? value) where TEnum : struct, Enum
    {
        public async ValueTask<ValiMapResult<TEnum>> IsDefined(
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).IsDefined();
    }

    extension<TEnum>(ValueTask<ValiMapResult<TEnum>> value) where TEnum : struct, Enum
    {
        public async ValueTask<ValiMapResult<TEnum>> IsDefined() =>
            await value.Must(Enum.IsDefined, $"Value is not a valid {typeof(TEnum).Name}.");
    }
}
