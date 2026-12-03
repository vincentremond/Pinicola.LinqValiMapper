using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Model;

public record Failed(ImmutableList<ValidationError> Errors)
{
    internal object? PartialValue { get; init; }

    internal bool CanOverrideLastRule { get; init; } = true;

    public Failed(string propertyPath, string errorMessage, string? errorCode = null)
        : this([new ValidationError(propertyPath, errorMessage, errorCode)])
    {
    }

    public IDictionary<string, string[]> ToDictionary() =>
        Errors
            .GroupBy(static e => e.PropertyPath, StringComparer.Ordinal)
            .ToDictionary(
                static g => g.Key,
                static g => g.Select(static e => e.ErrorMessage).ToArray(),
                StringComparer.Ordinal
            );

    internal Failed SealRuleOverride() =>
        CanOverrideLastRule ? this with { CanOverrideLastRule = false } : this;

    internal Failed OverrideMessage(string errorMessage) =>
        CanOverrideLastRule
            ? this with { Errors = Errors.ConvertAll(e => e with { ErrorMessage = errorMessage }) }
            : this;

    internal Failed OverrideCode(string errorCode) =>
        CanOverrideLastRule
            ? this with { Errors = Errors.ConvertAll(e => e with { ErrorCode = errorCode }) }
            : this;

    internal Failed WithPrefix(string prefix)
    {
        if (string.IsNullOrEmpty(prefix))
        {
            return this with { PartialValue = null };
        }

        return new Failed(
            Errors.ConvertAll(error =>
                error with
                {
                    PropertyPath = string.IsNullOrEmpty(error.PropertyPath)
                        ? prefix
                        : $"{prefix}.{error.PropertyPath}",
                }
            )
        );
    }

    internal Failed Merge(Failed other) =>
        new(Errors.AddRange(other.Errors)) { CanOverrideLastRule = false };

    public virtual bool Equals(Failed? other) =>
        other is not null && Errors.SequenceEqual(other.Errors);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var error in Errors)
        {
            hash.Add(error);
        }

        return hash.ToHashCode();
    }
}
