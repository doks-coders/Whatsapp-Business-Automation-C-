namespace WhatsappRAG.Shared.Dtos
{
    public record AddTextDocumentRequest(string Title, string Content);

    public record DocumentSummaryDto(
        int Id,
        string Title,
        string DocumentType,
        string Status,
        int ChunkCount,
        DateTime CreatedAt,
        DateTime UpdatedAt);

    public record DocumentChunkDto(
        int Id,
        int ChunkOrder,
        string ChunkText,
        bool HasEmbedding,
        string? EmbeddingModel);

    public record DocumentDetailDto(
        int Id,
        string Title,
        string DocumentType,
        string Status,
        string? Content,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        IReadOnlyList<DocumentChunkDto> Chunks);

    public record SearchRequest(string Query, int TopK = 5);

    public record SearchResultDto(
        int ChunkId,
        int DocumentId,
        string DocumentTitle,
        int ChunkOrder,
        string ChunkText,
        double Distance);
}
