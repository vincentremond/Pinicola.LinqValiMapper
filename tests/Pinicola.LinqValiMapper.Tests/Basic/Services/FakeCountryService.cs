using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Tests.Basic.Services;

internal sealed class FakeCountryService(params ImmutableList<string> validCountries) : ICountryService
{
    private readonly HashSet<string> _validCountries = new(validCountries, StringComparer.OrdinalIgnoreCase);

    public async Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _validCountries.Contains(country);
    }
}
