using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools
{
    public class SearchKnowledgeBaseTool : ITool
    {
        private const int TopK = 4;

        private readonly KnowledgeBaseService _knowledgeBaseService;

        public SearchKnowledgeBaseTool(KnowledgeBaseService knowledgeBaseService)
        {
            _knowledgeBaseService = knowledgeBaseService;
        }

        public string Name => "search_knowledge_base";

        public string Description =>
            "Searches the knowledge base for information relevant to the user's question. " +
            "Call this when the user asks something that might be answered by indexed documents.";

        public JsonElement ParametersSchema { get; } = JsonDocument.Parse("""
            {
                "type": "object",
                "properties": {
                    "query": {
                        "type": "string",
                        "description": "The search query, based on what the user is asking about."
                    }
                },
                "required": ["query"]
            }
            """).RootElement.Clone();

        public async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
        {
            var query = arguments.GetProperty("query").GetString() ?? string.Empty;

            var results = await _knowledgeBaseService.SearchAsync(query, TopK);

            if (results.Count == 0)
            {
                return JsonSerializer.Serialize(new { found = false, message = "No relevant information was found in the knowledge base." });
            }

            return JsonSerializer.Serialize(results.Select(r => new
            {
                document = r.DocumentTitle,
                text = r.ChunkText
            }));
        }
    }
}
