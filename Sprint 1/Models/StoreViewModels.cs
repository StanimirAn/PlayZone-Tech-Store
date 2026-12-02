using System.ComponentModel.DataAnnotations;

namespace SprintOneStore.Models;

public sealed class RegisterViewModel
{
    [Required, StringLength(80)] public string DisplayName { get; set; } = "";
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password))] public string ConfirmPassword { get; set; } = "";
}

public sealed class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
}

public sealed class CartViewModel
{
    public IReadOnlyList<CartLine> Items { get; init; } = [];
    public decimal Subtotal => Items.Sum(i => i.LineTotal);
    public int ItemCount => Items.Sum(i => i.Quantity);
}

public sealed class CheckoutViewModel
{
    [StringLength(32)] public string? PromoCode { get; set; }
}
