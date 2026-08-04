using GuruAI.BookParser.Models;

namespace GuruAI.BookParser.Services;

/// <summary>
/// Kontrak penulisan model bab ke berkas JSON.
/// </summary>
public interface IBookSeedWriter
{
    Task WriteAsync(BookSeed bookSeed, string outputFilePath, CancellationToken cancellationToken = default);
}
