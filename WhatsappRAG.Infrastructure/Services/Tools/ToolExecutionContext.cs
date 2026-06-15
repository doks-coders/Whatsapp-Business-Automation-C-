namespace WhatsappRAG.Infrastructure.Services.Tools
{
    // Per-request context shared with tools, e.g. so wallet tools can resolve "my account"
    // from the WhatsApp sender's phone number without the LLM needing to know the account number.
    public class ToolExecutionContext
    {
        public string? PhoneNumber { get; set; }
    }
}
