namespace Pinicola.LinqValiMapper.Samples.Basic.Services;

public interface ICountryService
{
    Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken);
}
