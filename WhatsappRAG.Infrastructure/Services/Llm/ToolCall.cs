namespace WhatsappRAG.Infrastructure.Services.Llm
{
    public record ToolCall(string Id, string Name, string ArgumentsJson);
}
