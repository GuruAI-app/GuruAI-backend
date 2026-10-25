using GuruAI.API.Data;
using GuruAI.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.Google;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        o => o.UseVector()));
builder.Services.AddScoped<ISeedImporter, SeedImporter>();

// ============================================================
// AI Services Configuration — Multi-Provider + Hybrid Support
//
// "AI:Provider"          → Provider utama untuk Chat & Embedding
// "AI:EmbeddingProvider" → (Opsional) Provider khusus untuk Embedding
//                          Gunakan ini jika provider chat Anda tidak
//                          mendukung embedding (contoh: OpenRouter)
//
// Provider yang didukung: Gemini | OpenAI | Ollama
// ============================================================
var aiProvider = builder.Configuration["AI:Provider"] ?? "Gemini";
var embeddingProvider = builder.Configuration["AI:EmbeddingProvider"] ?? aiProvider;
var kernelBuilder = builder.Services.AddKernel();
bool chatConfigured = false;
bool embeddingConfigured = false;

// ---- CHAT PROVIDER ----
if (aiProvider.Equals("Gemini", StringComparison.OrdinalIgnoreCase))
{
    var apiKey = builder.Configuration["AI:Gemini:ApiKey"] ?? builder.Configuration["Gemini:ApiKey"];
    var chatModel = builder.Configuration["AI:Gemini:ChatModel"] ?? "gemini-2.0-flash";
    if (!string.IsNullOrEmpty(apiKey) && apiKey != "YOUR_GEMINI_API_KEY_HERE")
    {
        kernelBuilder.AddGoogleAIGeminiChatCompletion(modelId: chatModel, apiKey: apiKey);
        chatConfigured = true;
        Console.WriteLine($"[AI] Chat Provider: Gemini | Model: {chatModel}");
    }
    else Console.WriteLine("[AI] WARNING: Gemini ApiKey tidak dikonfigurasi.");
}
else if (aiProvider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
{
    var apiKey = builder.Configuration["AI:OpenAI:ApiKey"] ?? "no-key";
    var endpointStr = builder.Configuration["AI:OpenAI:Endpoint"] ?? "https://api.openai.com/v1";
    var chatModel = builder.Configuration["AI:OpenAI:ChatModel"] ?? "gpt-4o-mini";
    kernelBuilder.AddOpenAIChatCompletion(modelId: chatModel, apiKey: apiKey, endpoint: new Uri(endpointStr));
    chatConfigured = true;
    Console.WriteLine($"[AI] Chat Provider: OpenAI-Compatible | Endpoint: {endpointStr} | Model: {chatModel}");
}
else if (aiProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
{
    var endpointStr = builder.Configuration["AI:Ollama:Endpoint"] ?? "http://localhost:11434";
    var chatModel = builder.Configuration["AI:Ollama:ChatModel"] ?? "llama3";
    kernelBuilder.AddOpenAIChatCompletion(modelId: chatModel, apiKey: "no-key", endpoint: new Uri(endpointStr));
    chatConfigured = true;
    Console.WriteLine($"[AI] Chat Provider: Ollama | Endpoint: {endpointStr} | Model: {chatModel}");
}
else Console.WriteLine($"[AI] WARNING: Chat Provider '{aiProvider}' tidak dikenali.");

// ---- EMBEDDING PROVIDER ----
if (embeddingProvider.Equals("Gemini", StringComparison.OrdinalIgnoreCase))
{
    var apiKey = builder.Configuration["AI:Gemini:ApiKey"] ?? builder.Configuration["Gemini:ApiKey"];
    var embeddingModel = builder.Configuration["AI:Gemini:EmbeddingModel"] ?? "gemini-embedding-2";
    if (!string.IsNullOrEmpty(apiKey) && apiKey != "YOUR_GEMINI_API_KEY_HERE")
    {
        kernelBuilder.AddGoogleAIEmbeddingGeneration(modelId: embeddingModel, apiKey: apiKey);
        embeddingConfigured = true;
        Console.WriteLine($"[AI] Embedding Provider: Gemini | Model: {embeddingModel}");
    }
    else Console.WriteLine("[AI] WARNING: Gemini ApiKey untuk Embedding tidak dikonfigurasi.");
}
else if (embeddingProvider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
{
    var apiKey = builder.Configuration["AI:OpenAI:ApiKey"] ?? "no-key";
    var endpointStr = builder.Configuration["AI:OpenAI:Endpoint"] ?? "https://api.openai.com/v1";
    var embeddingModel = builder.Configuration["AI:OpenAI:EmbeddingModel"] ?? "text-embedding-3-small";
    var httpClient = new HttpClient { BaseAddress = new Uri(endpointStr) };
    kernelBuilder.AddOpenAITextEmbeddingGeneration(modelId: embeddingModel, apiKey: apiKey, httpClient: httpClient);
    embeddingConfigured = true;
    Console.WriteLine($"[AI] Embedding Provider: OpenAI-Compatible | Endpoint: {endpointStr} | Model: {embeddingModel}");
}
else if (embeddingProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
{
    var endpointStr = builder.Configuration["AI:Ollama:Endpoint"] ?? "http://localhost:11434";
    var embeddingModel = builder.Configuration["AI:Ollama:EmbeddingModel"] ?? "nomic-embed-text";
    var httpClient = new HttpClient { BaseAddress = new Uri(endpointStr) };
    kernelBuilder.AddOpenAITextEmbeddingGeneration(modelId: embeddingModel, apiKey: "no-key", httpClient: httpClient);
    embeddingConfigured = true;
    Console.WriteLine($"[AI] Embedding Provider: Ollama | Endpoint: {endpointStr} | Model: {embeddingModel}");
}
else Console.WriteLine($"[AI] WARNING: Embedding Provider '{embeddingProvider}' tidak dikenali.");

if (chatConfigured && embeddingConfigured)
{
    builder.Services.AddScoped<EmbeddingService>();
    builder.Services.AddScoped<RagChatService>();
    Console.WriteLine("[AI] Semua layanan AI berhasil dikonfigurasi.");
}
else Console.WriteLine("[AI] WARNING: Layanan AI tidak aktif karena konfigurasi tidak lengkap.");

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

var app = builder.Build();

// Jalankan Migrasi Otomatis saat aplikasi menyala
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

app.UseCors("AllowAll");
app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

// Health check endpoint (dipakai Docker HEALTHCHECK / load balancer / uptime monitor)
app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTime.UtcNow }))
.WithName("HealthCheck");

app.MapPost("/import/seed", async (ISeedImporter seedImporter) =>
{
    var seedFilePath = Path.Combine(Directory.GetCurrentDirectory(), "Seed", "bab1.json");
    var result = await seedImporter.ImportFromJsonAsync(seedFilePath);
    return Results.Ok(result);
})
.WithName("ImportSeed");

// Catatan: EmbeddingService & RagChatService hanya didaftarkan saat konfigurasi
// AI lengkap. Jika tidak, endpoint ini harus tetap terdaftar (pakai resolusi
// opsional) supaya route table tidak gagal total dan endpoint lain ikut 500.
app.MapPost("/rag/index", async (HttpContext httpContext) =>
{
    var embeddingService = httpContext.RequestServices.GetService<EmbeddingService>();
    if (embeddingService is null)
        return Results.Json(new { error = "Layanan AI belum dikonfigurasi. Isi AI:Gemini:ApiKey (atau provider embedding lain) terlebih dahulu." }, statusCode: 503);

    var (processed, error) = await embeddingService.GenerateMissingEmbeddingsAsync();
    if (error != null)
        return Results.Problem(error, statusCode: 500);
    return Results.Ok(new { ProcessedContents = processed });
})
.WithName("IndexEmbeddings");

app.MapPost("/rag/ask", async (AskRequest request, HttpContext httpContext) =>
{
    var chatService = httpContext.RequestServices.GetService<RagChatService>();
    if (chatService is null)
        return Results.Json(new { error = "Layanan AI belum dikonfigurasi. Isi AI:Gemini:ApiKey (atau provider chat lain) terlebih dahulu." }, statusCode: 503);

    var answer = await chatService.AskQuestionAsync(request.question);

    // Deteksi apakah permintaan adalah dokumen (modul ajar, asesmen, rubrik, apersepsi)
    var lowerQuestion = request.question.ToLower();
    var isDocument = lowerQuestion.Contains("modul ajar") ||
                     lowerQuestion.Contains("asesmen") ||
                     lowerQuestion.Contains("rubrik") ||
                     lowerQuestion.Contains("apersepsi") ||
                     lowerQuestion.Contains("instrumen") ||
                     lowerQuestion.Contains("checklist");

    if (isDocument && !answer.StartsWith("Maaf") && !answer.StartsWith("Kuota"))
    {
        // Tentukan nama file berdasarkan jenis dokumen
        var docType = lowerQuestion.Contains("modul ajar") ? "ModulAjar"
                    : lowerQuestion.Contains("asesmen") ? "Asesmen"
                    : lowerQuestion.Contains("rubrik") ? "Rubrik"
                    : lowerQuestion.Contains("apersepsi") ? "Apersepsi"
                    : "Dokumen";

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmm");
        var filename = $"GuruAI_{docType}_{timestamp}";

        return Results.Ok(new
        {
            Answer = answer,
            files = new[]
            {
                new
                {
                    name = filename,
                    content = answer,
                    ext = "txt"
                }
            }
        });
    }

    return Results.Ok(new { Answer = answer });
})
.WithName("AskRag");

// ============================================================
// READ ENDPOINTS - Chapters / Sections / Contents
// ============================================================

app.MapGet("/chapters", async (AppDbContext db) =>
{
    var chapters = await db.Chapters
        .Include(c => c.Sections!)
            .ThenInclude(s => s.Contents!)
        .OrderBy(c => c.OrderNumber)
        .Select(c => new
        {
            c.Id,
            c.Title,
            c.Description,
            c.OrderNumber,
            c.EstimatedHours,
            c.CoverImage,
            Sections = c.Sections.OrderBy(s => s.OrderNumber).Select(s => new
            {
                s.Id,
                s.Title,
                Type = s.Type.ToString(),
                s.OrderNumber,
                Contents = s.Contents.OrderBy(ct => ct.OrderNumber).Select(ct => new
                {
                    ct.Id,
                    ct.Title,
                    ContentType = ct.ContentType.ToString(),
                    ct.Body,
                    ct.OrderNumber,
                    ct.StartPage,
                    ct.EndPage
                })
            })
        })
        .ToListAsync();

    return Results.Ok(chapters);
}).WithName("GetChapters");

app.MapGet("/chapters/{id}", async (int id, AppDbContext db) =>
{
    var chapter = await db.Chapters
        .Where(c => c.Id == id)
        .Include(c => c.Sections!)
            .ThenInclude(s => s.Contents!)
        .Select(c => new
        {
            c.Id,
            c.Title,
            c.Description,
            c.OrderNumber,
            c.EstimatedHours,
            c.CoverImage,
            Sections = c.Sections.OrderBy(s => s.OrderNumber).Select(s => new
            {
                s.Id,
                s.Title,
                Type = s.Type.ToString(),
                s.OrderNumber,
                Contents = s.Contents.OrderBy(ct => ct.OrderNumber).Select(ct => new
                {
                    ct.Id,
                    ct.Title,
                    ContentType = ct.ContentType.ToString(),
                    ct.Body,
                    ct.OrderNumber,
                    ct.StartPage,
                    ct.EndPage
                })
            })
        })
        .SingleOrDefaultAsync();

    return chapter is null ? Results.NotFound() : Results.Ok(chapter);
}).WithName("GetChapterById");

app.MapGet("/sections", async (AppDbContext db) =>
{
    var sections = await db.Sections
        .Include(s => s.Contents!)
        .OrderBy(s => s.OrderNumber)
        .Select(s => new
        {
            s.Id,
            s.ChapterId,
            s.Title,
            Type = s.Type.ToString(),
            s.OrderNumber,
            Contents = s.Contents.OrderBy(ct => ct.OrderNumber).Select(ct => new
            {
                ct.Id,
                ct.Title,
                ContentType = ct.ContentType.ToString(),
                ct.Body,
                ct.OrderNumber,
                ct.StartPage,
                ct.EndPage
            })
        })
        .ToListAsync();

    return Results.Ok(sections);
}).WithName("GetSections");

app.MapGet("/sections/{id}", async (int id, AppDbContext db) =>
{
    var section = await db.Sections
        .Where(s => s.Id == id)
        .Include(s => s.Contents!)
        .Select(s => new
        {
            s.Id,
            s.ChapterId,
            s.Title,
            Type = s.Type.ToString(),
            s.OrderNumber,
            Contents = s.Contents.OrderBy(ct => ct.OrderNumber).Select(ct => new
            {
                ct.Id,
                ct.Title,
                ContentType = ct.ContentType.ToString(),
                ct.Body,
                ct.OrderNumber,
                ct.StartPage,
                ct.EndPage
            })
        })
        .SingleOrDefaultAsync();

    return section is null ? Results.NotFound() : Results.Ok(section);
}).WithName("GetSectionById");

app.MapGet("/contents", async (AppDbContext db) =>
{
    var contents = await db.Contents
        .OrderBy(c => c.OrderNumber)
        .Select(ct => new
        {
            ct.Id,
            ct.SectionId,
            ct.Title,
            ContentType = ct.ContentType.ToString(),
            ct.Body,
            ct.OrderNumber,
            ct.StartPage,
            ct.EndPage
        })
        .ToListAsync();

    return Results.Ok(contents);
}).WithName("GetContents");

app.MapGet("/contents/{id}", async (int id, AppDbContext db) =>
{
    var content = await db.Contents
        .Where(c => c.Id == id)
        .Select(ct => new
        {
            ct.Id,
            ct.SectionId,
            ct.Title,
            ContentType = ct.ContentType.ToString(),
            ct.Body,
            ct.OrderNumber,
            ct.StartPage,
            ct.EndPage
        })
        .SingleOrDefaultAsync();

    return content is null ? Results.NotFound() : Results.Ok(content);
}).WithName("GetContentById");

// ============================================================
// WIDGET ENDPOINTS (Dicoding-Style Progress)
// ============================================================

// GET /widget/dashboard?deviceId={id}
// Menampilkan data ringkas untuk widget dashboard:
//   - quickAccess: daftar semua bab (untuk tombol akses cepat)
//   - recentProgress: bab & section terakhir, persentase, dan daftar section yg sudah tamat
app.MapGet("/widget/dashboard", async (string deviceId, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(deviceId))
        return Results.BadRequest(new { error = "deviceId wajib diisi." });

    var progress = await db.UserProgresses
        .Include(u => u.LastChapter)
        .Include(u => u.LastSection)
        .FirstOrDefaultAsync(u => u.DeviceId == deviceId);

    // Ambil daftar ID Section yang sudah dikunjungi secara permanen
    var visitedSectionIds = await db.UserVisitedSections
        .Where(v => v.DeviceId == deviceId)
        .Select(v => v.SectionId)
        .ToListAsync();

    var quickAccessChapters = await db.Chapters
        .OrderBy(c => c.OrderNumber)
        .Select(c => new
        {
            c.Id,
            c.Title,
            c.Description,
            c.OrderNumber,
            c.EstimatedHours,
            c.CoverImage,
            TotalSections = c.Sections.Count
        })
        .ToListAsync();

    var recentProgress = progress == null ? null : new
    {
        progress.ProgressPercentage,
        progress.LastAccessedAt,
        VisitedSectionIds = visitedSectionIds,
        LastChapter = progress.LastChapter == null ? null : (object)new
        {
            progress.LastChapter.Id,
            progress.LastChapter.Title,
            progress.LastChapter.OrderNumber
        },
        LastSection = progress.LastSection == null ? null : (object)new
        {
            progress.LastSection.Id,
            progress.LastSection.Title,
            progress.LastSection.OrderNumber
        }
    };

    return Results.Ok(new
    {
        QuickAccess = quickAccessChapters,
        RecentProgress = recentProgress
    });
})
.WithName("GetWidgetDashboard");

