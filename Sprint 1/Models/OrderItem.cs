using System.ComponentModel.DataAnnotations;

namespace SprintOneStore.Models;

public sealed class OrderItem : IValidatableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Range(1, 10000)]
    public int Quantity { get; set; }

    [Range(typeof(decimal), "0.01", "999999999", ParseLimitsInInvariantCulture = true)]
    public decimal UnitPriceAtPurchase { get; set; }

    public decimal LineTotal => Quantity * UnitPriceAtPurchase;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OrderId == Guid.Empty)
            yield return new ValidationResult("An order item must belong to an order.", [nameof(OrderId)]);
        if (ProductId == Guid.Empty)
            yield return new ValidationResult("An order item must reference a product.", [nameof(ProductId)]);
    }
}
