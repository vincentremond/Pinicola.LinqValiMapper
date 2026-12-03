using System.Text.RegularExpressions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;

namespace Pinicola.LinqValiMapper.Samples.Api.ValiMappers.ZipCodes;

public partial class KrakozhiaZipCodeValiMapper : IValiMapperStrategy<CountryCode, string, ZipCode>
{
    public bool CanHandle(CountryCode country) => country == CountryCode.Krakozhia;

    public ValueTask<ValiMapResult<ZipCode>> ValiMap(string source, CancellationToken cancellationToken) =>
        from zipCode in source.NotEmpty().Matches(KrakozhiaZipRegex(), "Invalid Krakozhia zip code.")
        select new ZipCode(zipCode);

    [GeneratedRegex(@"^KR-\d{4}$")]
    private static partial Regex KrakozhiaZipRegex();
}
