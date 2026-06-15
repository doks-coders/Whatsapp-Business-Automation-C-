using Pgvector;

namespace WhatsappRAG.Domain.Entities
{
    public class DocumentChunk
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public Document Document { get; set; } = null!;

        public string ChunkText { get; set; } = string.Empty;
        public int ChunkOrder { get; set; }

        public Vector? Embedding { get; set; }
        public string? EmbeddingModel { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
