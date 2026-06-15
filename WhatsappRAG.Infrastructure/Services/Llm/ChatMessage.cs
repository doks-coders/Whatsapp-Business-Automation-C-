namespace WhatsappRAG.Infrastructure.Services.Llm
{
    public record ChatMessage(string Role, string? Content, IReadOnlyList<ToolCall>? ToolCalls = null, string? ToolCallId = null)
    {
        public static ChatMessage System(string content) => new("system", content);

        public static ChatMessage User(string content) => new("user", content);

        public static ChatMessage Assistant(string? content, IReadOnlyList<ToolCall>? toolCalls = null) =>
            new("assistant", content, toolCalls);

        public static ChatMessage Tool(string toolCallId, string content) =>
            new("tool", content, ToolCallId: toolCallId);
    }
}
