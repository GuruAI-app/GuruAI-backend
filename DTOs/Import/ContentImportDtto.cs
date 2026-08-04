using System.Text.Json;
using GuruAI.API.Enums;

namespace GuruAI.API.DTOs.Import;

public class ContentImportDto
{
    public string Title { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public JsonElement Body { get; set; }

    public int OrderNumber { get; set; }

    public int StartPage { get; set; }

    public int EndPage { get; set; }

    public string GetBodyString()
    {
        return Body.ValueKind switch
        {
            JsonValueKind.String => Body.GetString() ?? string.Empty,
            JsonValueKind.Array or JsonValueKind.Object => JsonSerializer.Serialize(Body),
            JsonValueKind.Number => Body.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => string.Empty,
        };
    }
}