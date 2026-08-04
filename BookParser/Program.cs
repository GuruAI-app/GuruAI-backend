using GuruAI.BookParser.Parser;
using GuruAI.BookParser.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

static string ResolvePdfPath(string[] args)
{
    var fromArgs = args.FirstOrDefault(arg => arg.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));
    if (fromArgs != null) return Path.GetFullPath(fromArgs);

    var cwd = Directory.GetCurrentDirectory();
    var candidates = new[]
    {
        Path.Combine(cwd, "KKA_BG_KLS_7.pdf"),
        Path.Combine(cwd, "..", "KKA_BG_KLS_7.pdf"),
    };
    return candidates.FirstOrDefault(File.Exists) ?? Path.Combine(cwd, "..", "KKA_BG_KLS_7.pdf");
}

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddSingleton<IPdfBookParser, PdfBookParser>();
        services.AddSingleton<IBookSeedWriter, BookSeedWriter>();
        services.AddSingleton<BookParserService>();
    });

using var host = builder.Build();

if (args.Contains("--debug-page-lines", StringComparer.OrdinalIgnoreCase))
{
    var pdfPath = ResolvePdfPath(args);

    var pageArgIndex = Array.FindIndex(args, arg => arg.Equals("--debug-page-lines", StringComparison.OrdinalIgnoreCase));
    var pageNumber = pageArgIndex >= 0 && pageArgIndex < args.Length - 1 && int.TryParse(args[pageArgIndex + 1], out var parsedPage)
        ? parsedPage
        : 36;

    using var document = UglyToad.PdfPig.PdfDocument.Open(pdfPath);
    var page = document.GetPage(pageNumber);
    Console.WriteLine($"--- Page {page.Number} (PDF internal) ---");
    var text = page.Text ?? string.Empty;
    Console.WriteLine(text.Length > 1000 ? text[..1000] + "..." : text);

    return;
}

if (args.Contains("--debug-page-info", StringComparer.OrdinalIgnoreCase))
{
    var pdfPath = ResolvePdfPath(args);

    using var document = UglyToad.PdfPig.PdfDocument.Open(pdfPath);
    for (var pageIndex = 0; pageIndex < document.NumberOfPages && pageIndex < 60; pageIndex++)
    {
        var page = document.GetPage(pageIndex + 1);
        var text = page.Text ?? string.Empty;
        if (text.Contains("BAB 1", StringComparison.OrdinalIgnoreCase) || text.Contains("BAB 2", StringComparison.OrdinalIgnoreCase) || text.Contains("BAB 3", StringComparison.OrdinalIgnoreCase) || text.Contains("Bab 1", StringComparison.OrdinalIgnoreCase) || text.Contains("Bab 2", StringComparison.OrdinalIgnoreCase) || text.Contains("Bab 3", StringComparison.OrdinalIgnoreCase))
        {
            var snippet = text.Replace("\r", " ").Replace("\n", " ");
            if (snippet.Length > 280) snippet = snippet.Substring(0, 280) + "...";
            Console.WriteLine($"Page {page.Number} contains BAB marker: {snippet}");
        }
    }

    return;
}

// --debug-scan-pages <start> <end>  : dump first 200 chars of each page in range
if (args.Contains("--debug-scan-pages", StringComparer.OrdinalIgnoreCase))
{
    var pdfPath = ResolvePdfPath(args);
    var scanIdx = Array.FindIndex(args, a => a.Equals("--debug-scan-pages", StringComparison.OrdinalIgnoreCase));
    var scanStart = scanIdx >= 0 && scanIdx + 1 < args.Length && int.TryParse(args[scanIdx + 1], out var s1) ? s1 : 30;
    var scanEnd = scanIdx >= 0 && scanIdx + 2 < args.Length && int.TryParse(args[scanIdx + 2], out var s2) ? s2 : 40;

    using var document = UglyToad.PdfPig.PdfDocument.Open(pdfPath);
    Console.WriteLine($"Total halaman PDF: {document.NumberOfPages}");
    for (var pn = scanStart; pn <= scanEnd && pn <= document.NumberOfPages; pn++)
    {
        var page = document.GetPage(pn);
        var text = (page.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
        var snippet = text.Length > 250 ? text[..250] : text;
        Console.WriteLine($"[Page {pn:000}] {snippet}");
    }

    return;
}

await host.Services.GetRequiredService<BookParserService>().RunAsync(args);