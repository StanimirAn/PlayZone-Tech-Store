using System.ComponentModel.DataAnnotations;

namespace SprintOneStore.Models;

public sealed class PromoCode : IValidatableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, StringLength(32, MinimumLength = 4)]
    [RegularExpression("^[A-Z0-9-]+$")]
    public string Code { get; set; } = string.Empty;

    public DiscountType DiscountType { get; set; }

    [Range(typeof(decimal), "0.01", "999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Value { get; set; }

    public decimal? MinimumOrderAmount { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public int? MaxRedemptions { get; set; }
    public int RedeemedCount { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(DiscountType))
            yield return new ValidationResult("Discount type is invalid.", [nameof(DiscountType)]);
        if (DiscountType == DiscountType.Percentage && Value > 100)
            yield return new ValidationResult("A percentage discount cannot exceed 100%.", [nameof(Value)]);
        if (MinimumOrderAmount < 0)
            yield return new ValidationResult("Minimum order amount cannot be negative.", [nameof(MinimumOrderAmount)]);
        if (StartsAt.HasValue && ExpiresAt.HasValue && ExpiresAt <= StartsAt)
            yield return new ValidationResult("Expiry must be later than the start date.", [nameof(ExpiresAt)]);
        if (MaxRedemptions is <= 0 || RedeemedCount < 0 || (MaxRedemptions.HasValue && RedeemedCount > MaxRedemptions))
            yield return new ValidationResult("Redemption counts and limits are invalid.", [nameof(MaxRedemptions), nameof(RedeemedCount)]);
    }
}
