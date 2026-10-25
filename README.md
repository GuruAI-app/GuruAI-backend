# 🎓 GuruAI Backend API

Backend REST API untuk aplikasi **GuruAI** — platform pembelajaran berbasis buku panduan guru digital untuk mata pelajaran Informatika SMP Kelas 7.

Dibangun menggunakan **ASP.NET Core (.NET 10)** dengan database **PostgreSQL**, dan di-deploy di VPS menggunakan **Systemd + Nginx**.

> 📄 Untuk dokumentasi endpoint lengkap (request/response), lihat file **[specs.yaml](../../infrastructures/specs.yaml)**.  
> Anda bisa membuka `specs.yaml` di [Swagger Editor](https://editor.swagger.io/) untuk tampilan interaktif.

---

## 🚀 Tech Stack

| Komponen | Teknologi |
|----------|-----------|
| Framework | ASP.NET Core Minimal API (.NET 10) |
| Database | PostgreSQL |
| ORM | Entity Framework Core 10 |
| PDF Parser | UglyToad.PdfPig |
| Web Server | Kestrel + Nginx (Reverse Proxy) |
| Process Manager | Systemd (Linux VPS) |

---

## 📁 Struktur Folder

```
GuruAI.API/
├── BookParser/             # CLI Parser PDF buku ke JSON
│   ├── Parser/             # Logic parsing (PdfBookParser, IPdfBookParser)
│   ├── Services/           # Orkestrasi parsing (BookParserService)
│   └── Program.cs          # Entry point BookParser CLI
├── Data/
│   └── AppDbContext.cs     # Konfigurasi Entity Framework & DbContext
├── DTOs/
│   └── Import/             # Data Transfer Object untuk proses import seed
├── Enums/
│   ├── SectionType.cs      # Enum tipe section
│   └── ContentType.cs      # Enum tipe konten
├── Migrations/             # File migrasi database (auto-generated EF Core)
├── Models/
│   ├── Chapter.cs          # Model entitas Bab
│   ├── Section.cs          # Model entitas Sub-bab
│   └── Content.cs          # Model entitas Isi Materi
├── Seed/
│   └── bab1.json           # Data seed hasil parsing PDF Bab 1
├── Services/
│   ├── ISeedImporter.cs    # Interface SeedImporter
│   └── SeedImporter.cs     # Logic import seed JSON → database
├── appsettings.json        # Konfigurasi koneksi database & environment
├── Program.cs              # Entry point API & definisi semua endpoint
├── infrastructures/
│   ├── specs.yaml          # OpenAPI 3.0 specification (untuk frontend dev)
│   └── docs.md             # Dokumentasi endpoint lengkap
└── README.md               # File ini
```

---

## 🗄️ Struktur Data

### Hierarki

```
Chapter (Bab)
└── Section (Sub-Bab)           [1 Chapter → Banyak Sections]
    └── Content (Isi Materi)    [1 Section → Banyak Contents]
```

### Contoh Nyata

```
📘 Bab 1 - Berpikir Komputasional
├── 📂 Section: Pendahuluan            (type: Overview)
├── 📂 Section: Aktivitas Pembelajaran  (type: LearningActivity)
│   ├── 📄 "Berpikir komputasional adalah..." (Paragraph)
│   ├── 📄 "- Dekomposisi\n- Pola\n- Abstraksi" (BulletList)
│   └── 📄 ...
└── 📂 Section: Refleksi               (type: Reflection)
```

---

## 🎨 Panduan UI untuk Frontend Developer

### Nilai Enum `sectionType`

| Nilai | Keterangan | Warna/Ikon yang Disarankan |
|-------|------------|---------------------------|
| `Overview` | Pendahuluan / Gambaran Umum | 🔵 Biru |
| `LearningPreparation` | Persiapan & Prasyarat Pembelajaran | 🟡 Kuning |
| `LearningActivity` | Aktivitas Pembelajaran Inti | 🟢 Hijau |
| `Assessment` | Asesmen & Penilaian | 🟠 Oranye |
| `Reflection` | Refleksi Pembelajaran | 🟣 Ungu |
| `Resource` | Pengayaan & Sumber Daya | 🔷 Cyan |
| `Other` | Tipe lainnya | ⚫ Abu-abu |

---

### Rendering Berdasarkan `contentType`

Field `contentType` menentukan **komponen UI** yang digunakan untuk menampilkan setiap konten.

---

#### `Paragraph`
Teks biasa, tampilkan sebagai paragraf.
```jsx
<p className="content-paragraph">{content.body}</p>
```

---

#### `BulletList`
Daftar poin. Field `body` berisi teks dengan pemisah `\n`, setiap item diawali `- `.
```jsx
<ul className="content-bullet">
  {content.body
    .split("\n")
    .filter(item => item.trim())
    .map((item, i) => (
      <li key={i}>{item.replace(/^-\s*/, "")}</li>
    ))
  }
</ul>
```

---

#### `NumberedList`
Daftar bernomor. Field `body` berisi teks dengan pemisah `\n`.
```jsx
<ol className="content-numbered">
  {content.body
    .split("\n")
    .filter(item => item.trim())
    .map((item, i) => (
      <li key={i}>{item.replace(/^\d+\.\s*/, "")}</li>
    ))
  }
</ol>
```

---

#### `Table`
Data tabel dalam format Markdown (kolom dipisahkan oleh `|`).
```jsx
const rows = content.body
  .split("\n")
  .filter(row => row.trim() && !row.match(/^\|[-| ]+\|$/)); // hapus baris separator

<table className="content-table">
  <tbody>
    {rows.map((row, i) => (
      <tr key={i}>
        {row.split("|").filter(c => c.trim()).map((cell, j) =>
          i === 0
            ? <th key={j}>{cell.trim()}</th>
            : <td key={j}>{cell.trim()}</td>
        )}
      </tr>
    ))}
  </tbody>
</table>
```

---

#### `Quote`
Kutipan penting atau callout box.
```jsx
<blockquote className="content-quote">
  <p>{content.body}</p>
</blockquote>
```

---

#### `Image`
Gambar atau ilustrasi. Field `body` berisi URL atau path gambar.
```jsx
<figure className="content-image">
  <img src={content.body} alt={content.title || "Ilustrasi"} />
  {content.title && <figcaption>{content.title}</figcaption>}
</figure>
```

---

### Komponen Universal `ContentRenderer` (React/JSX)

Salin komponen ini langsung ke project frontend Anda:

```jsx
// components/ContentRenderer.jsx
export default function ContentRenderer({ content }) {
  const body = content.body || "";

  switch (content.contentType) {
    case "Paragraph":
      return <p className="content-paragraph">{body}</p>;

    case "BulletList":
      return (
        <ul className="content-bullet">
          {body.split("\n").filter(Boolean).map((item, i) => (
            <li key={i}>{item.replace(/^-\s*/, "")}</li>
          ))}
        </ul>
      );

    case "NumberedList":
      return (
        <ol className="content-numbered">
          {body.split("\n").filter(Boolean).map((item, i) => (
            <li key={i}>{item.replace(/^\d+\.\s*/, "")}</li>
          ))}
        </ol>
      );

    case "Quote":
      return (
        <blockquote className="content-quote">
          <p>{body}</p>
        </blockquote>
      );

    case "Image":
      return (
        <figure className="content-image">
          <img src={body} alt={content.title || "Ilustrasi"} />
          {content.title && <figcaption>{content.title}</figcaption>}
        </figure>
      );

    case "Table": {
      const rows = body
        .split("\n")
        .filter(row => row.trim() && !row.match(/^\|[-| ]+\|$/));
      return (
        <div className="content-table-wrapper">
          <table className="content-table">
            <tbody>
              {rows.map((row, i) => (
                <tr key={i}>
                  {row.split("|").filter(c => c.trim()).map((cell, j) =>
                    i === 0
                      ? <th key={j}>{cell.trim()}</th>
                      : <td key={j}>{cell.trim()}</td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      );
    }

    default:
      return <p>{body}</p>;
  }
}
```

**Cara penggunaan:**
```jsx
// Di halaman detail bab
{chapter.sections.map(section => (
  <div key={section.id} className={`section section-${section.type.toLowerCase()}`}>
    <h2>{section.title}</h2>
    {section.contents.map(content => (
      <ContentRenderer key={content.id} content={content} />
    ))}
  </div>
))}
```

---

## ⚙️ Menjalankan Secara Lokal

### Prasyarat
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) aktif di port 5432

