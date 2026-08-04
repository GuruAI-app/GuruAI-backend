namespace GuruAI.BookParser.Models;

/// <summary>
/// Representasi konten yang akan diserialisasikan ke JSON.
/// </summary>
public sealed class ContentSeed
{
    public string Title { get; set; } = string.Empty;
    public ContentType ContentType { get; set; }
    public object Body { get; set; } = string.Empty;
    public int OrderNumber { get; set; }
    public int StartPage { get; set; }
    public int EndPage { get; set; }
}
