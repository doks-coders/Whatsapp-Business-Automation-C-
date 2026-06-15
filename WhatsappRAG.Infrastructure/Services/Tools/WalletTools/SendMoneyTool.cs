using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools.WalletTools
{
    public class SendMoneyTool : ITool
    {
        private readonly WalletService _walletService;
        private readonly ToolExecutionContext _context;

        public SendMoneyTool(WalletService walletService, ToolExecutionContext context)
        {
            _walletService = walletService;
            _context = context;
        }

        public string Name => "send_money";

        public string Description =>
            "Transfers money from the caller's own account to another account. Debits the caller and credits the recipient.";

        public JsonElement ParametersSchema { get; } = JsonDocument.Parse("""
            {
                "type": "object",
                "properties": {
                    "toAccountNumber": {
                        "type": "string",
                        "description": "The recipient's account number."
                    },
                    "amount": {
                        "type": "number",
                        "description": "The amount to transfer."
                    },
                    "description": {
                        "type": "string",
                        "description": "An optional note describing the transfer."
                    }
                },
                "required": ["toAccountNumber", "amount"]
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

            var toAccountNumber = arguments.GetProperty("toAccountNumber").GetString() ?? string.Empty;
            var amount = arguments.GetProperty("amount").GetDecimal();
            var description = arguments.TryGetProperty("description", out var descriptionProp)
                ? descriptionProp.GetString()
                : null;

            var result = await _walletService.TransferAsync(ownAccount.AccountNumber, toAccountNumber, amount, description, cancellationToken);

            return JsonSerializer.Serialize(result);
        }
    }
}