### Langkah-Langkah

```bash
# 1. Clone repository ini

# 2. Sesuaikan connection string di appsettings.json:
#    "DefaultConnection": "Host=localhost;Port=5432;Database=guruai;Username=postgres;Password=YOUR_PASSWORD"

# 3. Jalankan migrasi (buat tabel otomatis):
dotnet ef database update

# 4. Jalankan aplikasi:
dotnet run

# API tersedia di: http://localhost:5043

# 5. Import data seed (hanya pertama kali):
#    POST http://localhost:5043/import/seed
```

---

## 🚢 Deploy ke VPS (Systemd + Nginx)

### 1. Publish di Komputer Lokal
```bash
dotnet publish -c Release -o ./publish
```

### 2. Upload ke VPS
```bash
scp -P [SSH_PORT] -r ./publish/* root@[IP_VPS]:/var/www/guruai
```

### 3. Buat Systemd Service
```bash
sudo nano /etc/systemd/system/guruai.service
```

Isi dengan konfigurasi:
```ini
[Unit]
Description=GuruAI Backend .NET Web API
After=network.target

[Service]
WorkingDirectory=/var/www/guruai
ExecStart=/usr/bin/dotnet /var/www/guruai/GuruAI.API.dll
Restart=always
RestartSec=10
Environment=DOTNET_CLI_TELEMETRY_OPTOUT=1
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5000

[Install]
WantedBy=multi-user.target
```

