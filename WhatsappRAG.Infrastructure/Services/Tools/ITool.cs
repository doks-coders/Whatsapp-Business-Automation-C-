using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools
{
    public interface ITool
    {
        string Name { get; }

        string Description { get; }

        JsonElement ParametersSchema { get; }

        Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default);
    }
}
