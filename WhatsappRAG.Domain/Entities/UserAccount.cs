namespace WhatsappRAG.Domain.Entities
{
    public class UserAccount
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;

        public string? SecurityQuestion { get; set; }
        public string? SecurityAnswerHash { get; set; }

        public decimal Balance { get; set; }

        public DateTime CreatedAt { get; set; }

        public ICollection<LedgerEntry> LedgerEntries { get; set; } = new List<LedgerEntry>();
    }
}