// POST /widget/progress
// Dipanggil Flutter setiap kali pengguna membuka bab/section tertentu.
// Body: { "deviceId": "xxx", "lastChapterId": 1, "lastSectionId": 2 }
app.MapPost("/widget/progress", async (UpdateProgressRequest req, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(req.DeviceId))
        return Results.BadRequest(new { error = "DeviceId wajib diisi." });

    if (req.LastSectionId.HasValue)
    {
        // Pastikan Section tsb benar-benar ada
        bool sectionExists = await db.Sections.AnyAsync(s => s.Id == req.LastSectionId.Value);
        if (!sectionExists)
            return Results.BadRequest(new { error = $"SectionId {req.LastSectionId.Value} tidak ditemukan." });

        // Catat section ke dalam history kunjungan (jika belum ada)
        bool alreadyVisited = await db.UserVisitedSections
            .AnyAsync(v => v.DeviceId == req.DeviceId && v.SectionId == req.LastSectionId.Value);

        if (!alreadyVisited)
        {
            db.UserVisitedSections.Add(new GuruAI.API.Models.UserVisitedSection 
            { 
                DeviceId = req.DeviceId, 
                SectionId = req.LastSectionId.Value 
            });
            await db.SaveChangesAsync(); // Simpan supaya Count berubah
        }
    }

    // Hitung total section di database
    var totalSections = await db.Sections.CountAsync();
    
    // Hitung total section unik yang sudah dikunjungi device ini
    var totalVisited = await db.UserVisitedSections
        .CountAsync(v => v.DeviceId == req.DeviceId);

    int progressPercentage = 0;
    if (totalSections > 0)
    {
        progressPercentage = (int)Math.Round((double)totalVisited / totalSections * 100);
        progressPercentage = Math.Clamp(progressPercentage, 0, 100);
    }

    // Update status lokasi terakhir pengguna (Upsert)
    var userProgress = await db.UserProgresses
        .FirstOrDefaultAsync(u => u.DeviceId == req.DeviceId);

    if (userProgress == null)
    {
        userProgress = new GuruAI.API.Models.UserProgress { DeviceId = req.DeviceId };
        db.UserProgresses.Add(userProgress);
    }

    if (req.LastChapterId.HasValue) 
    {
        bool chapterExists = await db.Chapters.AnyAsync(c => c.Id == req.LastChapterId.Value);
        if (chapterExists) userProgress.LastChapterId = req.LastChapterId;
    }
    
    if (req.LastSectionId.HasValue) 
    {
        userProgress.LastSectionId = req.LastSectionId;
    }
    
    userProgress.ProgressPercentage = progressPercentage;
    userProgress.LastAccessedAt = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        message = "Progress berhasil disimpan.",
        progressPercentage,
        totalVisitedSections = totalVisited,
        totalSections = totalSections
    });
})
.WithName("UpdateProgress");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public record AskRequest(string question);

public record UpdateProgressRequest(
    string DeviceId,
    int? LastChapterId,
    int? LastSectionId
);
