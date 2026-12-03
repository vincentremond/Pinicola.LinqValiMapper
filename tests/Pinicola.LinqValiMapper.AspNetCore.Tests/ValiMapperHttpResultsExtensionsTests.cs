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
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.AspNetCore.Tests;

[TestFixture]
public class ValiMapperHttpResultsExtensionsTests
{
    public sealed class ShippingAddressDto
    {
        public string ZipCode { get; set; } = null!;
    }

    public sealed class CreateShipmentDto
    {
        public string Recipient { get; set; } = null!;
        public int WeightGrams { get; set; }
        public ShippingAddressDto Address { get; set; } = null!;
    }

    public sealed record ShippingAddress(string ZipCode);

    public sealed record CreateShipment(string Recipient, int WeightGrams, ShippingAddress Address);

    private sealed class CreateShipmentValiMapper : IValiMapper<CreateShipmentDto, CreateShipment>
    {
        public ValueTask<ValiMapResult<CreateShipment>> ValiMap(
            CreateShipmentDto dto,
            CancellationToken cancellationToken
        ) =>
            from recipient in dto.Recipient.NotEmpty()
            from weight in dto.WeightGrams.Positive()
            from address in dto.Address.ValiMap(a =>
                from zipCode in a.ZipCode.NotEmpty().HasLength(5)
                select new ShippingAddress(zipCode)
            )
            select new CreateShipment(recipient, weight, address);
    }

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
        builder.Services.AddScoped<IValiMapper<CreateShipmentDto, CreateShipment>, CreateShipmentValiMapper>();

        await using var app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPost(
            "/shipments",
            (
                CreateShipmentDto dto,
                IValiMapper<CreateShipmentDto, CreateShipment> mapper,
                CancellationToken ct
            ) =>
                mapper.ValiMap(dto, ct).ToResult(shipment =>
                    TypedResults.Created($"/shipments/{shipment.Recipient}", shipment)
                )
        );

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses.Single();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        // Act 1: Valid request
        using var validResponse = await client.PostAsJsonAsync(
            "/shipments",
            new CreateShipmentDto
            {
                Recipient = "Jean",
                WeightGrams = 500,
                Address = new ShippingAddressDto { ZipCode = "75008" },
            }
        );
        var validBody = await validResponse.Content.ReadAsStringAsync();

        // Act 2: Invalid request
        using var invalidResponse = await client.PostAsJsonAsync(
            "/shipments",
            new CreateShipmentDto
            {
                Recipient = "",
                WeightGrams = -3,
                Address = new ShippingAddressDto { ZipCode = "bad" },
            }
        );
        var invalidBody = await invalidResponse.Content.ReadAsStringAsync();

        await app.StopAsync();

        // Assert
        validResponse.StatusCode.Should().Be(HttpStatusCode.Created, validBody);
        validBody.Should().Contain("\"recipient\":\"Jean\"");

        invalidResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var doc = JsonDocument.Parse(invalidBody);
        var errors = doc.RootElement.GetProperty("errors");
        errors.TryGetProperty("Recipient", out _).Should().BeTrue();
        errors.TryGetProperty("WeightGrams", out _).Should().BeTrue();
        errors.TryGetProperty("Address.ZipCode", out _).Should().BeTrue();
    }
}