### 4. Aktifkan dan Jalankan
```bash
sudo systemctl daemon-reload
sudo systemctl enable guruai.service
sudo systemctl start guruai.service
sudo systemctl status guruai.service
```

### 5. Setup Nginx (Reverse Proxy)
```bash
sudo nano /etc/nginx/sites-available/guruai
```

```nginx
server {
    listen 80;
    server_name faridpens.my.id;

    location / {
        proxy_pass         http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header   Upgrade $http_upgrade;
        proxy_set_header   Connection keep-alive;
        proxy_set_header   Host $host;
        proxy_cache_bypass $http_upgrade;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
    }
}
```

```bash
sudo ln -s /etc/nginx/sites-available/guruai /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl restart nginx
```

### 6. Import Data Seed di VPS
```bash
curl -X POST http://localhost:5000/import/seed
```

### Update Setelah Ada Perubahan Kode
```bash
# Di laptop
dotnet publish -c Release -o ./publish
scp -P [SSH_PORT] -r ./publish/* root@faridpens.my.id:/var/www/guruai

# Di VPS
sudo systemctl restart guruai.service
```

---

## 🔍 Cek Log Aplikasi di VPS

```bash
# Lihat log realtime
sudo journalctl -fu guruai.service

# Lihat 20 baris log terakhir
sudo journalctl -u guruai.service | tail -n 20
```

---

## 📄 Lihat Juga

- **[specs.yaml](../../infrastructures/specs.yaml)** — OpenAPI 3.0 spec, bisa dibuka di [Swagger Editor](https://editor.swagger.io/)
- **[docs.md](../../infrastructures/docs.md)** — Dokumentasi endpoint dengan contoh request & response lengkap
