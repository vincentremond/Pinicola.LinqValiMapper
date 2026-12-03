using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Pinicola.LinqValiMapper.Samples.Basic;
using Pinicola.LinqValiMapper.Samples.Basic.Domain;
using Pinicola.LinqValiMapper.Samples.Basic.Dto;
using Pinicola.LinqValiMapper.Samples.Basic.Services;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.DependencyInjection;

[TestFixture]
public class DependencyInjectionTests
{
    [Test]
    public async Task AddValiMappersFromAssemblyContaining_RegistersMappersStrategiesAndResolver()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<ICountryService>(new FakeCountryService("France", "Krakozhia"));
        services.AddValiMappersFromAssemblyContaining<CreateCustomerValiMapper>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var mapper = scope.ServiceProvider.GetRequiredService<IValiMapper<CreateCustomerDto, CreateCustomer>>();
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 30,
            Address = new CustomerAddressDto
            {
                Street = "10 Rue de Rivoli",
                City = "Paris",
                Country = "France",
                ZipCode = "75001",
            },
        };

        // Act
        var actual = await mapper.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var customer);
        customer.Address.Country.Should().Be(CountryCode.France);
        customer.Address.ZipCode.Should().Be(new ZipCode("75001"));
    }

    [Test]
    public async Task ValiMapperDispatcher_DispatchesBothDirectAndStrategyMappers()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<ICountryService>(new FakeCountryService("France", "Krakozhia"));
        services.AddValiMappersFromAssemblyContaining<CreateCustomerValiMapper>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IValiMapperDispatcher>();

        var dto = new CreateCustomerDto
        {
            FirstName = "Jane",
            LastName = "Doe",
            Age = 28,
            Address = new CustomerAddressDto
            {
                Street = "1 Main St",
                City = "Capital",
                Country = "Krakozhia",
                ZipCode = "KR-9876",
            },
        };

        // Act
        var customerResult = await dispatcher.ValiMap<CreateCustomerDto, CreateCustomer>(dto, CancellationToken.None);
        var zipResult = await dispatcher.ValiMap<CountryCode, string, ZipCode>(CountryCode.France, "75008", CancellationToken.None);
        var nullResult = await dispatcher.ValiMap<CreateCustomerDto, CreateCustomer>(null!, CancellationToken.None);

        // Assert
        customerResult.Should().BeValid(out var customer);
        customer.FirstName.Should().Be("Jane");

        zipResult.Should().BeValid(out var zip);
        zip.Should().Be(new ZipCode("75008"));

        nullResult.Should().BeFailed(out var failed);
        failed.Errors.Should().HaveCount(1);
    }
}
