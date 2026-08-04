namespace GuruAI.BookParser.Models;

/// <summary>
/// Representasi struktur JSON untuk bab buku.
/// </summary>
public sealed class BookSeed
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int OrderNumber { get; set; }
    public int EstimatedHours { get; set; }
    public string CoverImage { get; set; } = string.Empty;
    public List<SectionSeed> Sections { get; set; } = new();
}
