using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Samples.Api.Services;

public sealed class FakeCountryService(params ImmutableList<string> validCountries) : ICountryService
{
    private readonly HashSet<string> _validCountries = new(validCountries, StringComparer.OrdinalIgnoreCase);

    public async Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _validCountries.Contains(country);
    }
}
