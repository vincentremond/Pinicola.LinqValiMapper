namespace Pinicola.LinqValiMapper.Extensions;

internal static class PropertyPathHelper
{
    public static string FromExpression(string expression)
    {
        var span = expression.AsSpan().Trim();

        var arrowIndex = span.IndexOf("=>", StringComparison.Ordinal);
        if (arrowIndex >= 0)
        {
            span = span[(arrowIndex + 2)..].TrimStart();
        }

        var dotIndex = span.IndexOf('.');
        if (dotIndex < 0 || dotIndex + 1 >= span.Length)
        {
            return string.Empty;
        }

        span = span[(dotIndex + 1)..];

        return span.Contains('!')
            ? span.ToString().Replace("!", string.Empty, StringComparison.Ordinal)
            : span.ToString();
    }
}
