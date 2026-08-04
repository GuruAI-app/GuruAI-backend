namespace GuruAI.BookParser.Models;

/// <summary>
/// Representasi data gambar dan keterangan untuk output JSON.
/// </summary>
public sealed class ImageData
{
    public string Caption { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
}
