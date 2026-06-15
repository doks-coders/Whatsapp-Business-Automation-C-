namespace WhatsappRAG.Infrastructure.Services.Llm
{
    public interface ILlmClient
    {
        Task<LlmCompletionResult> CompleteAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ToolDefinition>? tools = null,
            CancellationToken cancellationToken = default);
    }
}
