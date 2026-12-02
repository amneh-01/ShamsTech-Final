namespace ShamsTech.Models;
public class UsedListingImage
{
    public int Id { get; set; }
    public int ListingId { get; set; }
    public string ImagePath { get; set; } = null!;
    public UsedListing Listing { get; set; } = null!;
}