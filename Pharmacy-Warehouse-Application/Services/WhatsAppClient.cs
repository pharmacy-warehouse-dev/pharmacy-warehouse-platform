using Microsoft.Extensions.Options;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.Interfaces.whatsappclient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    public class WhatsAppClient
        : IWhatsAppClient
    {
        private readonly HttpClient _httpClient;
        private readonly WhatsAppOptions _options;

        public WhatsAppClient(
            HttpClient httpClient,
            IOptions<WhatsAppOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public Task SendWarehouseDisconnectedAsync(string phoneNumber, string message, CancellationToken cancellationToken = default) => SendTemplateMessageAsync(phoneNumber, message, _options.DisconnectTemplateName, cancellationToken);

        public Task SendPharmacyAccountStatusAsync(string phoneNumber, string message, CancellationToken cancellationToken = default) => SendTemplateMessageAsync(phoneNumber, message, _options.PharmacyAccountStatusTemplateName, cancellationToken);

        public Task SendWarehouseAccountStatusAsync(string phoneNumber, string message, CancellationToken cancellationToken = default) => SendTemplateMessageAsync(phoneNumber, message, _options.WarehouseAccountStatusTemplateName, cancellationToken);

        private async Task SendTemplateMessageAsync(string phoneNumber, string message, string templateName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                throw new InvalidOperationException("WhatsApp recipient phone is missing.");

            if (string.IsNullOrWhiteSpace(_options.PhoneNumberId))
                throw new InvalidOperationException("WhatsApp PhoneNumberId is not configured.");

            if (string.IsNullOrWhiteSpace(_options.AccessToken))
                throw new InvalidOperationException("WhatsApp AccessToken is not configured.");

            if (string.IsNullOrWhiteSpace(templateName))
                throw new InvalidOperationException("WhatsApp template name is not configured.");

            var url = $"{_options.BaseUrl.TrimEnd('/')}/{_options.ApiVersion}/{_options.PhoneNumberId}/messages";
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.AccessToken);

            var payload = new
            {
                messaging_product = "whatsapp",
                to = NormalizePhoneNumber(phoneNumber),
                type = "template",
                template = new
                {
                    name = templateName,
                    language = new { code = _options.LanguageCode },
                    components = new[]
                    {
                        new
                        {
                            type = "body",
                            parameters = new[] { new { type = "text", text = message } }
                        }
                    }
                }
            };

            using var response = await _httpClient.PostAsJsonAsync(url, payload, cancellationToken);
            if (response.IsSuccessStatusCode)
                return;

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"WhatsApp API failed. StatusCode: {(int)response.StatusCode}. Response: {responseBody}");
        }

        private static string NormalizePhoneNumber(
            string phoneNumber)
        {

            return phoneNumber
                .Trim()
                .Replace("+", string.Empty)
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty);
        }
    }
}
