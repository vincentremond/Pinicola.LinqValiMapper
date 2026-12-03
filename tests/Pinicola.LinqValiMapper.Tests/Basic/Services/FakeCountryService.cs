using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Tests.Basic.Services;

internal sealed class FakeCountryService(params ImmutableList<string> validCountries) : ICountryService
{
    private readonly HashSet<string> _validCountries = new(validCountries, StringComparer.OrdinalIgnoreCase);

    public bool IsValidCountry(string country) => _validCountries.Contains(country);
}
