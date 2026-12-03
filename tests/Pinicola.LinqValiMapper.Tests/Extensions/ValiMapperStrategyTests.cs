using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ValiMapperStrategyTests
{
    public enum TaxRegion
    {
        Eu,
        Us,
        Apac,
    }

    public record TaxId(string Value);

    public class InvoiceDto
    {
        public string TaxNumber { get; set; } = null!;
    }

    private sealed class EuTaxIdStrategy : IValiMapperStrategy<TaxRegion, string, TaxId>
    {
        public bool CanHandle(TaxRegion discriminator) => discriminator == TaxRegion.Eu;

        public ValueTask<ValiMapResult<TaxId>> ValiMap(string source, CancellationToken cancellationToken) =>
            from v in source.MustStartWith("EU-")
            select new TaxId(v);
    }

    private sealed class UsTaxIdStrategy : IValiMapperStrategy<TaxRegion, string, TaxId>
    {
        public bool CanHandle(TaxRegion discriminator) => discriminator == TaxRegion.Us;

        public ValueTask<ValiMapResult<TaxId>> ValiMap(string source, CancellationToken cancellationToken) =>
            from v in source.HasLength(9)
            select new TaxId(v);
    }

    [Test]
    public async Task ValiMapperStrategyResolver_DispatchesMatchingStrategyAndReportsMissingStrategy()
    {
        // Arrange
        var resolver = new ValiMapperStrategyResolver<TaxRegion, string, TaxId>([
            new EuTaxIdStrategy(),
            new UsTaxIdStrategy(),
        ]);
        var euDto = new InvoiceDto { TaxNumber = "EU-123" };
        var badUsDto = new InvoiceDto { TaxNumber = "123" };

        // Act
        var validEu = await euDto.TaxNumber.ValiMap(resolver, TaxRegion.Eu, CancellationToken.None);
        var invalidUs = await badUsDto.TaxNumber.NotEmpty().ValiMap(resolver, TaxRegion.Us, CancellationToken.None);
        var missingApac = await euDto.TaxNumber.ValiMap(resolver, TaxRegion.Apac, CancellationToken.None);

        // Assert
        validEu.Should().BeValid().Which.Should().Be(new TaxId("EU-123"));
        invalidUs.Should().HaveErrorFor("TaxNumber", "Value must be 9 characters long.");
        missingApac.Should().HaveErrorFor("TaxNumber", "No validation strategy registered for 'Apac'.");
    }
}
