
document.addEventListener("DOMContentLoaded", () => {

    const calculator = document.getElementById("roiCalculator");

    if (!calculator) return;

    // Inputs
    const billSlider = document.getElementById("in-bill");
    const consumptionSlider = document.getElementById("in-consumption");

    // Input labels
    const billValue = document.getElementById("v-bill");
    const consumptionValue = document.getElementById("v-consumption");

    // Output elements
    const systemOutput = document.getElementById("o-kw");
    const areaOutput = document.getElementById("o-area");
    const costOutput = document.getElementById("o-cost");
    const savingsOutput = document.getElementById("o-save");
    const paybackOutput = document.getElementById("o-pay");

    // Backend URL
    const calculateUrl = calculator.dataset.calculateUrl;
    const bars = document.querySelectorAll("#bars i");

    // Anti-forgery token
    const token = document.querySelector(
        '#roi-token-form input[name="__RequestVerificationToken"]'
    )?.value;

    let latestRequestId = 0;

    function updateLabels() {

        billValue.textContent =
            `${Number(billSlider.value).toLocaleString()} JD`;

        consumptionValue.textContent =
            `${Number(consumptionSlider.value).toLocaleString()} kWh`;
    }

    async function calculateROI() {

        const requestId = ++latestRequestId;

        // Always read the current slider values
        const bill = Number(billSlider.value);
        const consumption = Number(consumptionSlider.value);

        try {

            const response = await fetch(calculateUrl, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": token
                },
                body: JSON.stringify({
                    averageMonthlyBill: bill,
                    averageMonthlyConsumption: consumption
                })
            });

            if (!response.ok) {
                throw new Error(`Server error: ${response.status}`);
            }

            const data = await response.json();

            // Ignore outdated responses
            if (requestId !== latestRequestId) return;

            if (!data.success) {
                throw new Error(data.message || "Calculation failed.");
            }

            // Update the five results
            systemOutput.textContent =
                `${Number(data.recommendedSystemKWp).toFixed(2)} kWp`;

            areaOutput.textContent =
                `${Number(data.roofAreaNeeded).toFixed(2)} m²`;

            costOutput.textContent =
                `${Number(data.estimatedCost).toLocaleString()} JD`;

            savingsOutput.textContent =
                `${Number(data.yearlySavings).toLocaleString()} JD`;

            paybackOutput.textContent =
                data.paybackPeriod == null
                    ? "N/A"
                    : `${Number(data.paybackPeriod).toFixed(4)} Years`;

            // Update decorative bars
            bars.forEach((bar, index) => {

                const seed =
                    bill * 0.13 +
                    consumption * 0.017 +
                    index * 2.4;

                const variation = Math.abs(
                    Math.sin(seed) * Math.cos(seed * 0.7)
                );

                const height = 15 + variation * 85;

                bar.style.height = `${height}%`;

                bar.classList.toggle("neg", variation < 0.25);
            });

        }
        catch (error) {

            if (requestId === latestRequestId) {
                console.error("ROI Calculator Error:", error);
            }
        }
    }

    function handleSliderChange() {

        // Update displayed input values immediately
        updateLabels();

        // Calculate using the latest slider values
        calculateROI();
    }

    // Update labels and results while dragging
    billSlider.addEventListener("input", handleSliderChange);
    consumptionSlider.addEventListener("input", handleSliderChange);

    // Initial calculation
    updateLabels();
    calculateROI();

});
