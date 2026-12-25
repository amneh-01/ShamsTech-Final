using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace ShamsTech.ViewModels;

public class RequestSolarViewModel : IValidatableObject
{
    private static readonly HashSet<string> AllowedGovernorates = new(StringComparer.OrdinalIgnoreCase)
    {
        "Amman", "Irbid", "Zarqa", "Balqa", "Madaba", "Karak",
        "Tafilah", "Ma'an", "Aqaba", "Jerash", "Ajloun", "Mafraq"
    };

    // Service Type
    [Required(ErrorMessage = "Please select a service.")]
    public string ServiceType { get; set; } = "solar";

    // Common Information
    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(
        @"^(07[789]\d{7}|\+9627[789]\d{7})$",
        ErrorMessage = "Please enter a valid Jordanian phone number (e.g. 0791234567)."
    )]
    public string PhoneNumber { get; set; } = "";

    // Governorates - validated conditionally for the selected service
    public string? SolarGovernorate { get; set; }
    public string? MaintenanceGovernorate { get; set; }
    public string? CleaningGovernorate { get; set; }
    public string? OtherGovernorate { get; set; }

    // Solar Installation
    public string? AdditionalNotes { get; set; }
    public string? SystemType { get; set; }
    public string? RoofType { get; set; }
    public List<IFormFile> SanadBills { get; set; } = new();

    // Maintenance
    public string? FaultDescription { get; set; }
    public List<IFormFile> MaintenancePhotos { get; set; } = new();
    public DateTime? PreferredDate { get; set; }

    // Cleaning
    [Range(1, 10000, ErrorMessage = "Number of panels must be greater than zero.")]
    public int? NumberOfPanels { get; set; }

    [Range(typeof(decimal), "50", "1000",
        ErrorMessage = "Panel capacity must be between 50 and 1000 watts.")]
    public decimal? PanelCapacity { get; set; }

    public string? CleaningNotes { get; set; }

    // Other Service
    public string? OtherCategory { get; set; }
    public string? OtherDescription { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var service = ServiceType?.Trim().ToLowerInvariant();

        if (service is not ("solar" or "maintenance" or "cleaning" or "other"))
        {
            yield return new ValidationResult(
                "Please select a valid service.",
                new[] { nameof(ServiceType) });
            yield break;
        }

        string? governorate = service switch
        {
            "solar" => SolarGovernorate,
            "maintenance" => MaintenanceGovernorate,
            "cleaning" => CleaningGovernorate,
            "other" => OtherGovernorate,
            _ => null
        };

        string governorateProperty = service switch
        {
            "solar" => nameof(SolarGovernorate),
            "maintenance" => nameof(MaintenanceGovernorate),
            "cleaning" => nameof(CleaningGovernorate),
            _ => nameof(OtherGovernorate)
        };

        if (string.IsNullOrWhiteSpace(governorate))
        {
            yield return new ValidationResult(
                "Please select your governorate.",
                new[] { governorateProperty });
        }
        else if (!AllowedGovernorates.Contains(governorate.Trim()))
        {
            yield return new ValidationResult(
                "Please select a valid Jordanian governorate.",
                new[] { governorateProperty });
        }

        if (service == "solar")
        {
            var allowedSystemTypes = new[]
            {
                "On-Grid System", "Off-Grid (Batteries)", "Hybrid System"
            };

            if (string.IsNullOrWhiteSpace(SystemType) ||
                !allowedSystemTypes.Contains(SystemType))
            {
                yield return new ValidationResult(
                    "Please select a valid system type.",
                    new[] { nameof(SystemType) });
            }

            var allowedRoofTypes = new[]
            {
                "Private Property (Flat Concrete Roof Ready)",
                "Private Villa (Tiled / Pergola Roof)",
                "Apartment Building (Shared Roof with Written Consent)",
                "Commercial / Industrial Rooftop (Metal Sheet / Concrete)",
                "Agricultural Farm (Ground-Mount Space Available)"
            };

            if (string.IsNullOrWhiteSpace(RoofType) ||
                !allowedRoofTypes.Contains(RoofType))
            {
                yield return new ValidationResult(
                    "Please select a valid roof and property type.",
                    new[] { nameof(RoofType) });
            }

            foreach (var error in ValidateFiles(
                SanadBills, new[] { ".jpg", ".jpeg", ".png", ".pdf" }, nameof(SanadBills),
                "Please upload at least one electricity bill."))
            {
                yield return error;
            }
        }

        if (service == "maintenance")
        {
            if (string.IsNullOrWhiteSpace(FaultDescription))
            {
                yield return new ValidationResult(
                    "Please describe the maintenance problem.",
                    new[] { nameof(FaultDescription) });
            }

            foreach (var error in ValidateFiles(
                MaintenancePhotos, new[] { ".jpg", ".jpeg", ".png" }, nameof(MaintenancePhotos),
                "Please upload at least one maintenance photo."))
            {
                yield return error;
            }

            if (PreferredDate.HasValue && PreferredDate.Value.Date < DateTime.Today)
            {
                yield return new ValidationResult(
                    "Preferred inspection date cannot be in the past.",
                    new[] { nameof(PreferredDate) });
            }
        }

        if (service == "cleaning")
        {
            if (!NumberOfPanels.HasValue || NumberOfPanels.Value <= 0)
            {
                yield return new ValidationResult(
                    "Please enter a valid number of panels.",
                    new[] { nameof(NumberOfPanels) });
            }

            if (!PanelCapacity.HasValue || PanelCapacity.Value < 50 || PanelCapacity.Value > 1000)
            {
                yield return new ValidationResult(
                    "Please enter a panel capacity between 50 and 1000 watts.",
                    new[] { nameof(PanelCapacity) });
            }
        }

        if (service == "other")
        {
            var allowedCategories = new[]
            {
                "Inverter Internet Connection / Monitoring Setup",
                "System Price Estimate",
                "System Capacity Upgrade",
                "Other"
            };

            if (string.IsNullOrWhiteSpace(OtherCategory) ||
                !allowedCategories.Contains(OtherCategory))
            {
                yield return new ValidationResult(
                    "Please select a valid service category.",
                    new[] { nameof(OtherCategory) });
            }

            if (string.IsNullOrWhiteSpace(OtherDescription))
            {
                yield return new ValidationResult(
                    "Please describe your request.",
                    new[] { nameof(OtherDescription) });
            }
        }
    }

    private static IEnumerable<ValidationResult> ValidateFiles(
        List<IFormFile>? files,
        string[] allowedExtensions,
        string propertyName,
        string requiredMessage)
    {
        if (files == null || files.Count == 0 || files.All(file => file == null || file.Length == 0))
        {
            yield return new ValidationResult(requiredMessage, new[] { propertyName });
            yield break;
        }

        foreach (var file in files.Where(file => file != null && file.Length > 0))
        {
            if (file.Length > 5 * 1024 * 1024)
            {
                yield return new ValidationResult(
                    "Each uploaded file must be 5 MB or smaller.",
                    new[] { propertyName });
                continue;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                yield return new ValidationResult(
                    "One or more files have an unsupported format.",
                    new[] { propertyName });
            }
        }
    }
}
