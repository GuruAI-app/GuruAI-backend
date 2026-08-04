using System.Text.Json.Serialization;

namespace GuruAI.BookParser.Models;

/// <summary>
/// Tipe konten yang akan diserialisasikan.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContentType
{
    Paragraph,
    BulletList,
    NumberedList,
    Table,
    Image,
    Quote
}
