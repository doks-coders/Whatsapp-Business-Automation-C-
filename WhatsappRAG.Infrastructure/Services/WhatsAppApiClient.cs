using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using WhatsappRAG.Shared.Options;

namespace WhatsappRAG.Infrastructure.Services
{
    public class WhatsAppApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly WhatsAppSettings _settings;

        public WhatsAppApiClient(HttpClient httpClient, IOptions<WhatsAppSettings> settings)
        {
            _settings = settings.Value;

            _httpClient = httpClient;
            _httpClient.BaseAddress = new Uri("https://graph.facebook.com/v25.0/");
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _settings.AccessToken);
        }

        public async Task<HttpResponseMessage> SendTextMessageAsync(string to, string text)
        {
            var payload = new
            {
                messaging_product = "whatsapp",
                to,
                type = "text",
                text = new { body = text }
            };

            return await _httpClient.PostAsJsonAsync($"{_settings.PhoneNumberId}/messages", payload);
        }

        public async Task<HttpResponseMessage> SendTemplateMessageAsync(string to, string templateName, string languageCode)
        {
            var payload = new
            {
                messaging_product = "whatsapp",
                to,
                type = "template",
                template = new
                {
                    name = templateName,
                    language = new { code = languageCode }
                }
            };

            return await _httpClient.PostAsJsonAsync($"{_settings.PhoneNumberId}/messages", payload);
        }
    }
}
