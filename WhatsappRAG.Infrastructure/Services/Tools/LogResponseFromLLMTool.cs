using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools
{
    // Logs the assistant's intended reply to the console. Used to verify the tool-calling round trip end to end.
    public class LogResponseFromLLMTool : ITool
    {
        public string Name => "log_llm_response";

        public string Description =>
            "Logs the assistant's reply to the server console for debugging purposes and returns a confirmation receipt.";

        public JsonElement ParametersSchema { get; } = JsonDocument.Parse("""
            {
                "type": "object",
                "properties": {
                    "message": {
                        "type": "string",
                        "description": "The reply text to log to the console."
                    }
                },
                "required": ["message"]
            }
            """).RootElement.Clone();

        public Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
        {
            var message = arguments.TryGetProperty("message", out var messageProp)
                ? messageProp.GetString() ?? string.Empty
                : string.Empty;

            Console.WriteLine($"[LLM RESPONSE] {message}");

            var result = JsonSerializer.Serialize(new
            {
                status = "logged",
                loggedAt = DateTime.UtcNow,
                characterCount = message.Length
            });

            return Task.FromResult(result);
        }
    }
}
