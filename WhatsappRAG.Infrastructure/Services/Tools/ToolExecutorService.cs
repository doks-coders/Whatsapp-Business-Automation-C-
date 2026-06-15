using System.Text.Json;
using WhatsappRAG.Infrastructure.Services.Llm;

namespace WhatsappRAG.Infrastructure.Services.Tools
{
    public class ToolExecutorService
    {
        private readonly IReadOnlyDictionary<string, ITool> _tools;

        public ToolExecutorService(IEnumerable<ITool> tools)
        {
            _tools = tools.ToDictionary(t => t.Name);
        }

        public IReadOnlyList<ToolDefinition> GetDefinitions() =>
            _tools.Values
                .Select(t => new ToolDefinition(t.Name, t.Description, t.ParametersSchema))
                .ToList();

        public async Task<string> ExecuteAsync(string name, string argumentsJson, CancellationToken cancellationToken = default)
        {
            if (!_tools.TryGetValue(name, out var tool))
            {
                return JsonSerializer.Serialize(new { error = $"Unknown tool: {name}" });
            }

            try
            {
                using var argumentsDocument = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
                return await tool.ExecuteAsync(argumentsDocument.RootElement, cancellationToken);
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }
    }
}
