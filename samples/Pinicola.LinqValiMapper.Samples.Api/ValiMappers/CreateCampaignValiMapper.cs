using System.Globalization;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.ValiMappers;

public class CampaignCouponValiMapper : IValiMapper<CampaignCouponDto, CampaignCoupon>
{
    public ValueTask<ValiMapResult<CampaignCoupon>> ValiMap(
        CampaignCouponDto dto,
        CancellationToken cancellationToken
    ) =>
        from code in dto.Code.Trimmed().NotEmpty()
        from tierLevel in dto.TierLevel.OneOf([1, 2, 3])
        select new CampaignCoupon(code, tierLevel);
}

public class CreateCampaignValiMapper(
    IValiMapper<CampaignCouponDto, CampaignCoupon> couponMapper
) : IValiMapper<CreateCampaignDto, CreateCampaign>
{
    public ValueTask<ValiMapResult<CreateCampaign>> ValiMap(
        CreateCampaignDto dto,
        CancellationToken cancellationToken
    ) =>
        from campaignId in dto.CampaignId.NotEmpty()
        from code in dto.Code.Trimmed().MustStartWith("PROMO-").MustEndWith("-2026").MustContain("-VIP-").HasLength(15, 30)
        from title in dto.Title.NotNull().Trim().NotWhiteSpace().MinLength(5).MaxLength(80)
        from supportEmail in dto.SupportEmail.Trimmed().EmailAddress().EndsWith("@pinicola.example", StringComparison.OrdinalIgnoreCase)
        from referenceSlug in dto.ReferenceSlug.Trimmed().StartsWith("cmp-").Contains("-").Length(8).Matches(@"^cmp-[a-z0-9]{4}$")
        from description in dto.Description.NullIfWhiteSpace()
        from internalNotes in dto.InternalNotes.NullIfEmpty()
        from fallbackLabel in dto.FallbackLabel.MayBeNull(l => l.Trimmed().NotEmpty()).DefaultIfNull("Standard")
        from partnerTagDisplay in dto.PartnerTag.MayBeNull(t => t.Trimmed().NotEmpty()).Match(t => $"Partner:{t}", "Direct")
        from redemptionWindow in dto.RedemptionWindow.MayBeNull(w => w.Trimmed().Parse<TimeSpan>(CultureInfo.InvariantCulture))
        from channel in dto.Channel.IsDefined()
        from currency in dto.Currency.Trimmed().HasLength(3).OneOf(["EUR", "USD"], StringComparer.OrdinalIgnoreCase).WithCode("UNSUPPORTED_CURRENCY")
        from confirmationToken in dto.ConfirmationToken.Equal("LAUNCH").WithMessage("Confirmation token must equal 'LAUNCH'.")
        from reservedCode in dto.ReservedCode.NotEqual("PROMO-RESERVED")
        from discountRate in dto.DiscountRate.ExclusiveBetween(0m, 1m).PrecisionScale(4, 3, ignoreTrailingZeros: true)
        from maxBudget in dto.MaxBudget.GreaterThan(100m).LessThanOrEqualTo(100_000m)
        from minOrderQuantity in dto.MinOrderQuantity.NonNegative().LessThan(100)
        from priority in dto.Priority.Between(1, 10).NotEqual(6)
        from schemaVersion in dto.SchemaVersion.Equal(1)
        from dates in (
            from startDate in dto.StartDate.Parse<DateOnly>(CultureInfo.InvariantCulture).GreaterThanOrEqualTo(new DateOnly(2026, 1, 1))
            from endDate in dto.EndDate.Parse<DateOnly>(CultureInfo.InvariantCulture)
            where endDate >= startDate
            select (StartDate: startDate, EndDate: endDate)
        ).WithMessage("EndDate must be on or after StartDate.")
        from allowedCountryCodes in dto.AllowedCountryCodes.ValiMapEach().MinCount(1).MaxCount(5).Unique(StringComparer.OrdinalIgnoreCase)
        from featuredBannerSlots in dto.FeaturedBannerSlots.HasCount(2).ValiMapEach(slot => slot.NotWhiteSpace()).Count(2)
        from coupons in dto.Coupons.HasCount(1, 10).ValiMapEach(couponMapper, cancellationToken).UniqueBy(c => c.Code, StringComparer.OrdinalIgnoreCase)
        select new CreateCampaign
        {
            CampaignId = campaignId,
            Code = code,
            Title = title,
            SupportEmail = supportEmail,
            ReferenceSlug = referenceSlug,
            Description = description,
            InternalNotes = internalNotes,
            FallbackLabel = fallbackLabel,
            PartnerTagDisplay = partnerTagDisplay,
            RedemptionWindow = redemptionWindow,
            Channel = channel,
            Currency = currency,
            ConfirmationToken = confirmationToken,
            ReservedCode = reservedCode,
            DiscountRate = discountRate,
            MaxBudget = maxBudget,
            MinOrderQuantity = minOrderQuantity,
            Priority = priority,
            SchemaVersion = schemaVersion,
            StartDate = dates.StartDate,
            EndDate = dates.EndDate,
            AllowedCountryCodes = allowedCountryCodes,
            FeaturedBannerSlots = featuredBannerSlots,
            Coupons = coupons,
        };
}
