using Pinicola.LinqValiMapper.Samples.Api.Domain;

namespace Pinicola.LinqValiMapper.Samples.Api.Dto;

public class CampaignCouponDto
{
    public string Code { get; set; } = null!;
    public int TierLevel { get; set; }
}

public class CreateCampaignDto
{
    public Guid? CampaignId { get; set; }
    public string Code { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string SupportEmail { get; set; } = null!;
    public string ReferenceSlug { get; set; } = null!;
    public string? Description { get; set; }
    public string? InternalNotes { get; set; }
    public string? FallbackLabel { get; set; }
    public string? PartnerTag { get; set; }
    public string? RedemptionWindow { get; set; }
    public CampaignChannel Channel { get; set; }
    public string Currency { get; set; } = null!;
    public string ConfirmationToken { get; set; } = null!;
    public string ReservedCode { get; set; } = null!;
    public decimal DiscountRate { get; set; }
    public decimal MaxBudget { get; set; }
    public int MinOrderQuantity { get; set; }
    public int Priority { get; set; }
    public int SchemaVersion { get; set; }
    public string StartDate { get; set; } = null!;
    public string EndDate { get; set; } = null!;
    public List<string?> AllowedCountryCodes { get; set; } = null!;
    public List<string> FeaturedBannerSlots { get; set; } = null!;
    public List<CampaignCouponDto> Coupons { get; set; } = null!;
}
