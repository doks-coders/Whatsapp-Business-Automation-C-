using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using WhatsappRAG.Shared.Options;

namespace WhatsappRAG.Infrastructure.Services.Llm
{
    public class GroqChatClient : ILlmClient
    {
        private readonly HttpClient _httpClient;
        private readonly GroqSettings _settings;

        public GroqChatClient(HttpClient httpClient, IOptions<GroqSettings> settings)
        {
            _settings = settings.Value;

            _httpClient = httpClient;
            _httpClient.BaseAddress = new Uri("https://api.groq.com/openai/v1/");
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        }

        public async Task<LlmCompletionResult> CompleteAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ToolDefinition>? tools = null,
            CancellationToken cancellationToken = default)
        {
            var payload = new JsonObject
            {
                ["model"] = _settings.Model,
                ["messages"] = BuildMessagesArray(messages),
                // Reasoning models (e.g. openai/gpt-oss-*) can otherwise leak their chain-of-thought
                // into the "content" field instead of just the final answer.
                ["reasoning_format"] = "hidden"
            };

            if (tools is { Count: > 0 })
            {
                payload["tools"] = BuildToolsArray(tools);
            }

            var response = await _httpClient.PostAsJsonAsync("chat/completions", payload, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: cancellationToken);
            var message = responseJson?["choices"]?[0]?["message"];

            var content = message?["content"]?.GetValue<string?>();

            List<ToolCall>? toolCalls = null;
            if (message?["tool_calls"] is JsonArray toolCallsJson)
            {
                toolCalls = toolCallsJson
                    .Where(tc => tc is not null)
                    .Select(tc => new ToolCall(
                        tc!["id"]!.GetValue<string>(),
                        tc["function"]!["name"]!.GetValue<string>(),
                        tc["function"]!["arguments"]!.GetValue<string>()))
                    .ToList();
            }

            return new LlmCompletionResult(content?.Trim(), toolCalls);
        }

        private static JsonArray BuildMessagesArray(IReadOnlyList<ChatMessage> messages)
        {
            var array = new JsonArray();

            foreach (var message in messages)
            {
                var node = new JsonObject { ["role"] = message.Role };

                if (message.Content is not null)
                {
                    node["content"] = message.Content;
                }

                if (message.ToolCallId is not null)
                {
                    node["tool_call_id"] = message.ToolCallId;
                }

                if (message.ToolCalls is { Count: > 0 })
                {
                    var toolCallsArray = new JsonArray();
                    foreach (var toolCall in message.ToolCalls)
                    {
                        toolCallsArray.Add(new JsonObject
                        {
                            ["id"] = toolCall.Id,
                            ["type"] = "function",
                            ["function"] = new JsonObject
                            {
                                ["name"] = toolCall.Name,
                                ["arguments"] = toolCall.ArgumentsJson
                            }
                        });
                    }

                    node["tool_calls"] = toolCallsArray;
                }

                array.Add(node);
            }

            return array;
        }

        private static JsonArray BuildToolsArray(IReadOnlyList<ToolDefinition> tools)
        {
            var array = new JsonArray();

            foreach (var tool in tools)
            {
                array.Add(new JsonObject
                {
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = tool.Name,
                        ["description"] = tool.Description,
                        ["parameters"] = JsonNode.Parse(tool.ParametersSchema.GetRawText())
                    }
                });
            }

            return array;
        }
    }
}
