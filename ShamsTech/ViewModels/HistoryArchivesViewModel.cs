using ShamsTech.Models;

namespace ShamsTech.ViewModels
{
    public class HistoryArchivesViewModel
    {
        public List<ServiceRequest> Requests { get; set; }
            = new();

        public List<UsedListing> Sales { get; set; }
            = new();
    }
}