using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Model;

public record Failed(ImmutableList<ValidationError> Errors)
{
    internal object? PartialValue { get; init; }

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
        new(Errors.AddRange(other.Errors));

    public virtual bool Equals(Failed? other) =>
        other is not null && EqualityComparer<ImmutableList<ValidationError>>.Default.Equals(Errors, other.Errors);

    public override int GetHashCode() =>
        EqualityComparer<ImmutableList<ValidationError>>.Default.GetHashCode(Errors);
}
