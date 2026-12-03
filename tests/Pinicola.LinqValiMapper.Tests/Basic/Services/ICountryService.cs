namespace Pinicola.LinqValiMapper.Tests.Basic.Services;

public interface ICountryService
{
    Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken);
}
