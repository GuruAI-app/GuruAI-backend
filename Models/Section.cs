using GuruAI.API.Enums;
using System.ComponentModel.DataAnnotations;

namespace GuruAI.API.Models;

public class Section
{
    public int Id { get; set; }

    public int ChapterId { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    public SectionType Type { get; set; }

    public int OrderNumber { get; set; }

    public Chapter Chapter { get; set; } = null!;

    public ICollection<Content> Contents { get; set; } = new List<Content>();
}