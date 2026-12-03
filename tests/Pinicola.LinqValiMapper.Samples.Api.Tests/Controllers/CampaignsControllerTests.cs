using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Tests.Controllers;

[TestFixture]
public class CampaignsControllerTests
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
    public async Task Create_ValidCampaign_NormalizesAndReturns201Created()
    {
        // Arrange
        var campaignId = Guid.NewGuid();
        var dto = CreateValidDto(campaignId);

        // Act
        using var response = await _client.PostAsJsonAsync("/api/campaigns", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().Be(new Uri($"/api/campaigns/{campaignId}", UriKind.Relative));

        var created = await response.Content.ReadFromJsonAsync<CreateCampaign>();
        created.Should().NotBeNull();
        created.CampaignId.Should().Be(campaignId);
        created.Code.Should().Be("PROMO-VIP-SPRING-2026");
        created.Title.Should().Be("Spring VIP Sale");
        created.SupportEmail.Should().Be("vip@pinicola.example");
        created.ReferenceSlug.Should().Be("cmp-ab12");
        created.Description.Should().BeNull();
        created.InternalNotes.Should().BeNull();
        created.RedemptionWindow.Should().Be(TimeSpan.FromHours(2));
        created.Channel.Should().Be(CampaignChannel.Web);
        created.Currency.Should().Be("eur");
        created.DiscountRate.Should().Be(0.2500m);
        created.StartDate.Should().Be(new DateOnly(2026, 6, 1));
        created.EndDate.Should().Be(new DateOnly(2026, 6, 30));
        created.AllowedCountryCodes.Should().Equal("FR", "DE");
        created.FeaturedBannerSlots.Should().Equal("hero-top", "sidebar-1");
        created.Coupons.Should().Equal(
            new CampaignCoupon("SAVE10", 1),
            new CampaignCoupon("SAVE20", 2)
        );
    }

    [Test]
    public async Task Create_ViolatedRulesAcrossAllExtensionCategories_AccumulatesValidationErrors()
    {
        // Arrange
        var dto = new CreateCampaignDto
        {
            CampaignId = Guid.Empty,
            Code = "BAD",
            Title = "   ",
            SupportEmail = "not-an-email",
            ReferenceSlug = "wrong",
            RedemptionWindow = "bad-timespan",
            Channel = (CampaignChannel)999,
            Currency = "GBP",
            ConfirmationToken = "NOPE",
            ReservedCode = "PROMO-RESERVED",
            DiscountRate = 0.12345m,
            MaxBudget = 50m,
            MinOrderQuantity = -1,
            Priority = 6,
            SchemaVersion = 2,
            StartDate = "2026-08-10",
            EndDate = "2026-08-01",
            AllowedCountryCodes = ["FR", "fr"],
            FeaturedBannerSlots = ["only-one"],
            Coupons =
            [
                new CampaignCouponDto { Code = "DUP", TierLevel = 1 },
                new CampaignCouponDto { Code = "dup", TierLevel = 2 },
            ],
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/campaigns", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem.Errors.Should().ContainKeys(
            "CampaignId",
            "Code",
            "Title",
            "SupportEmail",
            "ReferenceSlug",
            "RedemptionWindow",
            "Channel",
            "Currency",
            "ConfirmationToken",
            "ReservedCode",
            "DiscountRate",
            "MaxBudget",
            "MinOrderQuantity",
            "Priority",
            "SchemaVersion",
            "",
            "AllowedCountryCodes[1]",
            "FeaturedBannerSlots",
            "Coupons[1].Code"
        );
        problem.Errors["ConfirmationToken"].Should().Equal("Confirmation token must equal 'LAUNCH'.");
        problem.Errors[""].Should().Equal("EndDate must be on or after StartDate.");
    }

    private static CreateCampaignDto CreateValidDto(Guid campaignId) =>
        new()
        {
            CampaignId = campaignId,
            Code = "  PROMO-VIP-SPRING-2026  ",
            Title = "  Spring VIP Sale  ",
            SupportEmail = "  vip@pinicola.example  ",
            ReferenceSlug = "  cmp-ab12  ",
            Description = "   ",
            InternalNotes = "",
            RedemptionWindow = "  02:00:00  ",
            Channel = CampaignChannel.Web,
            Currency = " eur ",
            ConfirmationToken = "LAUNCH",
            ReservedCode = "PROMO-PUBLIC",
            DiscountRate = 0.2500m,
            MaxBudget = 50_000m,
            MinOrderQuantity = 0,
            Priority = 5,
            SchemaVersion = 1,
            StartDate = "2026-06-01",
            EndDate = "2026-06-30",
            AllowedCountryCodes = ["FR", "DE"],
            FeaturedBannerSlots = ["hero-top", "sidebar-1"],
            Coupons =
            [
                new CampaignCouponDto { Code = " SAVE10 ", TierLevel = 1 },
                new CampaignCouponDto { Code = " SAVE20 ", TierLevel = 2 },
            ],
        };
}
