
using Ecomm_proj2.Utility;
using Ecomm_proj2.Utility.Payment_Settings;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Ecomm_proj2.Utility.Payment
{
    public class PayPalPayment
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly PayPalSettings _payPalSettings;

        public PayPalPayment(
            IHttpClientFactory httpClientFactory,
            IOptions<PayPalSettings> payPalOptions)
        {
            _httpClientFactory = httpClientFactory;
            _payPalSettings = payPalOptions.Value;
        }

        // Get PayPal Access Token
        private async Task<string> GetAccessToken()
        {
            var httpClient = _httpClientFactory.CreateClient();

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(
                    $"{_payPalSettings.ClientId}:{_payPalSettings.ClientSecret}"));

            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            var requestData = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    { "grant_type", "client_credentials" }
                });

            var response = await httpClient.PostAsync(
                $"{_payPalSettings.BaseUrl}/v1/oauth2/token",
                requestData);

            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(responseContent);

            return document.RootElement
                .GetProperty("access_token").GetString()
                ?? throw new InvalidOperationException("PayPal access token was not returned.");
        }

        // Create PayPal Order
        public async Task<string> CreateOrder(int orderId, double amount)
        {
            var accessToken = await GetAccessToken();

            var httpClient = _httpClientFactory.CreateClient();

            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var orderData = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new
                    {
                        reference_id = orderId.ToString(),
                        custom_id = orderId.ToString(),
                        amount = new
                        {
                            currency_code = "USD",
                            value = amount.ToString(
                                "F2",
                                System.Globalization.CultureInfo.InvariantCulture)
                        }
                    }
                }
            };

            var json = JsonSerializer.Serialize(orderData);

            var content = new StringContent(
                json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(
                $"{_payPalSettings.BaseUrl}/v2/checkout/orders",
                content);

            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(responseContent);

            return document.RootElement.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("PayPal order ID was not returned.");
        }

        // Get PayPal Order Details
        public async Task<string> GetOrderDetails(string paypalOrderId)
        {
            var accessToken = await GetAccessToken();

            var httpClient = _httpClientFactory.CreateClient();

            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await httpClient.GetAsync(
                $"{_payPalSettings.BaseUrl}/v2/checkout/orders/{Uri.EscapeDataString(paypalOrderId)}");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }

        // Capture PayPal Order
        public async Task<string> CaptureOrder(string paypalOrderId)
        {
            var accessToken = await GetAccessToken();

            var httpClient = _httpClientFactory.CreateClient();

            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var content = new StringContent(
                "{}", Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(
                $"{_payPalSettings.BaseUrl}/v2/checkout/orders/{Uri.EscapeDataString(paypalOrderId)}/capture",
                content);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }
    }
}
