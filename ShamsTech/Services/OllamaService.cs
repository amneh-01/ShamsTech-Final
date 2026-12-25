
using System.Net.Http.Json;
using System.Text.Json;

namespace ShamsTech.Services
{
    public class OllamaService
    {
        private readonly HttpClient _httpClient;

        public OllamaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // General AI response 	للأسئلة العامة للذكاء الاصطناعي
        public async Task<string> GenerateResponseAsync(string prompt)
        {
            var request = new
            {
                model = "qwen2.5:7b",
                prompt = prompt,
                stream = false
            };

            var response = await _httpClient.PostAsJsonAsync(
                "api/generate",
                request
            );

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<OllamaResponse>();

            return result?.Response ?? "No response received from AI.";
        }

        // Analyze weather and generate solar maintenance advice   	لتحليل بيانات الطقس والغبار وإعطاء نصائح الطاقة الشمسية
        public async Task<string> AnalyzeWeatherAsync(object weatherData)
        {
            var weatherJson = JsonSerializer.Serialize(weatherData);

            var prompt = $$"""
You are a professional solar energy and weather analysis assistant.

Analyze the provided weather and air quality data
to estimate how current conditions may affect solar panel performance.

Return the analysis using these sections:

1. Solar Panel Condition:
Describe the expected condition of solar panels based on
weather conditions and air quality.
Mention dust accumulation risk when supported by the data.

2. Expected Energy Production Reduction:
Estimate the expected percentage reduction in solar energy
production compared to ideal clear-sky conditions.

Return a percentage between 0% and 100%.
Explain briefly which weather or air quality factors
contribute to the estimated reduction.

3. Solar Energy Impact:
Explain how temperature, humidity, cloud cover,
and airborne particles may affect solar panel efficiency.

4. Cleaning Recommendation:
Provide a short and practical cleaning recommendation
based on dust levels and weather conditions.

Important rules:
- Use only the provided weather and air quality data.
- Do not claim that the panels are actually dirty or damaged.
- Do not invent weather measurements.
- Do not exaggerate the impact of humidity.
- Consider cloud cover and solar irradiance when available.
- Consider PM10 and PM2.5 when estimating dust-related effects.
- Clearly state that the production reduction is an estimate,
  not a measured value.
- Do not present the estimate as an exact scientific measurement.
- Use simple, professional English.
- Keep each section concise.

Return ONLY valid JSON in this exact format:

{
  "weatherSummary": "Expected solar panel condition",
  "productionReduction": "Estimated production reduction percentage and explanation",
  "solarImpact": "Expected impact on solar energy production",
  "recommendation": "Practical cleaning recommendation"
}

Weather and air quality data:
{{weatherJson}}
""";




            var request = new
            {
                model = "qwen2.5:7b",
                prompt = prompt,
                format = "json",
                stream = false
            };

            var response = await _httpClient.PostAsJsonAsync(
                "api/generate",
                request
            );

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<OllamaResponse>();

            return result?.Response
                ?? throw new Exception("AI did not return a response.");
        }

        private class OllamaResponse
        {
            public string Response { get; set; } = string.Empty;
        }
    }
}
