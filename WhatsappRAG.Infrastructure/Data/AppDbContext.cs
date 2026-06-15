using Microsoft.EntityFrameworkCore;
using WhatsappRAG.Domain.Entities;

namespace WhatsappRAG.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<WebhookResponseEntity> Responses => Set<WebhookResponseEntity>();

        public DbSet<Document> Documents => Set<Document>();
        public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<DocumentTag> DocumentTags => Set<DocumentTag>();
        public DbSet<Source> Sources => Set<Source>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();
        public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
        public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasPostgresExtension("vector");

            modelBuilder.Entity<DocumentChunk>(entity =>
            {
                entity.Property(c => c.Embedding).HasColumnType("vector(384)");
                entity.HasIndex(c => c.DocumentId);
            });

            modelBuilder.Entity<DocumentTag>(entity =>
            {
                entity.HasKey(dt => new { dt.DocumentId, dt.TagId });

                entity.HasOne(dt => dt.Document)
                    .WithMany(d => d.DocumentTags)
                    .HasForeignKey(dt => dt.DocumentId);

                entity.HasOne(dt => dt.Tag)
                    .WithMany(t => t.DocumentTags)
                    .HasForeignKey(dt => dt.TagId);
            });

            modelBuilder.Entity<Document>(entity =>
            {
                entity.HasOne(d => d.Category)
                    .WithMany(c => c.Documents)
                    .HasForeignKey(d => d.CategoryId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(d => d.Source)
                    .WithMany(s => s.Documents)
                    .HasForeignKey(d => d.SourceId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Tag>()
                .HasIndex(t => t.Name)
                .IsUnique();

            modelBuilder.Entity<Conversation>(entity =>
            {
                entity.HasIndex(c => c.PhoneNumber)
                    .IsUnique();
            });

            modelBuilder.Entity<ConversationMessage>(entity =>
            {
                entity.HasOne(m => m.Conversation)
                    .WithMany(c => c.Messages)
                    .HasForeignKey(m => m.ConversationId);

                entity.HasIndex(m => m.ConversationId);
            });

            modelBuilder.Entity<UserAccount>(entity =>
            {
                entity.HasIndex(u => u.AccountNumber).IsUnique();
                entity.HasIndex(u => u.PhoneNumber).IsUnique();
                entity.Property(u => u.Balance).HasColumnType("numeric(18,2)");
            });

            modelBuilder.Entity<LedgerEntry>(entity =>
            {
                entity.HasOne(l => l.UserAccount)
                    .WithMany(u => u.LedgerEntries)
                    .HasForeignKey(l => l.UserAccountId);

                entity.Property(l => l.Amount).HasColumnType("numeric(18,2)");
                entity.Property(l => l.BalanceAfter).HasColumnType("numeric(18,2)");

                entity.HasIndex(l => l.UserAccountId);
                entity.HasIndex(l => l.TransactionReference);
            });
        }
    }
}
