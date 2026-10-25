using GuruAI.API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Embeddings;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace GuruAI.API.Services;

public class RagChatService
{
    private readonly AppDbContext _dbContext;
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly IChatCompletionService _chatCompletionService;

    public RagChatService(
        AppDbContext dbContext,
        ITextEmbeddingGenerationService embeddingService,
        IChatCompletionService chatCompletionService)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _chatCompletionService = chatCompletionService;
    }

    public async Task<string> AskQuestionAsync(string question, CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Generate embedding for the question
            var questionEmbedding = await _embeddingService.GenerateEmbeddingAsync(question, cancellationToken: cancellationToken);
            var searchVector = new Vector(questionEmbedding.ToArray());

            // 2. Search for the most relevant content in the database using Cosine Distance
            var relevantContents = await _dbContext.Contents
                .Include(c => c.Section)
                .ThenInclude(s => s.Chapter)
                .Where(c => c.Embedding != null)
                .OrderBy(c => c.Embedding!.CosineDistance(searchVector))
                .Take(5)
                .ToListAsync(cancellationToken);

            if (relevantContents.Count == 0)
            {
                return "Maaf, saya tidak menemukan informasi relevan di dalam buku.";
            }

            // 3. Construct context from relevant contents
            var contextBuilder = new System.Text.StringBuilder();
            foreach (var content in relevantContents)
            {
                contextBuilder.AppendLine($"[Bab: {content.Section.Chapter.Title}, Bagian: {content.Section.Title}, Halaman: {content.StartPage}]");
                contextBuilder.AppendLine(content.Body);
                contextBuilder.AppendLine("---");
            }

            var contextText = contextBuilder.ToString();

            // 4. Generate answer using LLM
            var prompt = $@"Anda adalah asisten AI yang membantu guru Informatika merancang modul ajar berdasarkan Buku Panduan Guru Koding dan Kecerdasan Artifisial (KKA) Kelas VII.
Gunakan HANYA konteks di bawah ini untuk menjawab pertanyaan atau membuat modul yang diminta. Jika informasi tidak ada di dalam konteks, katakan bahwa informasi tersebut tidak tersedia di buku.

Konteks Buku:
{contextText}

Pertanyaan/Instruksi dari Guru: {question}";

            var chatHistory = new ChatHistory();
            chatHistory.AddUserMessage(prompt);

            var response = await _chatCompletionService.GetChatMessageContentAsync(chatHistory, cancellationToken: cancellationToken);

            return response.Content ?? "Tidak ada respons dari AI.";
        }
        catch (Microsoft.SemanticKernel.HttpOperationException ex) when (ex.Message.Contains("429"))
        {
            return "Kuota harian API Gemini habis. Harap ganti API Key di appsettings.json dengan key baru dari https://aistudio.google.com/app/apikey lalu restart backend.";
        }
        catch (Exception ex)
        {
            return $"Maaf, terjadi kesalahan pada server AI: {ex.Message}";
        }
    }
}
