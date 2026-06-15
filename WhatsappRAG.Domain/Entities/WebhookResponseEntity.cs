namespace WhatsappRAG.Domain.Entities
{
    public class WebhookResponseEntity
    {
        public int Id { get; set; }

        public string Payload { get; set; } = string.Empty;

        public DateTime ReceivedAt { get; set; }
    }
}
