namespace GuruAI.API.Models;

/// <summary>
/// Mencatat setiap bagian (section) yang telah selesai dibaca oleh pengguna secara permanen.
/// </summary>
public class UserVisitedSection
{
    public int Id { get; set; }

    /// <summary>
    /// ID perangkat pengguna.
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Bagian (Section) yang sudah dikunjungi.
    /// </summary>
    public int SectionId { get; set; }

    public Section? Section { get; set; }

    /// <summary>
    /// Kapan bagian ini pertama kali ditandai selesai/dikunjungi.
    /// </summary>
    public DateTime VisitedAt { get; set; } = DateTime.UtcNow;
}
