using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools.WalletTools
{
    public class GetTransactionHistoryTool : ITool
    {
        private readonly WalletService _walletService;
        private readonly ToolExecutionContext _context;

        public GetTransactionHistoryTool(WalletService walletService, ToolExecutionContext context)
        {
            _walletService = walletService;
            _context = context;
        }

        public string Name => "get_transaction_history";

        public string Description =>
            "Gets the recent ledger transaction history (credits and debits) for the caller's own account.";

        public JsonElement ParametersSchema { get; } = JsonDocument.Parse("""
            {
                "type": "object",
                "properties": {},
                "required": []
            }
            """).RootElement.Clone();

        public async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_context.PhoneNumber))
            {
                return JsonSerializer.Serialize(new { error = "No account is linked to this phone number." });
            }

            var ownAccount = await _walletService.GetUserByPhoneNumberAsync(_context.PhoneNumber, cancellationToken);
            if (ownAccount is null)
            {
                return JsonSerializer.Serialize(new { error = "No account is linked to this phone number." });
            }

            var history = await _walletService.GetTransactionHistoryAsync(ownAccount.AccountNumber, cancellationToken);

            return JsonSerializer.Serialize(history);
        }
    }
}
