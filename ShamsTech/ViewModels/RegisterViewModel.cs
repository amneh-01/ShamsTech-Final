using System.ComponentModel.DataAnnotations;

namespace ShamsTech.ViewModels;

public class RegisterViewModel : IValidatableObject
{
    
    [StringLength(100, MinimumLength = 4, ErrorMessage = "Full name must be between 2 and 100 characters")]
    public string? FullName { get; set; }

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [RegularExpression(
        @"^(07[789][\s-]?\d{3}[\s-]?\d{4}|\+962[\s-]?7[789][\s-]?\d{3}[\s-]?\d{4}|00962[\s-]?7[789][\s-]?\d{3}[\s-]?\d{4}|962[\s-]?7[789][\s-]?\d{3}[\s-]?\d{4})$",
        ErrorMessage = "Enter a valid Jordanian mobile number, e.g. 079 123 4567 or +962 79 123 4567")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*[^A-Za-z0-9\s]).+$",
        ErrorMessage = "Password must contain at least one letter and one symbol")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select your account type")]
    public string Role { get; set; } = "Customer";

    // Customer fields
    public string? Governorate { get; set; }
    public string? Address { get; set; }

    // Company fields
    [StringLength(100, ErrorMessage = "Company name cannot be longer than 100 characters")]
    public string? CompanyName { get; set; }

    [StringLength(50, ErrorMessage = "Registration number cannot be longer than 50 characters")]
    public string? RegistrationNumber { get; set; }
   // public string? Description { get; set; }
    public IFormFile? LicenseFile { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Role == "Customer")
        {
            if (string.IsNullOrWhiteSpace(FullName))
                yield return new ValidationResult("Full name is required", new[] { nameof(FullName) });
            else if (FullName.Trim().Length < 2)
                yield return new ValidationResult("Enter at least 2 characters", new[] { nameof(FullName) });

            if (string.IsNullOrWhiteSpace(Governorate))
                yield return new ValidationResult("Governorate is required", new[] { nameof(Governorate) });
        }
        else if (Role == "EnergyCompany" || Role == "Supplier")
        {
            if (string.IsNullOrWhiteSpace(CompanyName))
                yield return new ValidationResult("Company name is required", new[] { nameof(CompanyName) });
            else if (CompanyName.Trim().Length < 2)
                yield return new ValidationResult("Enter at least 2 characters", new[] { nameof(CompanyName) });

            if (string.IsNullOrWhiteSpace(RegistrationNumber))
                yield return new ValidationResult("Registration number is required", new[] { nameof(RegistrationNumber) });

            if (LicenseFile == null)
                yield return new ValidationResult("Company license is required", new[] { nameof(LicenseFile) });
        }
        else
        {
            yield return new ValidationResult("This account type cannot register here", new[] { nameof(Role) });
        }
    }
}
