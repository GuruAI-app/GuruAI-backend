using GuruAI.API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel.Embeddings;
using Pgvector;

namespace GuruAI.API.Services;

public class EmbeddingService
{
    private readonly AppDbContext _dbContext;
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly ILogger<EmbeddingService> _logger;

    public EmbeddingService(
        AppDbContext dbContext,
        ITextEmbeddingGenerationService embeddingService,
        ILogger<EmbeddingService> logger)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _logger = logger;
    }

    public async Task<(int Processed, string? Error)> GenerateMissingEmbeddingsAsync(CancellationToken cancellationToken = default)
    {
        var contents = await _dbContext.Contents
            .Include(c => c.Section)
            .ThenInclude(s => s.Chapter)
            .Where(c => c.Embedding == null && !string.IsNullOrWhiteSpace(c.Body))
            .ToListAsync(cancellationToken);

        if (contents.Count == 0)
        {
            _logger.LogInformation("No missing embeddings found.");
            return (0, null);
        }

        _logger.LogInformation($"Found {contents.Count} contents missing embeddings. Generating...");

        int processed = 0;
        const int batchSize = 10;
        for (int i = 0; i < contents.Count; i += batchSize)
        {
            var batch = contents.Skip(i).Take(batchSize).ToList();
            var textsToEmbed = batch.Select(c =>
                $"Bab: {c.Section.Chapter.Title}\nBagian: {c.Section.Title}\nTipe: {c.ContentType}\nIsi:\n{c.Body}"
            ).ToList();

            try
            {
                var embeddings = await _embeddingService.GenerateEmbeddingsAsync(textsToEmbed, cancellationToken: cancellationToken);

                for (int j = 0; j < batch.Count; j++)
                {
                    batch[j].Embedding = new Vector(embeddings[j].ToArray());
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                processed += batch.Count;
                _logger.LogInformation($"Processed {processed}/{contents.Count} embeddings.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate embeddings for batch starting at index {i}.", i);
                // Pada batch pertama, langsung kembalikan error agar bisa terlihat
                if (i == 0)
                {
                    return (0, $"API Error: {ex.Message}");
                }
            }

            await Task.Delay(500, cancellationToken);
        }

        return (processed, null);
    }
}
