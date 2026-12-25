
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ShamsTech.Services
{
    public class PayPalService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public PayPalService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string BaseUrl =>
            _configuration["PayPal:BaseUrl"]!;

        // Get Access Token from PayPal
        private async Task<string> GetAccessTokenAsync()
        {
            var clientId = _configuration["PayPal:ClientId"];
            var secret = _configuration["PayPal:ClientSecret"];

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{clientId}:{secret}")
            );

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{BaseUrl}/v1/oauth2/token"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            request.Content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials"
                });

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

            return json.RootElement
                .GetProperty("access_token")
                .GetString()!;
        }

        // Create Payment Order
        public async Task<(string OrderId, string ApprovalUrl)> CreateOrderAsync(
            decimal amount,
            string currency,
            string returnUrl,
            string cancelUrl)
        {
            var token = await GetAccessTokenAsync();

            var orderData = new
            {
                intent = "CAPTURE",

                purchase_units = new[]
                {
                    new
                    {
                        amount = new
                        {
                            currency_code = currency,
                            value = amount.ToString("F2",
                                System.Globalization.CultureInfo.InvariantCulture)
                        }
                    }
                },

                application_context = new
                {
                    return_url = returnUrl,
                    cancel_url = cancelUrl,
                    user_action = "PAY_NOW"
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{BaseUrl}/v2/checkout/orders"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            request.Content = new StringContent(
                JsonSerializer.Serialize(orderData),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

            var orderId = json.RootElement
                .GetProperty("id")
                .GetString()!;

            var approvalUrl = json.RootElement
                .GetProperty("links")
                .EnumerateArray()
                .First(x => x.GetProperty("rel").GetString() == "approve")
                .GetProperty("href")
                .GetString()!;

            return (orderId, approvalUrl);
        }

        // Capture Payment after customer approval

        public async Task<bool> CaptureOrderAndVerifyAsync(
            string orderId,
            decimal expectedAmount,
            string expectedCurrency)
        {
            var token = await GetAccessTokenAsync();

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{BaseUrl}/v2/checkout/orders/{orderId}/capture"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            request.Content = new StringContent(
                "{}",
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
                return false;

            using var json = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

            var root = json.RootElement;

            if (!root.TryGetProperty("status", out var orderStatus) ||
                orderStatus.GetString() != "COMPLETED")
            {
                return false;
            }

            if (!root.TryGetProperty("purchase_units", out var purchaseUnits) ||
                purchaseUnits.GetArrayLength() == 0)
            {
                return false;
            }

            var firstUnit = purchaseUnits[0];

            if (!firstUnit.TryGetProperty("payments", out var payments) ||
                !payments.TryGetProperty("captures", out var captures) ||
                captures.GetArrayLength() == 0)
            {
                return false;
            }

            var capture = captures[0];

            if (!capture.TryGetProperty("status", out var captureStatus) ||
                captureStatus.GetString() != "COMPLETED")
            {
                return false;
            }

            if (!capture.TryGetProperty("amount", out var amount))
                return false;

            var currency = amount.GetProperty("currency_code").GetString();
            var value = amount.GetProperty("value").GetString();

            if (currency != expectedCurrency ||
                !decimal.TryParse(
                    value,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var capturedAmount))
            {
                return false;
            }

            return capturedAmount == expectedAmount;
        }




public async Task<string> CreatePopupOrderAsync(decimal amount, string currency)
        {
            var token = await GetAccessTokenAsync();

            var orderData = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
            new
            {
                amount = new
                {
                    currency_code = currency,
                    value = amount.ToString(
                        "F2",
                        System.Globalization.CultureInfo.InvariantCulture)
                }
            }
        }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{BaseUrl}/v2/checkout/orders");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            request.Content = new StringContent(
                JsonSerializer.Serialize(orderData),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            return json.RootElement.GetProperty("id").GetString()!;
        }



    }
}






