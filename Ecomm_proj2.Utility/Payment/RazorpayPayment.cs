
using Ecomm_proj2.Utility.Payment_Settings;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Ecomm_proj2.Utility.Payment
{
    public class RazorpayPayment
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly RazorpaySettings _razorpaySettings;

        public string KeyId => _razorpaySettings.KeyId;
        public RazorpayPayment(
            IHttpClientFactory httpClientFactory,
            IOptions<RazorpaySettings> razorpayOptions)
        {
            _httpClientFactory = httpClientFactory;
            _razorpaySettings = razorpayOptions.Value;
        }

        public async Task<string> CreateOrder(int orderId, double orderTotal)
        {
            var keyId = _razorpaySettings.KeyId;
            var keySecret = _razorpaySettings.KeySecret;

            if (string.IsNullOrWhiteSpace(keyId) ||
                string.IsNullOrWhiteSpace(keySecret))
                throw new InvalidOperationException(
                    "Razorpay API credentials are missing.");

            var amount = decimal.Round(
                Convert.ToDecimal(orderTotal), 2,
                MidpointRounding.AwayFromZero);

            // Razorpay expects the amount in the smallest currency unit.
            var amountInPaise = decimal.ToInt64(amount * 100);

            if (amountInPaise <= 0)
                throw new InvalidOperationException(
                    "Order amount must be greater than zero.");

            var orderData = new
            {
                amount = amountInPaise,
                currency = "INR",
                receipt = $"order_{orderId}_{DateTime.UtcNow.Ticks}",
                notes = new
                {
                    local_order_id = orderId.ToString()
                }
            };

            var httpClient = _httpClientFactory.CreateClient();

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{keyId}:{keySecret}"));

            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            var json = JsonSerializer.Serialize(orderData);
            var content = new StringContent(
                json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(
                "https://api.razorpay.com/v1/orders", content);

            var responseContent =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(
                    $"Razorpay order creation failed: {responseContent}");

            using var document = JsonDocument.Parse(responseContent);

            return document.RootElement
                .GetProperty("id").GetString()
                ?? throw new InvalidOperationException(
                    "Razorpay order ID was not returned.");
        }

        public async Task<string> GetPaymentDetails(string paymentId)
        {
            var httpClient = _httpClientFactory.CreateClient();

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(
                    $"{_razorpaySettings.KeyId}:{_razorpaySettings.KeySecret}"));

            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            var response = await httpClient.GetAsync(
                $"https://api.razorpay.com/v1/payments/{Uri.EscapeDataString(paymentId)}");

            var responseContent =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(
                    $"Unable to retrieve Razorpay payment: {responseContent}");

            return responseContent;
        }

        public bool VerifySignature(
            string razorpayOrderId,
            string razorpayPaymentId,
            string razorpaySignature)
        {
            var keySecret = _razorpaySettings.KeySecret;

            if (string.IsNullOrWhiteSpace(keySecret) ||
                string.IsNullOrWhiteSpace(razorpayOrderId) ||
                string.IsNullOrWhiteSpace(razorpayPaymentId) ||
                string.IsNullOrWhiteSpace(razorpaySignature))
                return false;

            var payload = $"{razorpayOrderId}|{razorpayPaymentId}";

            var keyBytes = Encoding.UTF8.GetBytes(keySecret);
            var payloadBytes = Encoding.UTF8.GetBytes(payload);

            using var hmac = new HMACSHA256(keyBytes);

            var hash = hmac.ComputeHash(payloadBytes);
            var generatedSignature =
                Convert.ToHexString(hash).ToLowerInvariant();

            try
            {
                var expectedBytes =
                    Convert.FromHexString(generatedSignature);

                var suppliedBytes =
                    Convert.FromHexString(razorpaySignature);

                return expectedBytes.Length == suppliedBytes.Length &&
                    CryptographicOperations.FixedTimeEquals(
                        expectedBytes, suppliedBytes);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
