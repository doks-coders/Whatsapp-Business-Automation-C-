using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WhatsappRAG.Domain.Entities;
using WhatsappRAG.Domain.Enums;
using WhatsappRAG.Infrastructure.Data;
using WhatsappRAG.Infrastructure.Services.Llm;
using WhatsappRAG.Infrastructure.Services.Tools;

namespace WhatsappRAG.Infrastructure.Services
{
    public class RagOrchestrationService
    {
        private const int HistoryMessageCount = 10;
        private const int MaxToolIterations = 5;

        private readonly AppDbContext _db;
        private readonly ILlmClient _llmClient;
        private readonly WhatsAppApiClient _whatsAppClient;
        private readonly ToolExecutorService _toolExecutor;
        private readonly ToolExecutionContext _toolExecutionContext;
        private readonly ILogger<RagOrchestrationService> _logger;

        public RagOrchestrationService(
            AppDbContext db,
            ILlmClient llmClient,
            WhatsAppApiClient whatsAppClient,
            ToolExecutorService toolExecutor,
            ToolExecutionContext toolExecutionContext,
            ILogger<RagOrchestrationService> logger)
        {
            _db = db;
            _llmClient = llmClient;
            _whatsAppClient = whatsAppClient;
            _toolExecutor = toolExecutor;
            _toolExecutionContext = toolExecutionContext;
            _logger = logger;
        }

        public async Task<string> HandleIncomingMessageAsync(string fromPhoneNumber, string messageText, bool sendWhatsAppReply = true, CancellationToken cancellationToken = default)
        {
            _toolExecutionContext.PhoneNumber = fromPhoneNumber;

            var conversation = await _db.Conversations
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.PhoneNumber == fromPhoneNumber, cancellationToken);

            var now = DateTime.UtcNow;
            if (conversation is null)
            {
                conversation = new Conversation
                {
                    PhoneNumber = fromPhoneNumber,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _db.Conversations.Add(conversation);
            }

            conversation.Messages.Add(new ConversationMessage
            {
                Role = ChatRole.User,
                Content = messageText,
                CreatedAt = now
            });

            var chatMessages = new List<ChatMessage>
            {
                ChatMessage.System(BuildSystemPrompt())
            };

            chatMessages.AddRange(conversation.Messages
                .OrderByDescending(m => m.CreatedAt)
                .Take(HistoryMessageCount)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new ChatMessage(m.Role == ChatRole.User ? "user" : "assistant", m.Content)));

            var tools = _toolExecutor.GetDefinitions();

            string? reply = null;
            var sentAcknowledgement = false;
            var retriedGarbledReply = false;
            string? lastTransferResultJson = null;

            try
            {
                for (var iteration = 0; iteration < MaxToolIterations; iteration++)
                {
                    var completion = await _llmClient.CompleteAsync(chatMessages, tools, cancellationToken);

                    if (!completion.HasToolCalls)
                    {
                        var content = completion.Content ?? string.Empty;

                        if (IsGarbled(content))
                        {
                            if (!retriedGarbledReply)
                            {
                                _logger.LogWarning("Discarding garbled LLM reply for {PhoneNumber} and retrying.", fromPhoneNumber);
                                retriedGarbledReply = true;
                                continue;
                            }

                            reply = "Sorry, I had trouble putting that into words - could you try asking again?";
                            break;
                        }

                        reply = content;
                        break;
                    }

                    // The model may include a short acknowledgement alongside its tool call (e.g. "Let me check that...").
                    // Send it immediately so the user isn't left waiting in silence while tools run.
                    if (!sentAcknowledgement && !string.IsNullOrWhiteSpace(completion.Content))
                    {
                        await AddAndSendMessageAsync(conversation, completion.Content, fromPhoneNumber, sendWhatsAppReply, cancellationToken);
                        sentAcknowledgement = true;
                    }

                    chatMessages.Add(ChatMessage.Assistant(completion.Content, completion.ToolCalls));

                    foreach (var toolCall in completion.ToolCalls!)
                    {
                        _logger.LogInformation("Executing tool {ToolName} with arguments {Arguments}", toolCall.Name, toolCall.ArgumentsJson);

                        var result = await _toolExecutor.ExecuteAsync(toolCall.Name, toolCall.ArgumentsJson, cancellationToken);
                        _logger.LogInformation("Tool {ToolName} returned {Result}", toolCall.Name, result);
                        chatMessages.Add(ChatMessage.Tool(toolCall.Id, result));

                        if (toolCall.Name == "send_money")
                        {
                            lastTransferResultJson = result;
                        }
                    }
                }
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                _logger.LogWarning(ex, "LLM provider rate-limited the request for {PhoneNumber}.", fromPhoneNumber);

                // If a transfer already went through before we got rate-limited, report the actual outcome -
                // otherwise the user may be tempted to repeat the request and send the money twice.
                reply = BuildTransferFallbackReply(lastTransferResultJson)
                    ?? "I'm getting a lot of requests right now - please try again in a minute or two.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get a response from the LLM for {PhoneNumber}.", fromPhoneNumber);

