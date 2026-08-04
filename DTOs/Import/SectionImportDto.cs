using GuruAI.API.Enums;

namespace GuruAI.API.DTOs.Import;

public class SectionImportDto
{
    public string Title { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public int OrderNumber { get; set; }

    public List<ContentImportDto> Contents { get; set; } = [];
}