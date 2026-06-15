using WhatsappRAG.Domain.Enums;

namespace WhatsappRAG.Domain.Entities
{
    public class LedgerEntry
    {
        public int Id { get; set; }

        public int UserAccountId { get; set; }
        public UserAccount UserAccount { get; set; } = null!;

        public LedgerEntryType Type { get; set; }
        public decimal Amount { get; set; }
        public decimal BalanceAfter { get; set; }

        public string? Description { get; set; }
        public string? CounterpartyAccountNumber { get; set; }
        public Guid TransactionReference { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
