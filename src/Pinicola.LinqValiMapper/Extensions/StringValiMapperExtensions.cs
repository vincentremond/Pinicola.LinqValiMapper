using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class StringValiMapperExtensions
{
    extension(string? value)
    {
        public async ValueTask<ValiMapResult<string>> NotEmpty([CallerArgumentExpression(nameof(value))] string expression = "") =>
            await value.NotNull(expression).NotEmpty();
    }

    extension(ValueTask<ValiMapResult<string>> value)
    {
        public async ValueTask<ValiMapResult<string>> NotEmpty() =>
            await value.Must(s => s.Length > 0, "Value cannot be empty.");
    }
}
