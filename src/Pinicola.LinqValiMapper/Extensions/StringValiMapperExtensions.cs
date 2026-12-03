using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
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

        public async ValueTask<ValiMapResult<string>> MinLength(
            int minLength,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).MinLength(minLength);

        public async ValueTask<ValiMapResult<string>> MaxLength(
            int maxLength,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).MaxLength(maxLength);

        public async ValueTask<ValiMapResult<string>> HasLength(
            int exactLength,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Length(exactLength);

        public async ValueTask<ValiMapResult<string>> HasLength(
            int minLength,
            int maxLength,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Length(minLength, maxLength);

        public async ValueTask<ValiMapResult<string>> Matches(
            Regex regex,
            string? errorMessage = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Matches(regex, errorMessage);

        public async ValueTask<ValiMapResult<string>> Matches(
            [StringSyntax(StringSyntaxAttribute.Regex)] string pattern,
            RegexOptions options = RegexOptions.None,
            string? errorMessage = null,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Matches(pattern, options, errorMessage);

        public async ValueTask<ValiMapResult<string>> EmailAddress(
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).EmailAddress();

        public async ValueTask<ValiMapResult<string>> MustStartWith(
            string prefix,
            StringComparison comparison = StringComparison.Ordinal,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).StartsWith(prefix, comparison);

        public async ValueTask<ValiMapResult<string>> MustEndWith(
            string suffix,
            StringComparison comparison = StringComparison.Ordinal,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).EndsWith(suffix, comparison);

        public async ValueTask<ValiMapResult<string>> MustContain(
            string substring,
            StringComparison comparison = StringComparison.Ordinal,
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).Contains(substring, comparison);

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

        public async ValueTask<ValiMapResult<string>> MinLength(int minLength) =>
            await value.Must(s => s.Length >= minLength, $"Value must be at least {minLength} characters long.");

        public async ValueTask<ValiMapResult<string>> MaxLength(int maxLength) =>
            await value.Must(s => s.Length <= maxLength, $"Value must be at most {maxLength} characters long.");

        public async ValueTask<ValiMapResult<string>> Length(int exactLength) =>
            await value.Must(s => s.Length == exactLength, $"Value must be {exactLength} characters long.");

        public async ValueTask<ValiMapResult<string>> Length(int minLength, int maxLength) =>
            await value.Must(
                s => s.Length >= minLength && s.Length <= maxLength,
                $"Value length must be between {minLength} and {maxLength} characters."
            );

        public async ValueTask<ValiMapResult<string>> HasLength(int exactLength) =>
            await value.Length(exactLength);

        public async ValueTask<ValiMapResult<string>> HasLength(int minLength, int maxLength) =>
            await value.Length(minLength, maxLength);

        public async ValueTask<ValiMapResult<string>> Matches(Regex regex, string? errorMessage = null) =>
            await value.Must(regex.IsMatch, errorMessage ?? $"Value must match pattern '{regex}'.");

        public async ValueTask<ValiMapResult<string>> Matches(
            [StringSyntax(StringSyntaxAttribute.Regex)] string pattern,
            RegexOptions options = RegexOptions.None,
            string? errorMessage = null
        ) =>
            await value.Must(s => Regex.IsMatch(s, pattern, options), errorMessage ?? $"Value must match pattern '{pattern}'.");

        public async ValueTask<ValiMapResult<string>> EmailAddress() =>
            await value.Must(IsValidEmail, "Value is not a valid email address.");

        public async ValueTask<ValiMapResult<string>> StartsWith(
            string prefix,
            StringComparison comparison = StringComparison.Ordinal
        ) =>
            await value.Must(s => s.StartsWith(prefix, comparison), $"Value must start with '{prefix}'.");

        public async ValueTask<ValiMapResult<string>> MustStartWith(
            string prefix,
            StringComparison comparison = StringComparison.Ordinal
        ) =>
            await value.StartsWith(prefix, comparison);

        public async ValueTask<ValiMapResult<string>> EndsWith(
            string suffix,
            StringComparison comparison = StringComparison.Ordinal
        ) =>
            await value.Must(s => s.EndsWith(suffix, comparison), $"Value must end with '{suffix}'.");

        public async ValueTask<ValiMapResult<string>> MustEndWith(
            string suffix,
            StringComparison comparison = StringComparison.Ordinal
        ) =>
            await value.EndsWith(suffix, comparison);

        public async ValueTask<ValiMapResult<string>> Contains(
            string substring,
            StringComparison comparison = StringComparison.Ordinal
        ) =>
            await value.Must(s => s.Contains(substring, comparison), $"Value must contain '{substring}'.");

        public async ValueTask<ValiMapResult<string>> MustContain(
            string substring,
            StringComparison comparison = StringComparison.Ordinal
        ) =>
            await value.Contains(substring, comparison);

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

    private static bool IsValidEmail(string value)
    {
        var index = value.IndexOf('@');
        return index > 0
            && index != value.Length - 1
            && index == value.LastIndexOf('@');
    }
}
