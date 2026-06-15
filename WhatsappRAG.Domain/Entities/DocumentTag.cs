namespace WhatsappRAG.Domain.Entities
{
    public class DocumentTag
    {
        public int DocumentId { get; set; }
        public Document Document { get; set; } = null!;

        public int TagId { get; set; }
        public Tag Tag { get; set; } = null!;
    }
}
