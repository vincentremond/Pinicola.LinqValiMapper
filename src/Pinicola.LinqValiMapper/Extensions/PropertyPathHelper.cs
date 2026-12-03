namespace Pinicola.LinqValiMapper.Extensions;

internal static class PropertyPathHelper
{
    public static string FromExpression(string expression)
    {
        var span = expression.AsSpan().Trim();
        var dotIndex = span.IndexOf('.');
        if (dotIndex >= 0 && dotIndex + 1 < span.Length)
        {
            span = span[(dotIndex + 1)..];
        }

        return span.Contains('!')
            ? span.ToString().Replace("!", string.Empty, StringComparison.Ordinal)
            : span.ToString();
    }
}
