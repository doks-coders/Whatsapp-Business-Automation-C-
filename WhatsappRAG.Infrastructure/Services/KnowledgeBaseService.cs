using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;
using WhatsappRAG.Domain.Entities;
using WhatsappRAG.Domain.Enums;
using WhatsappRAG.Infrastructure.Data;
using WhatsappRAG.Infrastructure.Services.Extraction;
using WhatsappRAG.Shared.Dtos;

namespace WhatsappRAG.Infrastructure.Services
{
    public class KnowledgeBaseService
    {
        private readonly AppDbContext _db;
        private readonly ChunkingService _chunkingService;
        private readonly EmbeddingService _embeddingService;
        private readonly PlainTextExtractor _plainTextExtractor;

        public KnowledgeBaseService(
            AppDbContext db,
            ChunkingService chunkingService,
            EmbeddingService embeddingService,
            PlainTextExtractor plainTextExtractor)
        {
            _db = db;
            _chunkingService = chunkingService;
            _embeddingService = embeddingService;
            _plainTextExtractor = plainTextExtractor;
        }

        public async Task<DocumentDetailDto> AddTextDocumentAsync(string title, string content)
        {
            var extracted = await _plainTextExtractor.ExtractAsync(title, content);

            var now = DateTime.UtcNow;
            var document = new Document
            {
                Title = extracted.Title,
                DocumentType = DocumentType.Text,
                Content = extracted.Content,
                Status = DocumentStatus.Processing,
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Documents.Add(document);
            await _db.SaveChangesAsync();

            await IndexDocumentAsync(document);

            return await GetDocumentDetailAsync(document.Id)
                ?? throw new InvalidOperationException("Document was not persisted correctly.");
        }

        private async Task IndexDocumentAsync(Document document)
        {
            var chunkTexts = _chunkingService.ChunkText(document.Content ?? string.Empty);

            var existingChunks = await _db.DocumentChunks
                .Where(c => c.DocumentId == document.Id)
                .ToListAsync();
            _db.DocumentChunks.RemoveRange(existingChunks);

            var order = 0;
            foreach (var chunkText in chunkTexts)
            {
                var embedding = _embeddingService.Embed(chunkText);

                _db.DocumentChunks.Add(new DocumentChunk
                {
                    DocumentId = document.Id,
                    ChunkText = chunkText,
                    ChunkOrder = order++,
                    Embedding = embedding,
                    EmbeddingModel = EmbeddingService.ModelName,
                    CreatedAt = DateTime.UtcNow
                });
            }

            document.Status = DocumentStatus.Indexed;
            document.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }

        public async Task<IReadOnlyList<DocumentSummaryDto>> GetDocumentsAsync()
        {
            return await _db.Documents
                .OrderByDescending(d => d.CreatedAt)
                .Select(d => new DocumentSummaryDto(
                    d.Id,
                    d.Title,
                    d.DocumentType.ToString(),
                    d.Status.ToString(),
                    d.Chunks.Count,
                    d.CreatedAt,
                    d.UpdatedAt))
                .ToListAsync();
        }

        public async Task<DocumentDetailDto?> GetDocumentDetailAsync(int id)
        {
            var document = await _db.Documents
                .Include(d => d.Chunks)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (document is null)
            {
                return null;
            }

            var chunks = document.Chunks
                .OrderBy(c => c.ChunkOrder)
                .Select(c => new DocumentChunkDto(
                    c.Id,
                    c.ChunkOrder,
                    c.ChunkText,
                    c.Embedding is not null,
                    c.EmbeddingModel))
                .ToList();

            return new DocumentDetailDto(
                document.Id,
                document.Title,
                document.DocumentType.ToString(),
                document.Status.ToString(),
                document.Content,
                document.CreatedAt,
                document.UpdatedAt,
                chunks);
        }

        public async Task<IReadOnlyList<SearchResultDto>> SearchAsync(string query, int topK)
        {
            var queryEmbedding = _embeddingService.Embed(query);

            return await _db.DocumentChunks
                .Where(c => c.Embedding != null)
                .OrderBy(c => c.Embedding!.CosineDistance(queryEmbedding))
                .Take(topK)
                .Select(c => new SearchResultDto(
                    c.Id,
                    c.DocumentId,
                    c.Document.Title,
                    c.ChunkOrder,
                    c.ChunkText,
                    c.Embedding!.CosineDistance(queryEmbedding)))
                .ToListAsync();
        }

        public async Task<bool> DeleteDocumentAsync(int id)
        {
            var document = await _db.Documents.FindAsync(id);
            if (document is null)
            {
                return false;
            }

            _db.Documents.Remove(document);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
