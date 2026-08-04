# GuruAI.API

Repository ini berisi backend GuruAI dan juga project `BookParser` untuk mengonversi PDF Buku Panduan Guru Koding dan Kecerdasan Artifisial (KKA) Kelas VII menjadi file JSON.

## BookParser

`BookParser` adalah aplikasi C# yang membaca file PDF dan menghasilkan file seed:

```text
Seed/bab1.json
```

### Lokasi

- Project BookParser: `BookParser/`
- README BookParser: `BookParser/README.md`

### Menjalankan

Dari folder root `d:\guruai\backend\GuruAI.API` jalankan:

```powershell
dotnet run --project BookParser\BookParser.csproj
```

Jika ingin menggunakan PDF lain:

```powershell
dotnet run --project BookParser\BookParser.csproj "d:\path\ke\file.pdf"
```

### Catatan

- Output JSON akan ditulis ke `Seed/bab1.json`.
- `BookParser` menggunakan `UglyToad.PdfPig`.
- `README.md` ini berada di root `GuruAI.API`, sedangkan dokumentasi khusus parser ada di `BookParser/README.md`.

## Menggunakan hasil seed di aplikasi

Setelah `Seed/bab1.json` dibuat, jalankan backend API dan panggil endpoint:

```http
POST /import/seed
```

Endpoint ini akan membaca `Seed/bab1.json` dan menyimpan chapter, section, dan content ke database PostgreSQL.
