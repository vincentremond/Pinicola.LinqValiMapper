using System.Text.RegularExpressions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Basic.Domain;

namespace Pinicola.LinqValiMapper.Samples.Basic.ZipCodes;

public partial class FranceZipCodeValiMapper : IValiMapperStrategy<CountryCode, string, ZipCode>
{
    public bool CanHandle(CountryCode country) => country == CountryCode.France;

    public ValueTask<ValiMapResult<ZipCode>> ValiMap(string source, CancellationToken cancellationToken) =>
        from zipCode in source.NotEmpty().Must(FranceZipRegex().IsMatch, "Invalid French zip code.")
        select new ZipCode(zipCode);

    [GeneratedRegex(@"^\d{5}$")]
    private static partial Regex FranceZipRegex();
}
