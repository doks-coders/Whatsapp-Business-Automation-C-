using Microsoft.AspNetCore.Mvc;
using WhatsappRAG.Infrastructure.Services;
using WhatsappRAG.Shared.Dtos;

namespace WhatsappRAG.API.Controllers
{
    [ApiController]
    [Route("knowledge-base")]
    public class KnowledgeBaseController : ControllerBase
    {
        private readonly KnowledgeBaseService _knowledgeBaseService;

        public KnowledgeBaseController(KnowledgeBaseService knowledgeBaseService)
        {
            _knowledgeBaseService = knowledgeBaseService;
        }

        [HttpGet("documents")]
        public async Task<ActionResult<IReadOnlyList<DocumentSummaryDto>>> GetDocuments()
        {
            var documents = await _knowledgeBaseService.GetDocumentsAsync();
            return Ok(documents);
        }

        [HttpGet("documents/{id:int}")]
        public async Task<ActionResult<DocumentDetailDto>> GetDocument(int id)
        {
            var document = await _knowledgeBaseService.GetDocumentDetailAsync(id);
            return document is null ? NotFound() : Ok(document);
        }

        [HttpPost("documents/text")]
        public async Task<ActionResult<DocumentDetailDto>> AddTextDocument(AddTextDocumentRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            {
                return BadRequest("Title and content are required.");
            }

            var document = await _knowledgeBaseService.AddTextDocumentAsync(request.Title, request.Content);
            return CreatedAtAction(nameof(GetDocument), new { id = document.Id }, document);
        }

        [HttpPost("search")]
        public async Task<ActionResult<IReadOnlyList<SearchResultDto>>> Search(SearchRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return BadRequest("Query is required.");
            }

            var topK = request.TopK <= 0 ? 5 : Math.Min(request.TopK, 50);

            var results = await _knowledgeBaseService.SearchAsync(request.Query, topK);
            return Ok(results);
        }

        [HttpDelete("documents/{id:int}")]
        public async Task<IActionResult> DeleteDocument(int id)
        {
            var deleted = await _knowledgeBaseService.DeleteDocumentAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
