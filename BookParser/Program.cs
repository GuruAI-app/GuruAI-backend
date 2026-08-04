using GuruAI.BookParser.Parser;
using GuruAI.BookParser.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddSingleton<IPdfBookParser, PdfBookParser>();
        services.AddSingleton<IBookSeedWriter, BookSeedWriter>();
        services.AddSingleton<BookParserService>();
    });

using var host = builder.Build();
await host.Services.GetRequiredService<BookParserService>().RunAsync(args);