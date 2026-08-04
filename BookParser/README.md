# BookParser

BookParser adalah aplikasi C# untuk membaca PDF Buku Panduan Guru Koding dan Kecerdasan Artifisial (KKA) Kelas VII dan menghasilkan file JSON `Seed/bab1.json`.

## Struktur

- `Models/` - model data untuk serialisasi JSON
- `Parser/` - kode ekstraksi PDF dan parsing
- `Services/` - layanan penulisan keluaran JSON
- `Output/` - konfigurasi lokasi output
- `Program.cs` - titik masuk aplikasi

## Cara menjalankan

Dari folder `d:\guruai\backend\GuruAI.API\BookParser`:

```powershell
cd d:\guruai\backend\GuruAI.API\BookParser
dotnet run
```

Atau dari root proyek `d:\guruai\backend\GuruAI.API`:

```powershell
dotnet run --project BookParser\BookParser.csproj
```

## Input PDF

Secara default, BookParser akan mencari file PDF berikut:

```text
..\KKA_BG_KLS_7.pdf
```

Jika ingin menggunakan PDF lain, jalankan dengan parameter path:

```powershell
dotnet run --project BookParser\BookParser.csproj "d:\path\ke\file.pdf"
```

## Output JSON

Output JSON akan ditulis ke:

```text
Seed\bab1.json
```

## Catatan

- Program menggunakan `UglyToad.PdfPig` untuk membaca PDF.
- JSON dihasilkan dengan `System.Text.Json` dan `WriteIndented=true`.
- Pastikan file PDF tersedia di lokasi yang benar sebelum menjalankan.
