using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ParsableValiMapperExtensions
{
    extension(string? value)
    {
        public async ValueTask<ValiMapResult<T>> Parse<T>(
            IFormatProvider? provider = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) where T : IParsable<T> =>
            await value.NotNull(expression).Parse<T>(provider);
    }

    extension(ValueTask<ValiMapResult<string>> sourceTask)
    {
        public async ValueTask<ValiMapResult<T>> Parse<T>(IFormatProvider? provider = null)
            where T : IParsable<T> =>
            await sourceTask switch
            {
                Mapped<string> mapped => T.TryParse(mapped.Value, provider, out var parsed) && parsed is not null
                    ? new Mapped<T>(parsed, mapped.PropertyPath)
                    : new Failed(mapped.PropertyPath, $"Value is not a valid {typeof(T).Name}."),
                Failed failed => failed.SealRuleOverride(),
            };
    }
}
