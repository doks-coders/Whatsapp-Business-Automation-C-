using WhatsappRAG.Domain.Enums;

namespace WhatsappRAG.Domain.Entities
{
    public class Document
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public DocumentType DocumentType { get; set; }
        public string? Summary { get; set; }
        public string? Content { get; set; }
        public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
        public string? UploadedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public int? SourceId { get; set; }
        public Source? Source { get; set; }

        public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
        public ICollection<DocumentTag> DocumentTags { get; set; } = new List<DocumentTag>();
    }
}
