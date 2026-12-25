
using Microsoft.AspNetCore.Http;
using ShamsTech.Models;
using System.ComponentModel.DataAnnotations;

namespace ShamsTech.ViewModels
{
    public class CreateUsedListingViewModel
    {
        [Required(ErrorMessage = "Equipment name is required.")]
        public string ItemName { get; set; } = null!;

        [Required(ErrorMessage = "Please select a governorate.")]
        public string Governorate { get; set; } = null!;

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(
    @"^(07[789]\d{7}|\+9627[789]\d{7}|009627[789]\d{7})$",
    ErrorMessage = "Enter a valid Jordanian mobile number."
)]
        public string ContactPhone { get; set; } = null!;

        [Range(0.01, 1000000, ErrorMessage = "Price must be greater than zero.")]
        public decimal Price { get; set; }

        [Range(1, 3, ErrorMessage = "Please select a condition.")]
        public int ItemConditionId { get; set; }

        [Required(ErrorMessage = "Please select usage period.")]
        public string? UsagePeriod { get; set; }

        public string? Description { get; set; }

        [Required(ErrorMessage = "Please select warranty status.")]
        public bool? HasWarranty { get; set; }

        public List<IFormFile> Photos { get; set; } = new();

        public IEnumerable<UsedListing> Listings { get; set; }
    = new List<UsedListing>();


        public IEnumerable<UsedListing> LatestMarketplaceListings { get; set; }
    = new List<UsedListing>();
    }
}
