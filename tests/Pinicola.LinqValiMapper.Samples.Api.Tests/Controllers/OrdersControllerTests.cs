using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Tests.Controllers;

[TestFixture]
public class OrdersControllerTests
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
    public async Task Create_ValidOrder_Returns201CreatedWithMappedOrder()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["priority", "fragile"],
            Lines =
            [
                new OrderLineDto { Sku = "SKU-1", Quantity = 2 },
                new OrderLineDto { Sku = "SKU-2", Quantity = 5 },
            ],
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/orders", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().Be(new Uri("/api/orders/1", UriKind.Relative));

        var created = await response.Content.ReadFromJsonAsync<CreateOrder>();
        created.Should().NotBeNull();
        created.Tags.Should().Equal("priority", "fragile");
        created.Lines.Should().Equal(
            new OrderLine { Sku = "SKU-1", Quantity = 2 },
            new OrderLine { Sku = "SKU-2", Quantity = 5 }
        );
    }

    [Test]
    public async Task Create_EmptyTagsWithValidLine_Returns201Created()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = [],
            Lines = [new OrderLineDto { Sku = "SKU-1", Quantity = 1 }],
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/orders", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreateOrder>();
        created.Should().NotBeNull();
        created.Tags.Should().BeEmpty();
        created.Lines.Should().Equal(new OrderLine { Sku = "SKU-1", Quantity = 1 });
    }

    [Test]
    public async Task Create_NullCollections_Returns400ValidationProblemForTagsAndLines()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = null!,
            Lines = null!,
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/orders", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("Tags")
            .WhoseValue.Should().Equal("Value cannot be null.");
        problem.Errors.Should().ContainKey("Lines")
            .WhoseValue.Should().Equal("Value cannot be null.");
    }

    [Test]
    public async Task Create_EmptyLines_Returns400ValidationProblemForLines()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["ok"],
            Lines = [],
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/orders", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("Lines")
            .WhoseValue.Should().Equal("Value cannot be empty.");
    }

    [Test]
    public async Task Create_InvalidElementsAcrossTagsAndLines_Returns400WithIndexedErrorPaths()
    {
        // Arrange
        var dto = new CreateOrderDto
        {
            Tags = ["valid", "", null!],
            Lines =
            [
                new OrderLineDto { Sku = "SKU-1", Quantity = 2 },
                new OrderLineDto { Sku = "", Quantity = 0 },
                null!,
            ],
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/orders", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKey("Tags[1]")
            .WhoseValue.Should().Equal("Value cannot be empty.");
        problem.Errors.Should().ContainKey("Tags[2]")
            .WhoseValue.Should().Equal("Value cannot be null.");
        problem.Errors.Should().ContainKey("Lines[1].Sku")
            .WhoseValue.Should().Equal("Value cannot be empty.");
        problem.Errors.Should().ContainKey("Lines[1].Quantity")
            .WhoseValue.Should().Equal("Value must be positive.");
        problem.Errors.Should().ContainKey("Lines[2]")
            .WhoseValue.Should().Equal("Value cannot be null.");
    }
}
