using GuruAI.API.Services;

namespace GuruAI.API.Services;

/// <summary>
/// Kontrak untuk mengimpor seed JSON ke dalam database.
/// </summary>
public interface ISeedImporter
{
    Task<SeedImportResult> ImportFromJsonAsync(string filePath, CancellationToken cancellationToken = default);
}
