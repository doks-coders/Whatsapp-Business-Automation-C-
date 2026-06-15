using WhatsappRAG.Domain.Enums;

namespace WhatsappRAG.Infrastructure.Services.Extraction
{
    public record ExtractedDocument(string Title, string Content);

    public interface IDocumentExtractor
    {
        DocumentType DocumentType { get; }
        Task<ExtractedDocument> ExtractAsync(string title, string content);
    }
}
