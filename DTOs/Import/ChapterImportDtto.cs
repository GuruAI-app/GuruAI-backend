namespace GuruAI.API.DTOs.Import;

public class ChapterImportDto
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int OrderNumber { get; set; }

    public int EstimatedHours { get; set; }

    public List<SectionImportDto> Sections { get; set; } = [];
}