using Microsoft.AspNetCore.Mvc;
using WhatsappRAG.Infrastructure.Services;

namespace WhatsappRAG.API.Controllers
{
    [ApiController]
    [Route("messages")]
    public class MessagesController : ControllerBase
    {
        private readonly WhatsAppApiClient _client;

        public MessagesController(WhatsAppApiClient client)
        {
            _client = client;
        }

        public record SendMessageRequest(string To, string Text);

        public record SendTemplateRequest(string To, string TemplateName, string LanguageCode);

        [HttpPost("send")]
        public async Task<IActionResult> Send([FromBody] SendMessageRequest request)
        {
            var response = await _client.SendTextMessageAsync(request.To, request.Text);
            var body = await response.Content.ReadAsStringAsync();

            return StatusCode((int)response.StatusCode, body);
        }

        [HttpPost("send-template")]
        public async Task<IActionResult> SendTemplate([FromBody] SendTemplateRequest request)
        {
            var response = await _client.SendTemplateMessageAsync(request.To, request.TemplateName, request.LanguageCode);
            var body = await response.Content.ReadAsStringAsync();

            return StatusCode((int)response.StatusCode, body);
        }
    }
}
