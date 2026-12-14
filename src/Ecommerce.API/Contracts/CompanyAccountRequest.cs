using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class CompanyAccountRequest
{
    [Required(ErrorMessage = "NameRequired")]
    [StringLength(150, ErrorMessage = "NameLength")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    [StringLength(256, ErrorMessage = "EmailLength")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "PasswordRequired")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "PasswordLength")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)[\s\S]+$", ErrorMessage = "PasswordComplexity")]
    public string Password { get; set; } = "";
    [Required(ErrorMessage = "ConfirmationRequired")]
    [Compare(nameof(Password), ErrorMessage = "PasswordMismatch")]
    public string ConfirmPassword { get; set; } = "";
}
