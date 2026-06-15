namespace WhatsappRAG.Infrastructure.Services.Llm
{
    public record LlmCompletionResult(string? Content, IReadOnlyList<ToolCall>? ToolCalls)
    {
        public bool HasToolCalls => ToolCalls is { Count: > 0 };
    }
}
