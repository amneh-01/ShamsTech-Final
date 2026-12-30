using System.ComponentModel.DataAnnotations;

namespace ShamsTech.ViewModels
{
    public class RoiCalculatorViewModel
    {
        [Required]
        [Range(typeof(decimal), "0.01", "1000000")]
        public decimal AverageMonthlyBill { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "10000000")]
        public decimal AverageMonthlyConsumption { get; set; }

       
        public decimal RecommendedSystemKWp { get; set; }

        public decimal RoofAreaNeeded { get; set; }

        public decimal EstimatedCost { get; set; }

        public decimal YearlySavings { get; set; }

        public decimal? PaybackPeriod { get; set; }
    }
}