using WhatsappRAG.Domain.Enums;

namespace WhatsappRAG.Domain.Entities
{
    public class Source
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public SourceType Type { get; set; }
        public string? Url { get; set; }

        public ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}
