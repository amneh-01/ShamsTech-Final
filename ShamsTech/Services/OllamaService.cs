using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace ShamsTech.Services
{
    public class OllamaService
    {
        private readonly HttpClient _httpClient;

        public OllamaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<float[]?> EmbedAsync(string text, CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.PostAsJsonAsync("api/embed",
                new { model = "bge-m3", input = text, keep_alive = "5m" }, cancellationToken);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken: cancellationToken);
            return result?.Embeddings?.FirstOrDefault();
        }

        public async Task<float[][]> EmbedBatchAsync(string[] texts, CancellationToken token)
        {
            using var response = await _httpClient.PostAsJsonAsync("api/embed",
                new { model = "bge-m3", input = texts, keep_alive = "5m" }, token);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken: token);
            return result?.Embeddings ?? Array.Empty<float[]>();
        }
        private class EmbeddingResponse
        {
            public float[][]? Embeddings { get; set; }
        }
        // General AI response
        public async Task<string> GenerateResponseAsync(string prompt)
        {
            var request = new
            {
                model = "gemma3:4b",
                prompt = prompt,
                stream = false,
                keep_alive = "15m",
                options = new
                {
                    temperature = 0,
                    num_predict = 200,
                    num_ctx = 4096
                }
            };

            using var response = await _httpClient.PostAsJsonAsync(
                "api/generate",
                request
            );

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<OllamaResponse>();

            return result?.Response ?? "No response received from AI.";
        }

        // Analyze weather and generate solar maintenance advice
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

            using var response = await _httpClient.PostAsJsonAsync(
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

        // Analyze inverter photo using Ollama Vision
        public async Task<InverterImageResult?> AnalyzeInverterImageAsync(
            IFormFile photo)
        {
            using var memoryStream = new MemoryStream();

            await photo.CopyToAsync(memoryStream);

            string base64Image = Convert.ToBase64String(
                memoryStream.ToArray());

            var prompt = @"
Analyze the uploaded image for ShamsTech.

First, verify whether the image shows a solar inverter.

The image must show enough of the actual inverter
device to identify it as a solar inverter.

A close-up of the error display alone is NOT acceptable.
A screenshot, unrelated object, or blurry image is
NOT acceptable.

Choose exactly one imageStatus:

- Valid: A solar inverter is clearly visible.
- Blurry: The image is too blurry or unclear.
- DisplayOnly: Only the display is visible, without
  enough of the inverter device.
- Unrelated: The image is not related to a solar inverter.
- Uncertain: You cannot confidently identify the device.

Only if imageStatus is Valid:
Extract the visible brand, model and error code.

Do not invent or guess any information.
If a field is unreadable, return Unknown.
An unfamiliar brand or model does not automatically
make the image invalid.

If imageStatus is not Valid, return Unknown
for brand, model and errorCode.

Return ONLY a valid JSON object:
{
    ""imageStatus"": ""Valid"",
    ""brand"": ""Unknown"",
    ""model"": ""Unknown"",
    ""errorCode"": ""Unknown""
}
";

            var request = new
            {
                model = "gemma3:4b",
                prompt = prompt,
                images = new[] { base64Image },
                format = "json",
                stream = false,
                keep_alive = "15m",
                options = new
                {
                    temperature = 0,
                    num_predict = 100,
                    num_ctx = 4096
                }
            };

            using var response = await _httpClient.PostAsJsonAsync(
                "api/generate",
                request
            );

            if (!response.IsSuccessStatusCode)
            {
                string errorBody = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"Ollama Error ({(int)response.StatusCode}): {errorBody}");
            }

            var result = await response.Content
                .ReadFromJsonAsync<OllamaResponse>();

            if (string.IsNullOrWhiteSpace(result?.Response))
                return null;

            return JsonSerializer.Deserialize<InverterImageResult>(
                result.Response,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }

        public class InverterImageResult
        {
            public string ImageStatus { get; set; } = "Uncertain";

            public string? Brand { get; set; } = "Unknown";

            public string? Model { get; set; } = "Unknown";

            public string? ErrorCode { get; set; } = "Unknown";
        }
    }
}


