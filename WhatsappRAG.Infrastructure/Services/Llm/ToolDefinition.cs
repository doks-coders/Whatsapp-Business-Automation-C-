using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Llm
{
    public record ToolDefinition(string Name, string Description, JsonElement ParametersSchema);
}
