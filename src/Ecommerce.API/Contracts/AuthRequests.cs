using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public class RefreshRequest
{
    [Required]
    [System.ComponentModel.Description("Refresh token returned by login or the most recent successful refresh.")]
    public string RefreshToken { get; set; } = "";
}

public sealed record TokenResponse(string TokenType, string AccessToken, int ExpiresIn, string RefreshToken);

public class RegisterRequest
{
    [Required(ErrorMessage = "NameRequired")]
    [StringLength(150, ErrorMessage = "NameLength")]
    [System.ComponentModel.Description("Customer's full name; required, maximum 150 characters.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    [StringLength(256, ErrorMessage = "EmailLength")]
    [System.ComponentModel.Description("Valid, unique email address; required, maximum 256 characters.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "PasswordRequired")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "PasswordLength")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)[\s\S]+$", ErrorMessage = "PasswordComplexity")]
    [System.ComponentModel.Description("Password: 8–128 characters with an uppercase letter, a lowercase letter, and a digit.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "ConfirmationRequired")]
    [Compare(nameof(Password), ErrorMessage = "PasswordMismatch")]
    [System.ComponentModel.Description("Password confirmation; must match password.")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginRequest
{
    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    [System.ComponentModel.Description("Valid email address for the account; required.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "PasswordRequired")]
    [System.ComponentModel.Description("Account password; required.")]
    public string Password { get; set; } = "";
}

public class ForgotPasswordRequest
{
    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    [StringLength(256, ErrorMessage = "EmailLength")]
    [System.ComponentModel.Description("Email of the account; required.")]
    public string Email { get; set; } = "";
}

public class ResetPasswordRequest
{
    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    [StringLength(256, ErrorMessage = "EmailLength")]
    [System.ComponentModel.Description("Email the code was sent to; required.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "ResetCodeRequired")]
    [RegularExpression(@"^\s*\d{6}\s*$", ErrorMessage = "ResetCodeFormat")]
    [System.ComponentModel.Description("The 6-digit code from the email.")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "PasswordRequired")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "PasswordLength")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)[\s\S]+$", ErrorMessage = "PasswordComplexity")]
    [System.ComponentModel.Description("New password: 8–128 characters with an uppercase letter, a lowercase letter, and a digit.")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "ConfirmationRequired")]
    [Compare(nameof(NewPassword), ErrorMessage = "PasswordMismatch")]
    [System.ComponentModel.Description("Confirmation; must match newPassword.")]
    public string ConfirmPassword { get; set; } = "";
}
