namespace GuruAI.BookParser.Output;

/// <summary>
/// Menyediakan lokasi keluaran JSON untuk seed bab.
/// </summary>
public static class SeedOutputPaths
{
    public static string GetSeedPath(string workingDirectory)
    {
        return Path.GetFullPath(Path.Combine(workingDirectory, "..", "Seed", "bab1.json"));
    }
}
