using WhatsappRAG.Domain.Enums;

namespace WhatsappRAG.Domain.Entities
{
    public class ConversationMessage
    {
        public int Id { get; set; }

        public int ConversationId { get; set; }
        public Conversation Conversation { get; set; } = null!;

        public ChatRole Role { get; set; }
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
