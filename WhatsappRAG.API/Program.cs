using Microsoft.EntityFrameworkCore;
using WhatsappRAG.Infrastructure.Data;
using WhatsappRAG.Infrastructure.Services;
using WhatsappRAG.Infrastructure.Services.Extraction;
using WhatsappRAG.Infrastructure.Services.Llm;
using WhatsappRAG.Infrastructure.Services.Tools;
using WhatsappRAG.Infrastructure.Services.Tools.WalletTools;
using WhatsappRAG.Shared.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.Configure<WhatsAppSettings>(builder.Configuration.GetSection("WhatsApp"));
builder.Services.Configure<GroqSettings>(builder.Configuration.GetSection("Groq"));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"), o => o.UseVector()));

builder.Services.AddHttpClient<WhatsAppApiClient>();
builder.Services.AddHttpClient<ILlmClient, GroqChatClient>();

builder.Services.AddSingleton<EmbeddingService>();
builder.Services.AddSingleton<ChunkingService>();
builder.Services.AddSingleton<PlainTextExtractor>();
builder.Services.AddScoped<KnowledgeBaseService>();
builder.Services.AddScoped<RagOrchestrationService>();
builder.Services.AddScoped<WalletService>();

builder.Services.AddScoped<ToolExecutionContext>();
builder.Services.AddSingleton<ITool, LogResponseFromLLMTool>();
builder.Services.AddScoped<ITool, CheckWalletBalanceTool>();
builder.Services.AddScoped<ITool, GetTransactionHistoryTool>();
builder.Services.AddScoped<ITool, SearchContactsTool>();
builder.Services.AddScoped<ITool, SendMoneyTool>();
builder.Services.AddScoped<ITool, VerifyRecipientTool>();
builder.Services.AddScoped<ITool, SearchKnowledgeBaseTool>();
builder.Services.AddScoped<ToolExecutorService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Client", policy =>
        policy.WithOrigins("https://localhost:7117", "http://localhost:5063")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("Client");

app.UseAuthorization();

app.MapControllers();

app.Run();
