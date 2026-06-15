using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools.WalletTools
{
    public class SearchContactsTool : ITool
    {
        private readonly WalletService _walletService;

        public SearchContactsTool(WalletService walletService)
        {
            _walletService = walletService;
        }

        public string Name => "search_contacts";

        public string Description =>
            "Searches for a contact by name or account number, to verify who money would be sent to.";

        public JsonElement ParametersSchema { get; } = JsonDocument.Parse("""
            {
                "type": "object",
                "properties": {
                    "query": {
                        "type": "string",
                        "description": "A name or account number to search for."
                    }
                },
                "required": ["query"]
            }
            """).RootElement.Clone();

        public async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
        {
            var query = arguments.GetProperty("query").GetString() ?? string.Empty;

            var contacts = await _walletService.SearchContactsAsync(query, cancellationToken);

            return JsonSerializer.Serialize(contacts);
        }
    }
}
