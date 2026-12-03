using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pinicola.LinqValiMapper.DependencyInjection;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Basic;
using Pinicola.LinqValiMapper.Samples.Basic.Domain;
using Pinicola.LinqValiMapper.Samples.Basic.Dto;
using Pinicola.LinqValiMapper.Samples.Basic.Services;

namespace Pinicola.LinqValiMapper.AspNetCore.Tests;

[TestFixture]
public class ValiMapperHttpResultsExtensionsTests
{
    [Test]
    public void FailedToValidationProblem_ReturnsRfcProblemDetailsWithGroupedErrors()
    {
        // Arrange
        var failed = new Failed(
        [
            new ValidationError("Lines[0].Sku", "Value cannot be empty."),
            new ValidationError("Lines[1].Quantity", "Value must be positive."),
            new ValidationError("Lines[1].Quantity", "Minimum quantity is 1."),
        ]);

        // Act
        var problem = failed.ToValidationProblem(
            detail: "Order validation failed.",
            instance: "/orders"
        );

        // Assert
        problem.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Detail.Should().Be("Order validation failed.");
        problem.ProblemDetails.Instance.Should().Be("/orders");
        problem.ProblemDetails.Errors.Should().ContainKey("Lines[0].Sku")
            .WhoseValue.Should().Equal("Value cannot be empty.");
        problem.ProblemDetails.Errors.Should().ContainKey("Lines[1].Quantity")
            .WhoseValue.Should().Equal("Value must be positive.", "Minimum quantity is 1.");
    }

    [Test]
    public async Task ValueTaskToResult_SyncAndAsyncCallbacks_ReturnExpectedTypedResults()
    {
        // Arrange
        static ValueTask<ValiMapResult<string>> OkAsync() => new(new Mapped<string>("valid"));
        static ValueTask<ValiMapResult<string>> FailAsync() => new(new Failed("Name", "Required."));

        // Act
        var syncSuccess = await OkAsync().ToResult(v => TypedResults.Ok(v));
        var valueTaskSuccess = await OkAsync().ToResult(async v =>
        {
            await ValueTask.CompletedTask;
            return TypedResults.Created($"/items/{v}", v);
        });
        var taskSuccess = await OkAsync().ToResult(v => Task.FromResult(TypedResults.Ok(v)));
        var failure = await FailAsync().ToResult(v => TypedResults.Ok(v));

        // Assert
        syncSuccess.Result.Should().BeOfType<Ok<string>>().Which.Value.Should().Be("valid");
        valueTaskSuccess.Result.Should().BeOfType<Created<string>>().Which.Location.Should().Be("/items/valid");
        taskSuccess.Result.Should().BeOfType<Ok<string>>().Which.Value.Should().Be("valid");
        failure.Result.Should().BeOfType<ValidationProblem>()
            .Which.ProblemDetails.Errors.Should().ContainKey("Name");
    }

    [Test]
    public async Task MinimalApiMapPost_EndToEndOverHttp_Returns201Or400ValidationProblem()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<ICountryService>(new FakeCountryService("France", "Krakozhia"));
        builder.Services.AddValiMappersFromAssemblyContaining<CreateCustomerValiMapper>();

        await using var app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPost(
            "/customers",
            (
                CreateCustomerDto dto,
                IValiMapper<CreateCustomerDto, CreateCustomer> mapper,
                CancellationToken ct
            ) =>
                mapper.ValiMap(dto, ct).ToResult(customer =>
                    TypedResults.Created($"/customers/{customer.LastName}", customer)
                )
        );

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses.Single();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        // Act 1: Valid request
        using var validResponse = await client.PostAsJsonAsync(
            "/customers",
            new CreateCustomerDto
            {
                FirstName = "Jean",
                LastName = "Dupont",
                Age = 40,
                Address = new CustomerAddressDto
                {
                    Street = "1 Avenue des Champs-Elysees",
                    City = "Paris",
                    ZipCode = "75008",
                    Country = "France",
                },
            }
        );
        var validBody = await validResponse.Content.ReadAsStringAsync();

        // Act 2: Invalid request
        using var invalidResponse = await client.PostAsJsonAsync(
            "/customers",
            new CreateCustomerDto
            {
                FirstName = "",
                LastName = "Dupont",
                Age = -3,
                Address = new CustomerAddressDto
                {
                    Street = "1 Avenue des Champs-Elysees",
                    City = "Paris",
                    ZipCode = "bad",
                    Country = "France",
                },
            }
        );
        var invalidBody = await invalidResponse.Content.ReadAsStringAsync();

        await app.StopAsync();

        // Assert
        validResponse.StatusCode.Should().Be(HttpStatusCode.Created, validBody);
        validBody.Should().Contain("\"firstName\":\"Jean\"");

        invalidResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var doc = JsonDocument.Parse(invalidBody);
        var errors = doc.RootElement.GetProperty("errors");
        errors.TryGetProperty("FirstName", out _).Should().BeTrue();
        errors.TryGetProperty("Age", out _).Should().BeTrue();
        errors.TryGetProperty("Address.ZipCode", out _).Should().BeTrue();
    }
}
