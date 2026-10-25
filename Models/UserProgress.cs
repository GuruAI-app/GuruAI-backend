namespace GuruAI.API.Models;

/// <summary>
/// Menyimpan progress belajar pengguna berdasarkan Device ID.
/// </summary>
public class UserProgress
{
    public int Id { get; set; }

    /// <summary>
    /// ID unik perangkat pengguna (dari Flutter: Platform.operatingSystem + deviceInfo).
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Bab terakhir yang dibuka oleh pengguna.
    /// </summary>
    public int? LastChapterId { get; set; }

    public Chapter? LastChapter { get; set; }

    /// <summary>
    /// Bagian (Section) terakhir yang dibuka oleh pengguna.
    /// </summary>
    public int? LastSectionId { get; set; }

    public Section? LastSection { get; set; }

    /// <summary>
    /// Persentase progress keseluruhan (0-100).
    /// </summary>
    public int ProgressPercentage { get; set; } = 0;

    /// <summary>
    /// Waktu terakhir pengguna mengakses konten.
    /// </summary>
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;
}
