namespace WhatsappRAG.Domain.Entities
{
    public class Conversation
    {
        public int Id { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ICollection<ConversationMessage> Messages { get; set; } = new List<ConversationMessage>();
    }
}
