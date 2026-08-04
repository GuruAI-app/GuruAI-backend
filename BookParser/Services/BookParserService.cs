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

    // Halaman PDF (PdfPig 1-indexed) yang sesuai dengan halaman visual 21-80 buku panduan guru Bab 1.
    // Dari inspeksi: halaman visual "21" = PDF page 35 (cover Bab 1 panduan khusus)
    //               halaman visual "80" = PDF page 94 (halaman terakhir sebelum Bab 2 di page 95)
    private const int DefaultBab1StartPage = 35; // halaman visual 21
    private const int DefaultBab1EndPage = 94;   // halaman visual 80 (Bab 2 mulai di page 95)


    public BookParserService(IPdfBookParser pdfBookParser, IBookSeedWriter bookSeedWriter)
    {
        _pdfBookParser = pdfBookParser;
        _bookSeedWriter = bookSeedWriter;
    }

    public async Task RunAsync(string[] args)
    {
        var currentDirectory = Directory.GetCurrentDirectory();
        var pdfPath = args.FirstOrDefault(arg => arg.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            ?? ResolveDefaultPdfPath(currentDirectory);

        pdfPath = Path.GetFullPath(pdfPath);

        var outputFilePath = SeedOutputPaths.GetSeedPath(currentDirectory);

        if (!File.Exists(pdfPath))
        {
            throw new FileNotFoundException("PDF tidak ditemukan pada lokasi yang diharapkan.", pdfPath);
        }

        // Cek apakah ada argumen --page-range start end
        int startPage = DefaultBab1StartPage;
        int endPage = DefaultBab1EndPage;

        var pageRangeIdx = Array.FindIndex(args, a => a.Equals("--page-range", StringComparison.OrdinalIgnoreCase));
        if (pageRangeIdx >= 0 && pageRangeIdx + 2 < args.Length
            && int.TryParse(args[pageRangeIdx + 1], out var parsedStart)
            && int.TryParse(args[pageRangeIdx + 2], out var parsedEnd))
        {
            startPage = parsedStart;
            endPage = parsedEnd;
            Console.WriteLine($"[BookParserService] Menggunakan page range dari argumen: {startPage}-{endPage}");
        }
        else
        {
            Console.WriteLine($"[BookParserService] Menggunakan page range default Bab 1: {startPage}-{endPage} (halaman visual 21-80)");
        }

        var bookSeed = await _pdfBookParser.ParseChapterByPageRangeAsync(pdfPath, startPage, endPage, 1).ConfigureAwait(false);
        await _bookSeedWriter.WriteAsync(bookSeed, outputFilePath).ConfigureAwait(false);

        Console.WriteLine($"[BookParserService] Seed berhasil ditulis ke: {outputFilePath}");
    }

    private static string ResolveDefaultPdfPath(string currentDirectory)
    {
        var candidates = new[]
        {
            Path.Combine(currentDirectory, "KKA_BG_KLS_7.pdf"),
            Path.Combine(currentDirectory, "..", "KKA_BG_KLS_7.pdf"),
            Path.Combine(currentDirectory, "BookParser", "KKA_BG_KLS_7.pdf"),
        };

        return candidates.FirstOrDefault(File.Exists)
            ?? Path.GetFullPath(Path.Combine(currentDirectory, "..", "KKA_BG_KLS_7.pdf"));
    }
}
