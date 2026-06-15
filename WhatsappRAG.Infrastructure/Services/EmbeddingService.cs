using Pgvector;
using SmartComponents.LocalEmbeddings;

namespace WhatsappRAG.Infrastructure.Services
{
    public class EmbeddingService : IDisposable
    {
        public const string ModelName = "bge-micro-v2";

        private readonly LocalEmbedder _embedder = new();

        public Vector Embed(string text)
        {
            var embedding = _embedder.Embed(text);
            var values = embedding.Values.ToArray();
            return new Vector(values);
        }

        public void Dispose()
        {
            _embedder.Dispose();
        }
    }
}
