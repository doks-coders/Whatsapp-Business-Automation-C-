using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WhatsappRAG.Domain.Entities;
using WhatsappRAG.Infrastructure.Data;
using WhatsappRAG.Infrastructure.Services;
using WhatsappRAG.Shared.Options;

namespace WhatsappRAG.API.Controllers
{
    [ApiController]
    [Route("webhook")]
    public class WebhookController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly WhatsAppSettings _settings;
        private readonly RagOrchestrationService _ragOrchestrationService;
        private readonly ILogger<WebhookController> _logger;

        public WebhookController(
            AppDbContext db,
            IOptions<WhatsAppSettings> settings,
            RagOrchestrationService ragOrchestrationService,
            ILogger<WebhookController> logger)
        {
            _db = db;
            _settings = settings.Value;
            _ragOrchestrationService = ragOrchestrationService;
            _logger = logger;
        }

        // Handles Meta's webhook verification handshake.
        [HttpGet]
        public IActionResult Verify(
            [FromQuery(Name = "hub.mode")] string? mode,
            [FromQuery(Name = "hub.verify_token")] string? verifyToken,
            [FromQuery(Name = "hub.challenge")] string? challenge)
        {
            if (mode == "subscribe" && !string.IsNullOrEmpty(challenge) && verifyToken == _settings.VerifyToken)
            {
                return Content(challenge, "text/plain");
            }

            return Forbid();
        }

        // Receives message/status webhook payloads and stores them.
        [HttpPost]
        public async Task<IActionResult> Receive()
        {
            Request.EnableBuffering();
            using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            Request.Body.Position = 0;

            if (!string.IsNullOrEmpty(_settings.AppSecret) &&
                !IsValidSignature(body, Request.Headers["X-Hub-Signature-256"]))
            {
                _logger.LogWarning("Webhook request had an invalid signature.");
                return Unauthorized();
            }

            _db.Responses.Add(new WebhookResponseEntity
            {
                Payload = body,
                ReceivedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            await ProcessIncomingMessagesAsync(body);

            return Ok();
        }

        // Extracts inbound text messages from the Meta payload and runs them through the RAG pipeline.
        private async Task ProcessIncomingMessagesAsync(string body)
        {
            try
            {
                using var json = JsonDocument.Parse(body);

                if (!json.RootElement.TryGetProperty("entry", out var entries))
                {
                    return;
                }

                foreach (var entry in entries.EnumerateArray())
                {
                    if (!entry.TryGetProperty("changes", out var changes))
                    {
                        continue;
                    }

                    foreach (var change in changes.EnumerateArray())
                    {
                        if (!change.TryGetProperty("value", out var value) ||
                            !value.TryGetProperty("messages", out var messages))
                        {
                            continue;
                        }

                        foreach (var message in messages.EnumerateArray())
                        {
                            if (!message.TryGetProperty("type", out var typeProp) || typeProp.GetString() != "text")
                            {
                                continue;
                            }

                            if (!message.TryGetProperty("from", out var fromProp) ||
                                !message.TryGetProperty("text", out var textProp) ||
                                !textProp.TryGetProperty("body", out var bodyProp))
                            {
                                continue;
                            }

                            var from = fromProp.GetString();
                            var text = bodyProp.GetString();

                            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(text))
                            {
                                continue;
                            }

                            await _ragOrchestrationService.HandleIncomingMessageAsync(from, text);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process incoming webhook message.");
            }
        }

        // Displays stored webhook payloads in a simple HTML table.
        [HttpGet("responses")]
        public async Task<ContentResult> ViewResponses()
        {
            var responses = await _db.Responses
                .OrderByDescending(r => r.ReceivedAt)
                .ToListAsync();

            var rows = new StringBuilder();
            foreach (var response in responses)
            {
                rows.Append("<tr><td>")
                    .Append(response.Id)
                    .Append("</td><td>")
                    .Append(WebUtility.HtmlEncode(response.ReceivedAt.ToString("yyyy-MM-dd HH:mm:ss") + " UTC"))
                    .Append("</td><td><pre>")
                    .Append(WebUtility.HtmlEncode(response.Payload))
                    .Append("</pre></td></tr>");
            }

            var html = $$"""
                <!DOCTYPE html>
                <html>
                <head>
                    <title>Webhook Responses</title>
                    <style>
                        body { font-family: sans-serif; margin: 2rem; }
                        table { border-collapse: collapse; width: 100%; }
                        th, td { border: 1px solid #ccc; padding: 0.5rem; text-align: left; vertical-align: top; }
                        th { background: #f4f4f4; }
                        pre { white-space: pre-wrap; word-break: break-all; margin: 0; }
                    </style>
                </head>
                <body>
                    <h1>Webhook Responses</h1>
                    <table>
                        <thead>
                            <tr><th>Id</th><th>Received At</th><th>Payload</th></tr>
                        </thead>
                        <tbody>
                            {{rows}}
                        </tbody>
                    </table>
                </body>
                </html>
                """;

            return Content(html, "text/html");
        }

        private bool IsValidSignature(string payload, string? signatureHeader)
        {
            if (string.IsNullOrEmpty(signatureHeader) || !signatureHeader.StartsWith("sha256=", StringComparison.Ordinal))
            {
                return false;
            }

            var receivedHash = signatureHeader["sha256=".Length..];

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_settings.AppSecret));
            var computedHash = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(receivedHash),
                Encoding.UTF8.GetBytes(computedHash));
        }
    }
}
