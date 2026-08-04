namespace GuruAI.BookParser.Output;

/// <summary>
/// Menyediakan lokasi keluaran JSON untuk seed bab.
/// </summary>
public static class SeedOutputPaths
{
    public static string GetSeedPath(string workingDirectory)
    {
        var rootDirectory = workingDirectory;
        if (string.Equals(Path.GetFileName(workingDirectory), "BookParser", StringComparison.OrdinalIgnoreCase))
        {
            rootDirectory = Path.GetFullPath(Path.Combine(workingDirectory, ".."));
        }

        return Path.GetFullPath(Path.Combine(rootDirectory, "Seed", "bab1.json"));
    }
}
