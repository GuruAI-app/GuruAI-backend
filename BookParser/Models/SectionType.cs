using System.Text.Json.Serialization;

namespace GuruAI.BookParser.Models;

/// <summary>
/// Tipe bagian sesuai dengan mapping yang ditentukan.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SectionType
{
    Overview,
    LearningPreparation,
    LearningActivity,
    Assessment,
    Reflection,
    Resource,
    Other
}
