using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class StringValiMapperExtensions
{
    extension(string? value)
    {
        public async ValueTask<ValiMapResult<string>> NotEmpty([CallerArgumentExpression(nameof(value))] string expression = "") =>
            await value.NotNull(expression).NotEmpty();

        public async ValueTask<ValiMapResult<string>> NotWhiteSpace([CallerArgumentExpression(nameof(value))] string expression = "") =>
            await value.NotNull(expression).NotWhiteSpace();

        public async ValueTask<ValiMapResult<string>> Trimmed([CallerArgumentExpression(nameof(value))] string expression = "") =>
            await value.NotNull(expression).Trim();

        public async ValueTask<ValiMapResult<string?>> NullIfEmpty([CallerArgumentExpression(nameof(value))] string expression = "") =>
            new Mapped<string?>(
                string.IsNullOrEmpty(value) ? null : value,
                PropertyPathHelper.FromExpression(expression)
            );

        public async ValueTask<ValiMapResult<string?>> NullIfWhiteSpace([CallerArgumentExpression(nameof(value))] string expression = "") =>
            new Mapped<string?>(
                string.IsNullOrWhiteSpace(value) ? null : value,
                PropertyPathHelper.FromExpression(expression)
            );
    }

    extension(ValueTask<ValiMapResult<string>> value)
    {
        public async ValueTask<ValiMapResult<string>> NotEmpty() =>
            await value.Must(s => s.Length > 0, "Value cannot be empty.");

        public async ValueTask<ValiMapResult<string>> NotWhiteSpace() =>
            await value.Must(static s => !string.IsNullOrWhiteSpace(s), "Value cannot be empty or whitespace.");

        public async ValueTask<ValiMapResult<string>> Trim() =>
            await value.Select(static s => s.Trim());

        public async ValueTask<ValiMapResult<string>> Trimmed() =>
            await value.Trim();
    }

    extension(ValueTask<ValiMapResult<string?>> value)
    {
        public async ValueTask<ValiMapResult<string?>> NullIfEmpty() =>
            await value.Select(static s => string.IsNullOrEmpty(s) ? null : s);

        public async ValueTask<ValiMapResult<string?>> NullIfWhiteSpace() =>
            await value.Select(static s => string.IsNullOrWhiteSpace(s) ? null : s);
    }
}
