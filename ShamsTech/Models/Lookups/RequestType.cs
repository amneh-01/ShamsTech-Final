namespace ShamsTech.Models.Lookups
{
    public class RequestType
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();

        public ICollection<AIDiagnosticSession> DiagnosticSessions { get; set; } = new List<AIDiagnosticSession>();
    }
}
