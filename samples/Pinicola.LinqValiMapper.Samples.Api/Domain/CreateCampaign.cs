using System.Collections.Immutable;

namespace Pinicola.LinqValiMapper.Samples.Api.Domain;

public record CampaignCoupon(string Code, int TierLevel);

public record CreateCampaign
{
    public required Guid CampaignId { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string SupportEmail { get; init; }
    public required string ReferenceSlug { get; init; }
    public required string? Description { get; init; }
    public required string? InternalNotes { get; init; }
    public string FallbackLabel { get; init; } = "Standard";
    public string PartnerTagDisplay { get; init; } = "Direct";
    public required TimeSpan? RedemptionWindow { get; init; }
    public required CampaignChannel Channel { get; init; }
    public required string Currency { get; init; }
    public required string ConfirmationToken { get; init; }
    public required string ReservedCode { get; init; }
    public required decimal DiscountRate { get; init; }
    public required decimal MaxBudget { get; init; }
    public required int MinOrderQuantity { get; init; }
    public required int Priority { get; init; }
    public required int SchemaVersion { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required ImmutableList<string> AllowedCountryCodes { get; init; }
    public required ImmutableList<string> FeaturedBannerSlots { get; init; }
    public required ImmutableList<CampaignCoupon> Coupons { get; init; }
}
