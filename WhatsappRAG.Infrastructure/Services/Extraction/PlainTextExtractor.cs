using WhatsappRAG.Domain.Enums;

namespace WhatsappRAG.Infrastructure.Services.Extraction
{
    public class PlainTextExtractor : IDocumentExtractor
    {
        public DocumentType DocumentType => DocumentType.Text;

        public Task<ExtractedDocument> ExtractAsync(string title, string content)
        {
            return Task.FromResult(new ExtractedDocument(title, content));
        }
    }
}
