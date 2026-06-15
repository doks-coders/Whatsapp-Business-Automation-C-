using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools.WalletTools
{
    public class CheckWalletBalanceTool : ITool
    {
        private readonly WalletService _walletService;
        private readonly ToolExecutionContext _context;

        public CheckWalletBalanceTool(WalletService walletService, ToolExecutionContext context)
        {
            _walletService = walletService;
            _context = context;
        }

        public string Name => "check_wallet_balance";

        public string Description =>
            "Gets the current wallet balance for the caller's own account.";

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

            var balance = await _walletService.GetBalanceAsync(ownAccount.AccountNumber, cancellationToken);

            return JsonSerializer.Serialize(balance);
        }
    }
}
