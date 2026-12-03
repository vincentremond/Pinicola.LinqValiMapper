using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Model;

public record Failed(ImmutableList<ValidationError> Errors)
{
    public Failed(string propertyPath, string errorMessage)
        : this([new ValidationError(propertyPath, errorMessage)])
    {
    }

    internal Failed WithPrefix(string prefix)
    {
        if (string.IsNullOrEmpty(prefix))
        {
            return this;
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
}
