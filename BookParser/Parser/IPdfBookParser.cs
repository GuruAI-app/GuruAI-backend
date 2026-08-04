using GuruAI.BookParser.Models;

namespace GuruAI.BookParser.Parser;

/// <summary>
/// Kontrak parser untuk membaca PDF dan membuat model data bab.
/// </summary>
public interface IPdfBookParser
{
    Task<BookSeed> ParseChapterAsync(string pdfPath, int chapterNumber = 1, CancellationToken cancellationToken = default);
}
