namespace GuruAI.BookParser.Models;

/// <summary>
/// Representasi sebuah bagian dari bab buku.
/// </summary>
public sealed class SectionSeed
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SectionType Type { get; set; } = SectionType.Other;
    public int OrderNumber { get; set; }
    public List<ContentSeed> Contents { get; set; } = new();
}
