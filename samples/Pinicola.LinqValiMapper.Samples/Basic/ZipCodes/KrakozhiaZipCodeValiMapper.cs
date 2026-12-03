using System.Text.RegularExpressions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Basic.Domain;

namespace Pinicola.LinqValiMapper.Samples.Basic.ZipCodes;

public partial class KrakozhiaZipCodeValiMapper : IValiMapperStrategy<CountryCode, string, ZipCode>
{
    public bool CanHandle(CountryCode country) => country == CountryCode.Krakozhia;

    public ValueTask<ValiMapResult<ZipCode>> ValiMap(string source, CancellationToken cancellationToken) =>
        from zipCode in source.NotEmpty().Must(KrakozhiaZipRegex().IsMatch, "Invalid Krakozhia zip code.")
        select new ZipCode(zipCode);

    [GeneratedRegex(@"^KR-\d{4}$")]
    private static partial Regex KrakozhiaZipRegex();
}
