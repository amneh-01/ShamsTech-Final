using ShamsTech.ViewModels;

namespace ShamsTech.Services
{
    public class RoiCalculatorService
    {
        public RoiCalculatorViewModel CalculateRecommendation(
            RoiCalculatorViewModel model)
        {
            const decimal daysPerMonth = 30m;
            const decimal averageDailySolarProductionPerKWp = 4.5m;
            const decimal panelWattage = 625m;
            const decimal panelArea = 2.70m;
            const decimal installationSpaceFactor = 1.25m;

            // Default installation cost.
            // Future AI integration can provide an updated value.
            const decimal installationCostPerKWp = 600m;

            // 1. Daily Consumption
            decimal dailyConsumption =
                model.AverageMonthlyConsumption / daysPerMonth;

            // 2. Required System Capacity
            decimal requiredSystemKWp =
                dailyConsumption / averageDailySolarProductionPerKWp;

            // 3. Internal Panel Count
            int panelCount = (int)Math.Ceiling(
                requiredSystemKWp * 1000m / panelWattage);

            // 4. Recommended System Capacity
            model.RecommendedSystemKWp =
                panelCount * panelWattage / 1000m;

            // 5. Required Roof Area
            model.RoofAreaNeeded =
                panelCount * panelArea * installationSpaceFactor;

            // 6. Estimated Installation Cost
            model.EstimatedCost =
                model.RecommendedSystemKWp * installationCostPerKWp;

            // 7. Estimated Yearly Savings
            model.YearlySavings =
                model.AverageMonthlyBill * 12m;

            // 8. Payback Period
            model.PaybackPeriod = model.YearlySavings > 0
                ? model.EstimatedCost / model.YearlySavings
                : null;

            return model;
        }
    }
}