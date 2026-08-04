namespace GuruAI.BookParser.Models;

/// <summary>
/// Representasi data tabel untuk output JSON.
/// </summary>
public sealed class TableData
{
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}
