namespace ShamsTech.Helpers
{
    public static class TrackingStepsHelper
    {
        public static string[] GetTrackingSteps(int requestTypeId)
        {
            return requestTypeId switch
            {
                // Installation
                1 => new[]
                {
                    "Site Inspection",
                    "System Design",
                    "Equipment Installation",
                    "Testing and Handover"
                },

                // Maintenance
                2 => new[]
                {
                    "System Inspection",
                    "Fault Diagnosis",
                    "Repair and Maintenance",
                    "Final Testing"
                },

                // Cleaning
                3 => new[]
                {
                    "Site Preparation",
                    "Solar Panel Cleaning",
                    "System Inspection",
                    "Service Completion"
                },

                // Other
                _ => new[]
                {
                    "Service Preparation",
                    "Service Execution",
                    "Final Review"
                }
            };
        }
    }
}
