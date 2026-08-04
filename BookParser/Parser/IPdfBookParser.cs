using GuruAI.BookParser.Models;

namespace GuruAI.BookParser.Parser;

/// <summary>
/// Kontrak parser untuk membaca PDF dan membuat model data bab.
/// </summary>
public interface IPdfBookParser
{
    Task<BookSeed> ParseChapterAsync(string pdfPath, int chapterNumber = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Parse bab berdasarkan rentang halaman PDF yang eksak (1-indexed, inklusif).
    /// </summary>
    Task<BookSeed> ParseChapterByPageRangeAsync(string pdfPath, int startPage, int endPage, int chapterNumber = 1, CancellationToken cancellationToken = default);
}
