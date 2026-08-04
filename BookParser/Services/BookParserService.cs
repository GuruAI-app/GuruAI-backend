using GuruAI.BookParser.Output;
using GuruAI.BookParser.Parser;
using GuruAI.BookParser.Services;

namespace GuruAI.BookParser.Services;

/// <summary>
/// Orkestrator utama BookParser: membaca PDF, membuat model, dan menulis JSON.
/// </summary>
public sealed class BookParserService
{
    private readonly IPdfBookParser _pdfBookParser;
    private readonly IBookSeedWriter _bookSeedWriter;

    public BookParserService(IPdfBookParser pdfBookParser, IBookSeedWriter bookSeedWriter)
    {
        _pdfBookParser = pdfBookParser;
        _bookSeedWriter = bookSeedWriter;
    }

    public async Task RunAsync(string[] args)
    {
        var currentDirectory = Directory.GetCurrentDirectory();
        var pdfPath = args.Length > 0
            ? Path.GetFullPath(args[0])
            : ResolveDefaultPdfPath(currentDirectory);

        var outputFilePath = SeedOutputPaths.GetSeedPath(currentDirectory);

        if (!File.Exists(pdfPath))
        {
            throw new FileNotFoundException("PDF tidak ditemukan pada lokasi yang diharapkan.", pdfPath);
        }

        var bookSeed = await _pdfBookParser.ParseChapterAsync(pdfPath, 1).ConfigureAwait(false);
        await _bookSeedWriter.WriteAsync(bookSeed, outputFilePath).ConfigureAwait(false);
    }

    private static string ResolveDefaultPdfPath(string currentDirectory)
    {
        var candidates = new[]
        {
            Path.Combine(currentDirectory, "KKA_BG_KLS_7.pdf"),
            Path.Combine(currentDirectory, "BookParser", "KKA_BG_KLS_7.pdf"),
            Path.Combine(currentDirectory, "..", "KKA_BG_KLS_7.pdf")
        };

        return candidates.FirstOrDefault(File.Exists)
            ?? Path.GetFullPath(Path.Combine(currentDirectory, "KKA_BG_KLS_7.pdf"));
    }
}
