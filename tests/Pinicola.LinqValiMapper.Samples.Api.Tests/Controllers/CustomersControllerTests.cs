using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;
using Pinicola.LinqValiMapper.Samples.Api.Services;

namespace Pinicola.LinqValiMapper.Samples.Api.Tests.Controllers;

[TestFixture]
public class CustomersControllerTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Create_ValidCustomer_Returns201CreatedWithMappedCustomer()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "Alice",
            LastName = "Martin",
            Nickname = "Ali",
            Age = 29,
            Address = new CustomerAddressDto
            {
                Street = "12 Rue de la Paix",
                City = "Paris",
                Country = "France",
                ZipCode = "75002",
            },
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/customers", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().Be(new Uri("/api/customers/Martin", UriKind.Relative));

        var created = await response.Content.ReadFromJsonAsync<CreateCustomer>();
        created.Should().Be(new CreateCustomer
        {
            FirstName = "Alice",
            LastName = "Martin",
            Nickname = "Ali",
            Age = 29,
            Address = new CustomerAddress
            {
                Street = "12 Rue de la Paix",
                City = "Paris",
                Country = CountryCode.France,
                ZipCode = new ZipCode("75002"),
            },
        });
    }

    [Test]
    public async Task Create_MultipleInvalidFields_Returns400ValidationProblemWithAccumulatedErrors()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = null!,
            LastName = "Martin",
            Nickname = null,
            Age = 0,
            Address = new CustomerAddressDto
            {
                Street = "",
                City = "Paris",
                Country = "France",
                ZipCode = "KR-1234",
            },
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/customers", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("FirstName")
            .WhoseValue.Should().Equal("Value cannot be null.");
        problem.Errors.Should().ContainKey("Age")
            .WhoseValue.Should().Equal("Value must be positive.");
        problem.Errors.Should().ContainKey("Address.Street")
            .WhoseValue.Should().Equal("Value cannot be empty.");
        problem.Errors.Should().ContainKey("Address.ZipCode")
            .WhoseValue.Should().Equal("Invalid French zip code.");
    }

    [Test]
    public async Task Create_NullNestedAddress_Returns400ValidationProblemForAddress()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "Viktor",
            LastName = "Navorski",
            Age = 45,
            Address = null!,
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/customers", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("Address")
            .WhoseValue.Should().Equal("Value cannot be null.");
    }

    [Test]
    public async Task Create_WithOverriddenCountryServiceInWebApplicationFactory_RejectsDisallowedCountry()
    {
        // Arrange
        await using var customFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<ICountryService>(new FakeCountryService("Krakozhia")));
            });
        });
        using var customClient = customFactory.CreateClient();

        var dto = new CreateCustomerDto
        {
            FirstName = "Alice",
            LastName = "Martin",
            Age = 29,
            Address = new CustomerAddressDto
            {
                Street = "12 Rue de la Paix",
                City = "Paris",
                Country = "France",
                ZipCode = "75002",
            },
        };

        // Act
        using var response = await customClient.PostAsJsonAsync("/api/customers", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("Address.Country")
            .WhoseValue.Should().Equal("The specified condition was not met.");
        problem.Errors.Should().NotContainKey("Address.ZipCode");
    }

    [Test]
    public async Task Create_MalformedJsonBody_Returns400BadRequest()
    {
        // Arrange
        using var content = new StringContent("{ invalid json", Encoding.UTF8, "application/json");

        // Act
        using var response = await _client.PostAsync("/api/customers", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
