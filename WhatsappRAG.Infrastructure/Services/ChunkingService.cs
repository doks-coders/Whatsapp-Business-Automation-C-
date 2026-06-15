namespace WhatsappRAG.Infrastructure.Services
{
    public class ChunkingService
    {
        private const int ChunkSize = 1000;
        private const int ChunkOverlap = 200;

        public IReadOnlyList<string> ChunkText(string content)
        {
            var chunks = new List<string>();
            var text = content.Trim();

            if (text.Length == 0)
            {
                return chunks;
            }

            var start = 0;
            while (start < text.Length)
            {
                var length = Math.Min(ChunkSize, text.Length - start);
                chunks.Add(text.Substring(start, length).Trim());

                if (start + length >= text.Length)
                {
                    break;
                }

                start += ChunkSize - ChunkOverlap;
            }

            return chunks;
        }
    }
}
