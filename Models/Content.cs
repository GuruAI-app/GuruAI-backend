using GuruAI.API.Enums;
using Pgvector;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GuruAI.API.Models;

public class Content
{
    public int Id { get; set; }

    public int SectionId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public ContentType ContentType { get; set; }

    public int OrderNumber { get; set; }

    public Section Section { get; set; } = null!;
    public int StartPage { get; set; }

    public int EndPage { get; set; }

    public Vector? Embedding { get; set; }
}