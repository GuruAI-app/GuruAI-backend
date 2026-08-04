using System.Text;
using System.Text.RegularExpressions;
using GuruAI.BookParser.Models;
using UglyToad.PdfPig;

namespace GuruAI.BookParser.Parser;

/// <summary>
/// Parser PDF untuk mengekstrak bab dan mengubahnya menjadi struktur data JSON.
/// </summary>
public sealed class PdfBookParser : IPdfBookParser
{
    private static readonly Dictionary<string, SectionType> SectionTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Pendahuluan", SectionType.Overview },
        { "Keterkaitan Materi", SectionType.LearningPreparation },
        { "Konsep dan Keterampilan Prasyarat", SectionType.LearningPreparation },
        { "Strategi Pembelajaran", SectionType.LearningPreparation },
        { "Aktivitas Pembelajaran", SectionType.LearningActivity },
        { "Asesmen", SectionType.Assessment },
        { "Refleksi", SectionType.Reflection },
        { "Pengayaan", SectionType.Resource },
        { "Selain itu", SectionType.Other }
    };

    private static readonly Dictionary<string, ContentType> ContentTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Paragraf", ContentType.Paragraph },
        { "Bullet", ContentType.BulletList },
        { "Nomor", ContentType.NumberedList },
        { "Tabel", ContentType.Table },
        { "Gambar", ContentType.Image },
        { "Catatan penting", ContentType.Quote }
    };

    public Task<BookSeed> ParseChapterAsync(string pdfPath, int chapterNumber = 1, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(pdfPath))
        {
            throw new FileNotFoundException("PDF file tidak ditemukan.", pdfPath);
        }

        using var document = PdfDocument.Open(pdfPath);
        var pages = document.GetPages()
            .Select(page => new PageContent(page.Number, page.Text ?? string.Empty))
            .ToList();

        var chapterPages = SelectChapterPages(pages, chapterNumber);
        var chapterLines = chapterPages.SelectMany(page => page.Lines.Select(line => new PageLine(line, page.PageNumber)))
            .Where(line => !string.IsNullOrWhiteSpace(line.Text))
            .ToList();

        if (!chapterLines.Any())
        {
            throw new InvalidOperationException($"Bab {chapterNumber} tidak ditemukan dalam PDF.");
        }

        var seed = new BookSeed
        {
            Title = ExtractChapterTitle(chapterLines),
            Description = string.Empty,
            OrderNumber = chapterNumber,
            EstimatedHours = 16,
            CoverImage = string.Empty,
            Sections = ParseSections(chapterLines)
        };

        return Task.FromResult(seed);
    }

    public Task<BookSeed> ParseChapterByPageRangeAsync(string pdfPath, int startPage, int endPage, int chapterNumber = 1, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(pdfPath))
        {
            throw new FileNotFoundException("PDF file tidak ditemukan.", pdfPath);
        }

        using var document = PdfDocument.Open(pdfPath);
        var totalPages = document.NumberOfPages;
        var clampedStart = Math.Max(1, startPage);
        var clampedEnd = Math.Min(totalPages, endPage);

        Console.WriteLine($"[PageRange] Membaca halaman {clampedStart} s/d {clampedEnd} (total halaman PDF: {totalPages})");

        var pages = Enumerable.Range(clampedStart, clampedEnd - clampedStart + 1)
            .Select(pageNum => document.GetPage(pageNum))
            .Select(page => new PageContent(page.Number, page.Text ?? string.Empty))
            .ToList();

        var chapterLines = pages
            .SelectMany(page => page.Lines.Select(line => new PageLine(line, page.PageNumber)))
            .Where(line => !string.IsNullOrWhiteSpace(line.Text))
            .ToList();

        if (!chapterLines.Any())
        {
            throw new InvalidOperationException($"Tidak ada konten yang ditemukan pada halaman {clampedStart}-{clampedEnd}.");
        }

        var seed = new BookSeed
        {
            Title = ExtractChapterTitleFromRange(chapterLines, chapterNumber),
            Description = string.Empty,
            OrderNumber = chapterNumber,
            EstimatedHours = 16,
            CoverImage = string.Empty,
            Sections = ParseSections(chapterLines)
        };

        return Task.FromResult(seed);
    }

    private static string ExtractChapterTitleFromRange(List<PageLine> lines, int chapterNumber)
    {
        // Coba cari heading "BAB X" atau "Bab X"
        var pattern = $@"\bBAB\s*{chapterNumber}\b|\bBab\s*{chapterNumber}\b";
        var chapterHeading = lines.FirstOrDefault(line => Regex.IsMatch(line.Text, pattern, RegexOptions.IgnoreCase));
        if (chapterHeading != null)
        {
            var headingText = NormalizeText(chapterHeading.Text);
            var titleText = Regex.Replace(headingText, $@"\bBAB\s*{chapterNumber}\b", string.Empty, RegexOptions.IgnoreCase).Trim();
            titleText = Regex.Replace(titleText, @"^\d+\s*", string.Empty).Trim();
            titleText = Regex.Replace(titleText, @"\bPanduan Khusus\b.*", string.Empty, RegexOptions.IgnoreCase).Trim();

            if (!string.IsNullOrWhiteSpace(titleText)
                && !TryGetSectionHeading(titleText, out _)
                && !Regex.IsMatch(titleText, @"^(Daftar|Gambar|Tabel|ix)", RegexOptions.IgnoreCase))
            {
                return NormalizeHeading(titleText);
            }

            var nextLine = lines.SkipWhile(line => line != chapterHeading).Skip(1).FirstOrDefault();
            titleText = NormalizeText(nextLine?.Text ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(titleText)
                && !TryGetSectionHeading(titleText, out _)
                && !Regex.IsMatch(titleText, @"^(Daftar|Gambar|Tabel|ix)", RegexOptions.IgnoreCase))
            {
                return NormalizeHeading(titleText);
            }
        }

        return $"BAB {chapterNumber}";
    }

    private static List<SectionSeed> ParseSections(List<PageLine> lines)
    {
        var sections = new List<SectionSeed>();
        SectionSeed? currentSection = null;
        int sectionOrder = 0;
        int contentOrder = 0;

        void StartSection(string title)
        {
            var sectionType = GetSectionType(title);
            currentSection = new SectionSeed
            {
                Title = title,
                Description = string.Empty,
                Type = sectionType,
                OrderNumber = ++sectionOrder
            };
            sections.Add(currentSection);
            contentOrder = 0;
        }

        void AddContent(ContentSeed content)
        {
            if (currentSection == null)
            {
                StartSection("Pendahuluan");
            }
            content.OrderNumber = ++contentOrder;
            currentSection!.Contents.Add(content);
        }

        void FlushParagraph(List<string> paragraphLines, PageLine pageLine)
        {
            if (!paragraphLines.Any())
            {
                return;
            }

            var text = string.Join(" ", paragraphLines.Select(NormalizeText)).Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            foreach (var paragraph in SplitTextIntoParagraphs(text))
            {
                AddContent(new ContentSeed
                {
                    Title = string.Empty,
                    ContentType = ContentType.Paragraph,
                    Body = paragraph,
                    StartPage = pageLine.PageNumber,
                    EndPage = pageLine.PageNumber
                });
            }

            paragraphLines.Clear();
        }

        void FlushList(List<string> items, ContentType listType, PageLine pageLine)
        {
            if (!items.Any())
            {
                return;
            }
            AddContent(new ContentSeed
            {
                Title = string.Empty,
                ContentType = listType,
                Body = items.Select(NormalizeText).Where(i => !string.IsNullOrWhiteSpace(i)).ToArray(),
                StartPage = pageLine.PageNumber,
                EndPage = pageLine.PageNumber
            });
            items.Clear();
        }

        var paragraphLines = new List<string>();
        var listItems = new List<string>();
        var activeListType = ContentType.Paragraph;

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            var text = NormalizeText(line.Text);
            if (string.IsNullOrWhiteSpace(text))
            {
                FlushParagraph(paragraphLines, line);
                FlushList(listItems, activeListType, line);
                activeListType = ContentType.Paragraph;
                continue;
            }

            if (TryGetSectionHeading(text, out var sectionTitle))
            {
                FlushParagraph(paragraphLines, line);
                FlushList(listItems, activeListType, line);
                activeListType = ContentType.Paragraph;
                StartSection(sectionTitle);
                continue;
            }

            if (IsTableLine(text))
            {
                FlushParagraph(paragraphLines, line);
                FlushList(listItems, activeListType, line);
                activeListType = ContentType.Paragraph;
                var table = ParseTable(lines, index, out var consumed);
                AddContent(new ContentSeed
                {
                    Title = string.Empty,
                    ContentType = ContentType.Table,
                    Body = table,
                    StartPage = line.PageNumber,
                    EndPage = lines[Math.Min(lines.Count - 1, index + consumed - 1)].PageNumber
                });
                index += consumed - 1;
                continue;
            }

            if (IsImageCaption(text))
            {
                FlushParagraph(paragraphLines, line);
                FlushList(listItems, activeListType, line);
                activeListType = ContentType.Paragraph;
                AddContent(new ContentSeed
                {
                    Title = string.Empty,
                    ContentType = ContentType.Image,
                    Body = new ImageData { Caption = text, Image = string.Empty },
                    StartPage = line.PageNumber,
                    EndPage = line.PageNumber
                });
                continue;
            }

            if (IsQuoteLine(text))
            {
                FlushParagraph(paragraphLines, line);
                FlushList(listItems, activeListType, line);
                activeListType = ContentType.Paragraph;
                AddContent(new ContentSeed
                {
                    Title = string.Empty,
                    ContentType = ContentType.Quote,
                    Body = text,
                    StartPage = line.PageNumber,
                    EndPage = line.PageNumber
                });
                continue;
            }

            if (TryParseListLine(text, out var itemText, out var itemType))
            {
                FlushParagraph(paragraphLines, line);
                if (activeListType != itemType)
                {
                    FlushList(listItems, activeListType, line);
                    activeListType = itemType;
                }
                listItems.Add(itemText);
                continue;
            }

            if (activeListType != ContentType.Paragraph)
            {
                FlushList(listItems, activeListType, line);
                activeListType = ContentType.Paragraph;
            }

            paragraphLines.Add(text);
        }

        if (paragraphLines.Any())
        {
            FlushParagraph(paragraphLines, lines.Last());
        }

        if (listItems.Any())
        {
            FlushList(listItems, activeListType, lines.Last());
        }

        return sections;
    }

    private static bool TryGetSectionHeading(string text, out string sectionTitle)
    {
        var normalizedText = NormalizeText(text);
        var candidate = NormalizeHeading(normalizedText);

        foreach (var key in SectionTypeMap.Keys)
        {
            if (string.Equals(candidate, key, StringComparison.OrdinalIgnoreCase)
                || candidate.StartsWith(key + " ", StringComparison.OrdinalIgnoreCase)
                || Regex.IsMatch(candidate, $"\b{Regex.Escape(key)}\b", RegexOptions.IgnoreCase))
            {
                sectionTitle = key;
                return true;
            }
        }

        sectionTitle = string.Empty;
        return false;
    }

    private static string NormalizeHeading(string text)
    {
        var normalized = text.Trim();
        normalized = Regex.Replace(normalized, "^[A-Z]\\.\\s*", string.Empty, RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, "^\\d+[\\.\\)]\\s*", string.Empty);
        normalized = Regex.Replace(normalized, "^\\([A-Z]\\)\\s*", string.Empty, RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"\bBAB\b.*", string.Empty, RegexOptions.IgnoreCase);
        return normalized.Trim();
    }

    private static string NormalizeRawText(string text)
    {
        var normalized = text.Replace("\r", " ").Replace("\n", " ");
        normalized = Regex.Replace(normalized, @"([0-9])(?=[A-Za-z])", "$1 ");
        normalized = Regex.Replace(normalized, @"([A-Za-z])(?=[0-9])", "$1 ");
        normalized = Regex.Replace(normalized, @"(?<=[a-z])(?=[A-Z])", " ");
        normalized = Regex.Replace(normalized, @"([A-Z])\.(?=[A-Z])", "$1. ");
        normalized = Regex.Replace(normalized, @"\s+", " ");
        return normalized.Trim();
    }

    private static IReadOnlyList<string> SplitRawTextIntoLines(string rawText)
    {
        if (string.IsNullOrEmpty(rawText))
        {
            return Array.Empty<string>();
        }

        var normalized = NormalizeRawText(rawText);
        var parts = Regex.Split(normalized, @"(?=(?:\bA\.?\s*Pendahuluan\b|\bB\.?\s*Keterkaitan Materi\b|\bC\.?\s*Konsep dan Keterampilan Prasyarat\b|\bD\.?\s*Kerangka Pembelajaran\b|\bE\.?\s*Apersepsi\b|\bF\.?\s*Formatif Awal\b|\bPeta Materi\b|\bTujuan Pembelajaran\b|\bAlokasi Waktu Pembelajaran\b|\bPanduan Khusus\b|\bBAB\b|\bBab\b|\bDaftar Isi\b|\bDaftar Gambar\b|\bDaftar Tabel\b|\bKata Pengantar\b|\bPrakata\b))");
        return parts
            .Select(part => NormalizeText(part))
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .ToList();
    }

    private static IEnumerable<string> SplitTextIntoParagraphs(string text)
    {
        var normalized = NormalizeText(text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Array.Empty<string>();
        }

        var sentences = Regex.Split(normalized, @"(?<=[.!?;:])\s+")
            .Select(NormalizeText)
            .Where(part => part.Length > 0)
            .ToList();

        if (sentences.Count > 1)
        {
            return sentences;
        }

        if (normalized.Length <= 320)
        {
            return new[] { normalized };
        }

        var chunks = new List<string>();
        var currentChunk = new StringBuilder();
        foreach (var word in normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (currentChunk.Length > 0 && currentChunk.Length + word.Length + 1 > 320)
            {
                var chunk = currentChunk.ToString().Trim();
                if (chunk.Length > 0)
                {
                    chunks.Add(chunk);
                }
                currentChunk.Clear();
            }

            if (currentChunk.Length > 0)
            {
                currentChunk.Append(' ');
            }

            currentChunk.Append(word);
        }

        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString().Trim());
        }

        return chunks.Where(chunk => chunk.Length > 0).ToList();
    }

    private static SectionType GetSectionType(string title)
        => SectionTypeMap.TryGetValue(title.Trim(), out var type) ? type : SectionType.Other;

    private static string ExtractChapterTitle(List<PageLine> lines)
    {
        var chapterHeading = lines.FirstOrDefault(line => Regex.IsMatch(line.Text, @"\bBAB\s*1\b|\bBAB\s*I\b", RegexOptions.IgnoreCase));
        if (chapterHeading != null)
        {
            var headingText = NormalizeText(chapterHeading.Text);
            var titleText = Regex.Replace(headingText, @"\bBAB\s*(?:1|I)\b", string.Empty, RegexOptions.IgnoreCase).Trim();
            titleText = Regex.Replace(titleText, @"^\d+\s*", string.Empty).Trim();
            titleText = Regex.Replace(titleText, @"\bPanduan Khusus\b.*", string.Empty, RegexOptions.IgnoreCase).Trim();

            if (!string.IsNullOrWhiteSpace(titleText)
                && !TryGetSectionHeading(titleText, out _)
                && !Regex.IsMatch(titleText, @"^(Daftar|Gambar|Tabel|ix)", RegexOptions.IgnoreCase))
            {
                return NormalizeHeading(titleText);
            }

            var nextLine = lines.SkipWhile(line => line != chapterHeading).Skip(1).FirstOrDefault();
            titleText = NormalizeText(nextLine?.Text ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(titleText)
                && !TryGetSectionHeading(titleText, out _)
                && !Regex.IsMatch(titleText, @"^(Daftar|Gambar|Tabel|ix)", RegexOptions.IgnoreCase))
            {
                return NormalizeHeading(titleText);
            }
        }

        return "BAB 1";
    }

    private static bool TryParseListLine(string text, out string itemText, out ContentType listType)
    {
        itemText = text;
        listType = ContentType.Paragraph;

        var bulletMatch = Regex.Match(text, @"^(?:[-•*]|[a-zA-Z]\.|\d+[\).])\s*(.+)$");
        if (bulletMatch.Success)
        {
            itemText = bulletMatch.Groups[1].Value.Trim();
            listType = Regex.IsMatch(text, @"^\d+[\).]") ? ContentType.NumberedList : ContentType.BulletList;
            return true;
        }

        return false;
    }

    private static bool IsTableLine(string text)
    {
        if (text.Contains("|") || Regex.IsMatch(text, @"\s{2,}"))
        {
            return true;
        }

        return false;
    }

    private static TableData ParseTable(List<PageLine> lines, int startIndex, out int consumed)
    {
        var rows = new List<List<string>>();
        consumed = 0;

        for (var index = startIndex; index < lines.Count; index++)
        {
            var normalized = NormalizeText(lines[index].Text);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                break;
            }

            if (!IsTableLine(normalized))
            {
                break;
            }

            rows.Add(ParseTableRow(normalized));
            consumed++;
        }

        if (rows.Count < 2)
        {
            consumed = 1;
            return new TableData { Headers = rows.FirstOrDefault() ?? new List<string>() };
        }

        return new TableData
        {
            Headers = rows.First(),
            Rows = rows.Skip(1).ToList()
        };
    }

    private static List<string> ParseTableRow(string text)
    {
        if (text.Contains("|"))
        {
            return text.Split('|').Select(cell => NormalizeText(cell)).Where(cell => cell.Length > 0).ToList();
        }

        return Regex.Split(text, @"\s{2,}").Select(NormalizeText).Where(cell => cell.Length > 0).ToList();
    }

    private static bool IsImageCaption(string text)
        => text.StartsWith("Gambar", StringComparison.OrdinalIgnoreCase);

    private static bool IsQuoteLine(string text)
        => text.StartsWith("Catatan penting", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Catatan", StringComparison.OrdinalIgnoreCase);

    private static string NormalizeText(string text)
        => Regex.Replace(text, "\\s+", " ").Trim();

    private static List<PageContent> SelectChapterPages(List<PageContent> pages, int chapterNumber)
    {
        var chapterPattern = $"\\bBAB\\s*{chapterNumber}\\b|\\bBAB\\s*{ToRoman(chapterNumber)}\\b";
        var candidates = pages.Where(page => Regex.IsMatch(page.RawText, chapterPattern, RegexOptions.IgnoreCase)).ToList();
        if (!candidates.Any())
        {
            throw new InvalidOperationException($"Tidak dapat menemukan awal bab {chapterNumber}.");
        }

        var startPage = candidates.FirstOrDefault(page => !IsNavigationPage(page))?.PageNumber
            ?? candidates.First().PageNumber;

        var endPage = pages.SkipWhile(page => page.PageNumber <= startPage)
            .FirstOrDefault(page => Regex.IsMatch(page.RawText, $"\\bBAB\\s*{chapterNumber + 1}\\b|\\bBAB\\s*{ToRoman(chapterNumber + 1)}\\b", RegexOptions.IgnoreCase))?.PageNumber;

        return pages.Where(page => page.PageNumber >= startPage && (endPage == null || page.PageNumber < endPage)).ToList();
    }

    private static bool IsNavigationPage(PageContent page)
    {
        var lowerText = page.RawText.ToLowerInvariant();
        return lowerText.Contains("daftar isi")
            || lowerText.Contains("daftar gambar")
            || lowerText.Contains("daftar tabel")
            || lowerText.Contains("kata pengantar")
            || lowerText.Contains("prakata")
            || lowerText.Contains("glosarium")
            || lowerText.Contains("daftar pustaka")
            || lowerText.Contains("indeks");
    }

    private static string ToRoman(int number)
    {
        var map = new Dictionary<int, string>
        {
            { 1000, "M" },
            { 900, "CM" },
            { 500, "D" },
            { 400, "CD" },
            { 100, "C" },
            { 90, "XC" },
            { 50, "L" },
            { 40, "XL" },
            { 10, "X" },
            { 9, "IX" },
            { 5, "V" },
            { 4, "IV" },
            { 1, "I" }
        };

        var result = string.Empty;
        foreach (var pair in map)
        {
            while (number >= pair.Key)
            {
                result += pair.Value;
                number -= pair.Key;
            }
        }

        return result;
    }

    private sealed class PageContent
    {
        public PageContent(int pageNumber, string rawText)
        {
            PageNumber = pageNumber;
            RawText = rawText;
        }

        public int PageNumber { get; }
        public string RawText { get; }
        public IReadOnlyList<string> Lines => SplitRawTextIntoLines(RawText);
    }

    private sealed class PageLine
    {
        public PageLine(string text, int pageNumber)
        {
            Text = text;
            PageNumber = pageNumber;
        }

        public string Text { get; }
        public int PageNumber { get; }
    }
}
