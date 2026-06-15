using Microsoft.AspNetCore.Mvc;
using WhatsappRAG.Infrastructure.Services;
using WhatsappRAG.Infrastructure.Services.Llm;
using WhatsappRAG.Shared.Dtos;

namespace WhatsappRAG.API.Controllers
{
    [ApiController]
    [Route("chat")]
    public class ChatController : ControllerBase
    {
        private readonly RagOrchestrationService _ragOrchestrationService;
        private readonly ILlmClient _llmClient;

        public ChatController(RagOrchestrationService ragOrchestrationService, ILlmClient llmClient)
        {
            _ragOrchestrationService = ragOrchestrationService;
            _llmClient = llmClient;
        }

        // Runs a message through the RAG pipeline without sending a WhatsApp message, for testing from the client.
        [HttpPost("send")]
        public async Task<ActionResult<ChatTestResponse>> Send(ChatTestRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.PhoneNumber) || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("PhoneNumber and Message are required.");
            }

            var reply = await _ragOrchestrationService.HandleIncomingMessageAsync(
                request.PhoneNumber, request.Message, sendWhatsAppReply: false);

            return Ok(new ChatTestResponse(reply));
        }

        // Direct round-trip to the LLM, bypassing the RAG pipeline, to verify the connection/credentials.
        [HttpGet("ping")]
        public async Task<ActionResult<ChatTestResponse>> Ping()
        {
            var completion = await _llmClient.CompleteAsync(new[]
            {
                ChatMessage.User("Reply with the single word: pong")
            });

            return Ok(new ChatTestResponse(completion.Content ?? string.Empty));
        }
    }
}
