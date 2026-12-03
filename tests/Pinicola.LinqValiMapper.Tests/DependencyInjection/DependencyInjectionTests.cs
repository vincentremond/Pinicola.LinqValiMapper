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
}
