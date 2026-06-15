using System.Text.Json;

namespace WhatsappRAG.Infrastructure.Services.Tools.WalletTools
{
    public class VerifyRecipientTool : ITool
    {
        private readonly WalletService _walletService;

        public VerifyRecipientTool(WalletService walletService)
        {
            _walletService = walletService;
        }

        public string Name => "verify_recipient";

        public string Description =>
            "Looks up the account holder's name for a given account number, so the user can confirm the " +
            "recipient is real and correct before money is sent.";

        public JsonElement ParametersSchema { get; } = JsonDocument.Parse("""
            {
                "type": "object",
                "properties": {
                    "accountNumber": {
                        "type": "string",
                        "description": "The recipient's account number to verify."
                    }
                },
                "required": ["accountNumber"]
            }
            """).RootElement.Clone();

        public async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
        {
            var accountNumber = arguments.GetProperty("accountNumber").GetString() ?? string.Empty;

            var contact = await _walletService.GetContactByAccountNumberAsync(accountNumber, cancellationToken);

            if (contact is null)
            {
                return JsonSerializer.Serialize(new { found = false, error = "No account found with that account number." });
            }

            return JsonSerializer.Serialize(new { found = true, name = contact.Name, accountNumber = contact.AccountNumber });
        }
    }
}
