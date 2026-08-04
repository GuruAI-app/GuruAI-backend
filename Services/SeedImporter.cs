using System.Text.Json;
using System.Text.Json.Serialization;
using GuruAI.API.Data;
using GuruAI.API.DTOs.Import;
using GuruAI.API.Enums;
using GuruAI.API.Models;
using Microsoft.EntityFrameworkCore;

namespace GuruAI.API.Services;

/// <summary>
/// Mengimpor chapter dari file JSON ke dalam database.
/// </summary>
public sealed class SeedImporter : ISeedImporter
{
    private readonly AppDbContext _dbContext;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public SeedImporter(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SeedImportResult> ImportFromJsonAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Seed JSON tidak ditemukan.", filePath);
        }

        var content = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
        var chapterDto = JsonSerializer.Deserialize<ChapterImportDto>(content, JsonOptions)
            ?? throw new InvalidOperationException("Gagal membaca seed JSON.");

        var existingChapter = await _dbContext.Chapters
            .Include(c => c.Sections)
            .ThenInclude(s => s.Contents)
            .FirstOrDefaultAsync(c => c.OrderNumber == chapterDto.OrderNumber || c.Title == chapterDto.Title, cancellationToken)
            .ConfigureAwait(false);

        if (existingChapter != null)
        {
            // Hapus chapter lama beserta sections dan contents (cascade)
            _dbContext.Chapters.Remove(existingChapter);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var chapter = new Chapter
        {
            Title = chapterDto.Title,
            Description = chapterDto.Description,
            OrderNumber = chapterDto.OrderNumber,
            EstimatedHours = chapterDto.EstimatedHours,
            CoverImage = string.Empty
        };

        foreach (var sectionDto in chapterDto.Sections)
        {
            var section = new Section
            {
                Title = sectionDto.Title,
                Type = ParseSectionType(sectionDto.Type),
                OrderNumber = sectionDto.OrderNumber,
                Chapter = chapter
            };

            foreach (var contentDto in sectionDto.Contents)
            {
                section.Contents.Add(new Content
                {
                    Title = contentDto.Title,
                    ContentType = ParseContentType(contentDto.ContentType),
                    Body = contentDto.GetBodyString(),
                    OrderNumber = contentDto.OrderNumber,
                    StartPage = contentDto.StartPage,
                    EndPage = contentDto.EndPage,
                    Section = section
                });
            }

            chapter.Sections.Add(section);
        }

        await _dbContext.Chapters.AddAsync(chapter, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var contentCount = chapter.Sections.Sum(s => s.Contents.Count);
        return new SeedImportResult(chapter.Id, chapter.Sections.Count, contentCount);

    }

    private static SectionType ParseSectionType(string value)
    {
        if (Enum.TryParse<SectionType>(value, true, out var parsed))
        {
            return parsed;
        }

        return value.ToLowerInvariant() switch
        {
            "overview" or "pendahuluan" => SectionType.Overview,
            "learningpreparation" or "keterkaitan materi" or "konsep dan keterampilan prasyarat" or "strategi pembelajaran" => SectionType.LearningPreparation,
            "learningactivity" or "aktivitas pembelajaran" => SectionType.LearningActivity,
            "assessment" or "asesmen" => SectionType.Assessment,
            "reflection" or "refleksi" => SectionType.Reflection,
            "resource" or "pengayaan" => SectionType.Resource,
            _ => SectionType.Other
        };
    }

    private static ContentType ParseContentType(string value)
    {
        if (Enum.TryParse<ContentType>(value, true, out var parsed))
        {
            return parsed;
        }

        return value.ToLowerInvariant() switch
        {
            "paragraph" or "paragraf" or "text" => ContentType.Paragraph,
            "bulletlist" or "bullet" or "list" => ContentType.BulletList,
            "numberedlist" or "number" or "nomor" => ContentType.NumberedList,
            "table" or "tabel" => ContentType.Table,
            "image" or "gambar" => ContentType.Image,
            "quote" or "catatan penting" or "catatan" => ContentType.Quote,
            _ => ContentType.Paragraph
        };
    }
}

public sealed record SeedImportResult(int ChapterId, int SectionCount, int ContentCount);
