namespace Pinicola.LinqValiMapper.Samples.Api.Services;

public interface ICountryService
{
    Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken);
}
