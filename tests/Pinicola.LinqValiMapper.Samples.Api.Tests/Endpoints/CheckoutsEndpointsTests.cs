using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Tests.Endpoints;

[TestFixture]
public class CheckoutsEndpointsTests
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
    public async Task CreateCheckout_WithValidPolymorphicCardAndSepaPayloads_Returns201Created()
    {
        // Arrange
        var cardCheckoutId = Guid.NewGuid();
        var sepaCheckoutId = Guid.NewGuid();

        var cardDto = new ProcessCheckoutDto
        {
            CheckoutId = cardCheckoutId,
            Amount = 149.90m,
            Payment = new CardPaymentMethodDto
            {
                CardNumber = " 1234567812345678 ",
                ExpiryYear = 2028,
            },
        };

        var sepaDto = new ProcessCheckoutDto
        {
            CheckoutId = sepaCheckoutId,
            Amount = 89.50m,
            Payment = new SepaPaymentMethodDto
            {
                Iban = " FR7630006000011234567890189 ",
            },
        };

        // Act
        using var cardResponse = await _client.PostAsJsonAsync("/api/checkouts", cardDto);
        using var sepaResponse = await _client.PostAsJsonAsync("/api/checkouts/preview", sepaDto);

        // Assert
        cardResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdCard = await cardResponse.Content.ReadFromJsonAsync<ProcessCheckout>();
        createdCard.Should().Be(new ProcessCheckout
        {
            CheckoutId = cardCheckoutId,
            Amount = 149.90m,
            Payment = new CardPaymentMethod("1234567812345678", 2028),
        });

        sepaResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var previewSepa = await sepaResponse.Content.ReadFromJsonAsync<ProcessCheckout>();
        previewSepa.Should().Be(new ProcessCheckout
        {
            CheckoutId = sepaCheckoutId,
            Amount = 89.50m,
            Payment = new SepaPaymentMethod("FR7630006000011234567890189"),
        });
    }

    [Test]
    public async Task PreviewAndCreateCheckout_WhenInvalidOrUnsupportedSubtype_Return400ValidationProblem()
    {
        // Arrange
        var invalidCardDto = new ProcessCheckoutDto
        {
            CheckoutId = Guid.Empty,
            Amount = -10m,
            Payment = new CardPaymentMethodDto
            {
                CardNumber = "short",
                ExpiryYear = 2020,
            },
        };

        var unsupportedDto = new ProcessCheckoutDto
        {
            CheckoutId = Guid.NewGuid(),
            Amount = 25.00m,
            Payment = new UnsupportedCashPaymentMethodDto(),
        };

        // Act
        using var createFailure = await _client.PostAsJsonAsync("/api/checkouts", invalidCardDto);
        using var previewFailure = await _client.PostAsJsonAsync("/api/checkouts/preview", unsupportedDto);

        // Assert
        createFailure.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var createProblem = await createFailure.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        createProblem.Should().NotBeNull();
        createProblem.Errors.Should().ContainKeys(
            "CheckoutId",
            "Amount",
            "Payment.CardNumber",
            "Payment.ExpiryYear"
        );

        previewFailure.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var previewProblem = await previewFailure.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        previewProblem.Should().NotBeNull();
        previewProblem.Detail.Should().Be("Checkout preview validation failed.");
        previewProblem.Errors.Should().ContainKey("Payment")
            .WhoseValue.Should().Equal("Unsupported subtype 'UnsupportedCashPaymentMethodDto'.");
    }
}
