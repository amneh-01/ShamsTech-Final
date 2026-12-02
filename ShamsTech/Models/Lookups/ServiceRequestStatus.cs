namespace ShamsTech.Models.Lookups
{
    public class ServiceRequestStatus
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();
    }
}
