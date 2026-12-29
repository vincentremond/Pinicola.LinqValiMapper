using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.DependencyInjection.Tests;

[TestFixture]
public class DependencyInjectionTests
{
    public enum RegionCode
    {
        Eu,
        Us,
    }

    public record TaxId(string Value);

    public class RegisterMerchantDto
    {
        public string Name { get; set; } = null!;
        public string Region { get; set; } = null!;
        public string TaxId { get; set; } = null!;
    }

    public record RegisterMerchant(string Name, RegionCode Region, TaxId TaxId);

    public interface IRegionGate
    {
        bool IsAllowed(RegionCode region);
    }

    public sealed class AllowAllRegionsGate : IRegionGate
    {
        public bool IsAllowed(RegionCode region) => true;
    }

    public sealed class EuTaxIdStrategy : IValiMapperStrategy<RegionCode, string, TaxId>
    {
        public bool CanHandle(RegionCode discriminator) => discriminator == RegionCode.Eu;

        public ValueTask<ValiMapResult<TaxId>> ValiMap(string source, CancellationToken cancellationToken) =>
            from value in source.NotEmpty().MustStartWith("EU-")
            select new TaxId(value);
    }

    public sealed class UsTaxIdStrategy : IValiMapperStrategy<RegionCode, string, TaxId>
    {
        public bool CanHandle(RegionCode discriminator) => discriminator == RegionCode.Us;

        public ValueTask<ValiMapResult<TaxId>> ValiMap(string source, CancellationToken cancellationToken) =>
            from value in source.NotEmpty().MustStartWith("US-")
            select new TaxId(value);
    }

    public sealed class RegisterMerchantValiMapper(
        IRegionGate regionGate,
        IValiMapperStrategyResolver<RegionCode, string, TaxId> taxIdResolver
    ) : IValiMapper<RegisterMerchantDto, RegisterMerchant>
    {
        public ValueTask<ValiMapResult<RegisterMerchant>> ValiMap(
            RegisterMerchantDto dto,
            CancellationToken cancellationToken
        ) =>
            from name in dto.Name.NotEmpty()
            from region in dto.Region.ToEnum<RegionCode>().Must(regionGate.IsAllowed)
            from taxId in dto.TaxId.ValiMap(taxIdResolver, region, cancellationToken)
            select new RegisterMerchant(name, region, taxId);
    }

    [Test]
    public async Task AddValiMappersFromAssemblyContaining_RegistersMappersStrategiesAndResolver()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IRegionGate, AllowAllRegionsGate>();
        services.AddValiMappersFromAssemblyContaining<RegisterMerchantValiMapper>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var mapper = scope.ServiceProvider.GetRequiredService<IValiMapper<RegisterMerchantDto, RegisterMerchant>>();
        var dto = new RegisterMerchantDto
        {
            Name = "Acme Corp",
            Region = "Eu",
            TaxId = "EU-12345",
        };

        // Act
        var actual = await mapper.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var merchant);
        merchant.Should().Be(new RegisterMerchant("Acme Corp", RegionCode.Eu, new TaxId("EU-12345")));
    }

    [Test]
    public async Task ValiMapperDispatcher_DispatchesBothDirectAndStrategyMappers()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IRegionGate, AllowAllRegionsGate>();
        services.AddValiMappersFromAssemblyContaining<RegisterMerchantValiMapper>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IValiMapperDispatcher>();

        var dto = new RegisterMerchantDto
        {
            Name = "Globex",
            Region = "Us",
            TaxId = "US-99999",
        };

        // Act
        var merchantResult = await dispatcher.ValiMap<RegisterMerchantDto, RegisterMerchant>(dto, CancellationToken.None);
        var taxIdResult = await dispatcher.ValiMap<RegionCode, string, TaxId>(RegionCode.Eu, "EU-777", CancellationToken.None);
        var nullResult = await dispatcher.ValiMap<RegisterMerchantDto, RegisterMerchant>(null!, CancellationToken.None);

        // Assert
        merchantResult.Should().BeValid(out var merchant);
        merchant.Name.Should().Be("Globex");

        taxIdResult.Should().BeValid(out var taxId);
        taxId.Should().Be(new TaxId("EU-777"));

        nullResult.Should().BeFailed(out var failed);
        failed.Errors.Should().HaveCount(1);
    }

    public readonly record struct Optional<T>(bool HasValue, T? Value)
    {
        public static Optional<T> None => new(false, default);
        public static Optional<T> Some(T value) => new(true, value);
    }

    public sealed class OptionalValiMapper<TIn, TResult>(
        IValiMapper<TIn, TResult> innerMapper
    ) : IValiMapper<TIn?, Optional<TResult>>
        where TIn : class
    {
        public ValueTask<ValiMapResult<Optional<TResult>>> ValiMap(
            TIn? source,
            CancellationToken cancellationToken
        ) =>
            source is null
                ? ValiMapResult.Mapped(Optional<TResult>.None)
                : from mapped in innerMapper.ValiMap(source, cancellationToken)
                  select Optional<TResult>.Some(mapped);
    }

    [Test]
    public async Task AddValiMapperWrapper_RegistersClosedWrappersForRegisteredMappers()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IRegionGate, AllowAllRegionsGate>();
        services.AddValiMappersFromAssemblyContaining<RegisterMerchantValiMapper>();
        services.AddValiMapperWrapper(typeof(OptionalValiMapper<,>));

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var optionalMapper = scope.ServiceProvider
            .GetRequiredService<IValiMapper<RegisterMerchantDto?, Optional<RegisterMerchant>>>();

        // Act
        var nullResult = await optionalMapper.ValiMap(null, CancellationToken.None);
        var validResult = await optionalMapper.ValiMap(
            new RegisterMerchantDto { Name = "Acme", Region = "Eu", TaxId = "EU-1" },
            CancellationToken.None
        );

        // Assert
        nullResult.Should().BeValid().Which.Should().Be(Optional<RegisterMerchant>.None);
        validResult.Should().BeValid().Which.Should().Be(
            Optional<RegisterMerchant>.Some(new RegisterMerchant("Acme", RegionCode.Eu, new TaxId("EU-1")))
        );
    }

    [Test]
    public void AddValiMapperWrapper_WithNonOpenGenericType_ThrowsArgumentException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddValiMapperWrapper(typeof(RegisterMerchantValiMapper));

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
