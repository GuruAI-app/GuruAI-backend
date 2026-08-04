using System.Text.Json;
using System.Text.Json.Serialization;
using GuruAI.BookParser.Models;

namespace GuruAI.BookParser.Services;

/// <summary>
/// Menulis struktur bab ke dalam file JSON dengan format yang ditentukan.
/// </summary>
public sealed class BookSeedWriter : IBookSeedWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task WriteAsync(BookSeed bookSeed, string outputFilePath, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(outputFilePath);
        if (directory == null)
        {
            throw new InvalidOperationException("Lokasi output JSON tidak valid.");
        }

        Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(bookSeed, JsonOptions);
        await File.WriteAllTextAsync(outputFilePath, json, cancellationToken).ConfigureAwait(false);
    }
}