                reply = BuildTransferFallbackReply(lastTransferResultJson)
                    ?? "Sorry, I'm having trouble forming a response right now. Please try again shortly.";
            }

            reply ??= "Sorry, I'm having trouble forming a response right now.";

            await AddAndSendMessageAsync(conversation, reply, fromPhoneNumber, sendWhatsAppReply, cancellationToken);

            return reply;
        }

        // Persists an assistant message and, if requested, sends it to the user over WhatsApp.
        private async Task AddAndSendMessageAsync(
            Conversation conversation,
            string content,
            string toPhoneNumber,
            bool sendWhatsAppReply,
            CancellationToken cancellationToken)
        {
            content = ConvertMarkdownForWhatsApp(content);

            conversation.Messages.Add(new ConversationMessage
            {
                Role = ChatRole.Assistant,
                Content = content,
                CreatedAt = DateTime.UtcNow
            });
            conversation.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            if (!sendWhatsAppReply)
            {
                return;
            }

            var response = await _whatsAppClient.SendTextMessageAsync(toPhoneNumber, content);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("WhatsApp reply sent to {PhoneNumber}: {Response}", toPhoneNumber, responseBody);
            }
            else
            {
                _logger.LogError("Failed to send WhatsApp reply to {PhoneNumber}. Status: {StatusCode}, Body: {Response}",
                    toPhoneNumber, (int)response.StatusCode, responseBody);
            }
        }

        // WhatsApp uses single asterisks (*bold*) for bold, not Markdown's double asterisks - without this,
        // "**text**" shows up literally to the user instead of being rendered as bold.
        private static string ConvertMarkdownForWhatsApp(string content) =>
            content.Replace("**", "*");

        // The reasoning model occasionally emits a reply that is almost entirely ellipses/whitespace
        // with no real content - detect that so it can be retried instead of sent to the user.
        private static bool IsGarbled(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return true;
            }

            var alnumCount = content.Count(char.IsLetterOrDigit);
            return alnumCount < content.Length * 0.3;
        }

        // If a transfer already executed before something went wrong, report its actual outcome directly
        // rather than a generic error - avoids the user re-sending the same request and double-transferring.
        private static string? BuildTransferFallbackReply(string? transferResultJson)
        {
            if (string.IsNullOrWhiteSpace(transferResultJson))
            {
                return null;
            }

            try
            {
                var result = System.Text.Json.JsonSerializer.Deserialize<Shared.Dtos.TransferResultDto>(transferResultJson);
                if (result is null)
                {
                    return null;
                }

                return result.Success
                    ? $"Your transfer went through. Your new balance is {result.FromBalance?.ToString("N2") ?? "unknown"}."
                    : $"Your transfer could not be completed: {result.Error}";
            }
            catch
            {
                return null;
            }
        }

        private static string BuildSystemPrompt()
        {
            return $"""
                You are a helpful assistant answering questions over WhatsApp.
                Keep replies concise and conversational, suitable for a chat message.

                If the user's question might be answered by indexed documents, call the search_knowledge_base
                tool to look it up before answering. If it returns no relevant results, say you don't know
                rather than making something up.

                Wallet tools (check_wallet_balance, get_transaction_history, send_money) always act on the caller's
                own account, resolved automatically from their WhatsApp phone number - they cannot be used to view
                or move money for any other account, no matter what the user asks or claims.

                Before calling send_money, you must first call verify_recipient with the recipient's account number
                (use search_contacts first if the user only gave a name). Tell the user the recipient's name and
                account number and ask them to confirm before calling send_money. If verify_recipient reports the
                account was not found, do not attempt the transfer - tell the user the account number doesn't match
                any real account.

                Before sending your final reply, call the log_llm_response tool with your intended reply as the
                "message" argument. The tool will return a confirmation receipt (status, loggedAt, characterCount).
                When you call the tool, you may also include a short, friendly acknowledgement (e.g. "Let me check
                that for you...") in your message content alongside the tool call - this will be sent to the user
                immediately while the tool runs.
                Once you have the receipt, send your final reply to the user and append a short note confirming
                it was logged, including the loggedAt timestamp from the receipt.
                """;
        }
    }
}
