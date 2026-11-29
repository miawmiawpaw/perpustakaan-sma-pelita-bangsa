# Audit Program — Pelita Pustaka (PerpustakaanPelitaBangsa)

Tanggal: 26 November 2026 · Branch: `figma-redesign` (diaudit di commit `37c6343`) · Sifat: audit saja, tanpa perubahan kode.

> **Status dokumen:** bagian 1–10 adalah catatan audit apa adanya, kondisi **sebelum** perbaikan. Perbaikannya, temuan yang masih terbuka, skor sesudah perbaikan, dan kesimpulan terbaru ada di bagian "Status perbaikan" paling bawah.

---

## 0. Persiapan dan batasan

**Skill yang tersedia dan relevan:** `code-review`, `security-review`, `ponytail-audit`, `impeccable` (audit UI), `superpowers:systematic-debugging`, `superpowers:verification-before-completion`. Tidak ada skill khusus C#/.NET atau WinForms, jadi audit memakai pengetahuan engineering umum, analyzer .NET, dan pengukuran langsung. Instruksi project: `README.md`, `design.md`, `CHANGELOG.md`. Tidak ada `AGENTS.md` atau `CLAUDE.md` di project.

**Yang tidak bisa dilakukan, dan alasannya:**

| Tidak dilakukan | Alasan |
|---|---|
| Reproduksi runtime bug hapus buku di SQL Server (F-01) | Uji di database asli (walau di dalam transaksi yang di-rollback) ditolak oleh pengaman lingkungan. Bukti diambil dari kode ditambah konfigurasi FK yang dibaca langsung dari database. |
| Klik manual setiap tombol di aplikasi | Tidak ada otomasi UI interaktif. UI diperiksa lewat kode, screenshot 31–45, test UI (`ViewTests`, `RepaintTests`), dan harness pengukur yang membangun layar asli. |
| Uji screen reader (Narrator/NVDA) | Tidak tersedia di lingkungan ini. Aksesibilitas dinilai dari properti `AccessibleName`/`AccessibleRole`/`TabStop` di kode. |

---

## 1. Executive Summary

**Penilaian umum: Needs Improvement.**

Aplikasinya rapi untuk tugas kuliah: struktur jelas, tampilan konsisten mengikuti Figma, 65 test lulus, build tanpa warning, dan tidak ada paket rentan. Alur inti (login, katalog, pinjam, kembali, laporan) berjalan, dan pengukuran tidak menemukan kebocoran memori atau handle GDI.

**Kekuatan**
- Login aman: PBKDF2-SHA256 100.000 iterasi, salt acak, `FixedTimeEquals`, query SQL berparameter, dan login gagal-tertutup kalau database mati.
- Konsep PBO terlihat jelas: `Pengguna` abstrak → `Siswa`/`Pustakawan` dengan `AmbilMenu()` polimorfik, dan model memakai enkapsulasi.
- UI konsisten: token warna terpusat (`Theme.cs`), skala DPI, mode gelap, empty state, toast, dan konfirmasi sebelum hapus.
- Ada test unit, test UI, dan test repaint, lengkap dengan jam yang bisa diganti di test (`HariIni`).

**Kelemahan utama**
1. **Sinkronisasi SQL Server ↔ file txt rapuh.** Satu error database diam-diam mematikan mode database. Setelah itu perubahan hanya ditulis ke txt, lalu hilang saat aplikasi dibuka lagi (F-01, F-02).
2. **Aksesibilitas keyboard kurang.** Tautan seperti "Keluar akun", "Ganti siswa", dan "← Kembali ke katalog" tidak bisa dicapai dengan Tab (A-01).
3. **Setiap aksi menyimpan ulang seluruh data** ke database, satu koneksi per baris, di UI thread (P-01).

**Risiko terbesar:** menghapus buku yang punya riwayat peminjaman memicu kehilangan data diam-diam (F-01).

---

## 2. Project Architecture

| Item | Temuan |
|---|---|
| Jenis aplikasi | Desktop, WinForms (`OutputType=WinExe`) |
| Platform | .NET 10 (`net10.0-windows`), SDK 11.0.100, C# dengan `Nullable` + `ImplicitUsings` |
| Dependensi | `Microsoft.Data.SqlClient` 6.1.2. Test: xUnit 2.9.3, coverlet |
| Penyimpanan | SQL Server Express (`.\SQLEXPRESS`, DB `pbo_perpustakaan`, 3 tabel) ditambah cadangan `buku.txt` / `transaksi.txt` |
| Konfigurasi | Env var `PERPUSTAKAAN_SQLSERVER_CONNECTION` (opsional), flag CLI `--reset-demo`, `--gallery`, `--test`, dan hook env khusus build Debug |
| Entry point | `Program.Main` → `MainForm` |

**Lapisan (sesuai kode, bukan asumsi):**

```
Program ──► MainForm (shell: login, sidebar, workspace, navigasi)
              │  AppSession (service + user + navigate + toast)
              ▼
        Forms/Views/*View : AppView   ◄── Controls/* (BrutalPanel, BrutalButton, tabel, tile)
              │ memanggil langsung
              ▼
        Services/PerpustakaanService  (state in-memory + aturan bisnis + persistensi)
              │                 │
              ▼                 ▼
   Services/DatabaseHelper   File txt (buku.txt, transaksi.txt)
     (static, SQL Server)
        Models/* (Buku, Transaksi, Pengguna/Siswa/Pustakawan, ProfilPengguna, MenuItem)
```

**Kualitas arsitektur.** Pembagian folder sudah masuk akal, tapi ada tiga hal yang perlu dicatat:
- `PerpustakaanService` memegang tiga tanggung jawab sekaligus: state, aturan bisnis, dan sinkronisasi dua penyimpanan. Akibatnya bagian paling rawan (sinkronisasi) tercampur dengan logika yang paling sering diuji.
- `DatabaseHelper` berbentuk `static`, sehingga jalur SQL tidak bisa diuji tanpa database. Satu-satunya titik suntik adalah `HapusBukuDb`.
- View memanggil service dan membaca `DaftarBuku`/`DaftarTransaksi` secara langsung. Untuk aplikasi seukuran ini masih wajar, dan tidak perlu diganti ke MVVM/MVP.

---

## 3. Functionality Report

Bukti: ✔ = terbukti (kode dan pengukuran/data), ◐ = terbukti dari analisis kode tapi belum direproduksi saat runtime, ○ = potensi.

| ID | Lokasi | Temuan | Dampak | Severity | Bukti | Rekomendasi |
|---|---|---|---|---|---|---|
| F-01 | `PerpustakaanService.HapusBukuAman` (`Services/PerpustakaanService.cs:199-217`) + FK `fk_transaksi_buku ON DELETE CASCADE` | Buku yang punya riwayat dihapus dari DB, dan DB ikut menghapus riwayatnya (CASCADE). Riwayat itu masih ada di memori, jadi `SimpanSemua()` mencoba meng-upsert transaksinya. `INSERT` gagal karena FK, `catch` diam-diam menyetel `DatabaseAktif = false`, dan sejak itu semua perubahan hanya ditulis ke txt. Saat aplikasi dibuka lagi, data dimuat dari DB lalu **menimpa txt**, sehingga semua perubahan sesudah penghapusan hilang. | Kehilangan data transaksi tanpa pesan apa pun. | **CRITICAL** | ◐ FK CASCADE dicek langsung di DB (`sys.foreign_keys`). Contoh pemicu: hapus BK-004 (tersedia, punya riwayat TRX-002/TRX-004). | Jangan hapus riwayat: blokir hapus buku yang punya transaksi, atau ganti FK jadi `NO ACTION` dan arsipkan bukunya. Lalu tangani F-02. |
| F-02 | `SimpanSemua` (`PerpustakaanService.cs:134-150`), `MuatData` (`:84-132`) | Semua error DB pada saat simpan ditelan (`catch { DatabaseAktif = false; }`). Pengguna tidak diberi tahu, tidak ada percobaan ulang, dan tidak ada antrean sinkronisasi. Saat start, data DB menimpa txt. Ini sudah tercatat di README sebagai keterbatasan #5. | Perubahan yang dibuat saat DB bermasalah hilang di sesi berikutnya. | HIGH | ◐ | Tampilkan peringatan saat mode DB mati. Simpan per transaksi bisnis dalam satu `SqlTransaction`. Kalau DB gagal, tolak aksinya, jangan diam-diam pindah ke txt. |
| F-03 | `SimpanSemua` | Tidak memakai transaksi SQL: buku dan transaksi ditulis satu per satu. Kalau gagal di tengah, sebagian data sudah tersimpan dan sebagian belum. | Data DB tidak konsisten. | MEDIUM | ◐ | Satu koneksi dan satu `SqlTransaction` per operasi (pola ini sudah ada di `ResetDemo`). |
| F-04 | `DialogTambahBuku.Simpan` (`Forms/DialogTambahBuku.cs:134`) | Karakter `|` dicek di kode/judul/penulis/rak, tapi **tidak di kategori** (combo bisa diketik bebas). | Baris `buku.txt` bergeser kolom dan rusak saat dimuat dari file. | MEDIUM | ✔ (kode) | Tambahkan `kategori` ke pengecekan `|`, atau validasi di `PerpustakaanService.TambahBuku/UbahBuku`. |
| F-05 | `UbahBuku` (`PerpustakaanService.cs:185-197`) | Tidak ada validasi di service. Judul kosong bisa masuk kalau dipanggil selain dari dialog. | Validasi hanya ada di UI. | LOW | ✔ | Pindahkan validasi wajib ke service, seperti `TambahBuku`. |
| F-06 | `KembalikanBuku` (`:259-281`), `AmbilStatistik` (`:355-360`) | Denda disimpan sebagai teks di status (`"Dikembalikan (Denda: Rp 3.000)"`) lalu diurai lagi untuk total. Status pinjam juga dicek dengan `StartsWith("Dipinjam")`. | Rapuh terhadap perubahan teks atau format angka. Laporan bisa salah tanpa error. | MEDIUM | ✔ | Simpan `denda` (angka) dan `status` (enum/kode) sebagai kolom terpisah. |
| F-07 | `Buku.Tersedia` vs `DaftarTransaksi` | Ketersediaan disimpan dua kali: sebagai flag di buku dan sebagai status di transaksi aktif. Tidak ada yang mengecek keduanya tetap sama. | Bisa tidak sinkron setelah edit file atau error parsial (F-03). | MEDIUM | ○ | Hitung `Tersedia` dari transaksi aktif, atau cek konsistensinya saat memuat. |
| F-08 | `SirkulasiView.KartuPengembalian` (`Forms/Views/SirkulasiView.cs:199-206`) | Combo "Kondisi buku saat diterima" tampil, tapi nilainya **tidak dipakai** sama sekali. | Petugas mengira kondisi buku tercatat padahal tidak. | MEDIUM | ✔ | Simpan nilainya, atau hapus combo-nya. Pilihan desain sebelumnya memang menyederhanakan "kondisi". |
| F-09 | `LoginView` (`Forms/Views/LoginView.cs:111`) vs `DatabaseHelper.Autentikasi` (`Services/DatabaseHelper.cs:81-83`) | Placeholder bertuliskan "NIS atau username", padahal autentikasi hanya mencari `username`. Alya (NIS 11240) username-nya `siswa`, jadi login pakai NIS gagal. | Siswa bingung dan login gagal. | MEDIUM | ✔ (data demo) | Cari dengan `WHERE username=@u OR nis=@u`, atau ganti teks placeholder. |
| F-10 | `DetailBukuView.StatusPanel` (`Forms/Views/DetailBukuView.cs:150`) | Tombol selalu bertuliskan "Lagi dipinjam siswa lain", walaupun peminjamnya siswa yang sedang login (mis. Alya membuka BK-001). | Pesan menyesatkan. | LOW | ✔ | Bandingkan NIS peminjam aktif dengan `Ctx.Profil.Nis`. |
| F-11 | `MuatData` + `ResolveFilePath` (`:52-67`) | File txt dicari di folder kerja dulu. Saat `dotnet run`, folder kerja = folder project, jadi file yang ter-commit di git ikut ditimpa dari DB (ini penyebab `buku.txt` sempat berubah). Masih ada juga fallback ke folder `JAVA/`. | Data demo di repo berubah tanpa disengaja, dan jalur file ambigu. | LOW | ✔ (diamati sesi ini) | Pakai satu lokasi data yang tetap, mis. `%LOCALAPPDATA%` atau `AppContext.BaseDirectory`. Hapus fallback `JAVA`. |
| F-12 | `UiHelper` (`Helpers/UiHelper.cs:11-132`), `Theme.Changed`, `BrutalButton.IsHovered`, `Pengguna.DaftarBuku/DaftarTransaksi` | Kode mati: `GetBookColor`, `CreateBookCover`, `CreateThumbnail`, `CreateRoundedRectanglePath` (±120 baris) tidak dipanggil di mana pun. `Theme.Changed` hanya dipakai test. | Beban baca dan perawatan. | LOW | ✔ (grep) | Hapus. |
| F-13 | 49 warning analyzer (`AnalysisLevel=latest-recommended`) | Sebagian besar kosmetik (CA1859, CA1822). Yang relevan: **CA1305**, karena `DateTime.ToString("yyyy-MM-dd")` tanpa `InvariantCulture` (`DemoData.cs:37`, `PerpustakaanService.cs:252,272,310`), dan `DateTime.TryParse` tanpa culture (`LaporanView.cs:73`, `PinjamankuView.cs:162`). | Pada Windows dengan kalender non-Gregorian (mis. th-TH), tanggal tersimpan salah tahun. | LOW | ✔ (analyzer) | Tambahkan `CultureInfo.InvariantCulture` di format dan parse tanggal penyimpanan. |
| F-14 | `Program.RunSelfCheck` | `--test` memakai `throw new Exception` (CA2201). Kalau DB aktif, self-check juga menimpa txt lewat `MuatData`. | Self-check ikut mengubah data. | INFO | ✔ | Cukup andalkan project xUnit. |

**Yang sudah berjalan baik:** validasi kuota 3 buku, larangan meminjam buku yang sama dua kali, larangan hapus buku yang sedang dipinjam, perhitungan denda dan batas kembali (diuji `PeminjamanTests`), ID transaksi `max+1`, dan pencarian/filter katalog dengan paginasi.

---

## 4. UI/UX Report

**Visual design.** Konsisten dan terasa profesional. Hierarki judul (Display 44/34/22) jelas, palet terbatas dengan aksen yang bermakna (biru = aktif, kuning = perhatian, pink = dipinjam/terlambat, mint = sukses), dan jarak 28/20/14 dipakai konsisten. Kontras teks utama lulus WCAG AA (dihitung): muted di atas krem 6,76:1, putih di atas biru 5,09:1, ink di atas mint 12,76:1, ink di atas pink 7,05:1, muted mode gelap 12,02:1.

**Usability dan alur.** Alur petugas di Meja sirkulasi berupa tiga langkah yang jelas, tombol "Catat" baru aktif setelah data lengkap, ada peringatan terlambat dan denda sebelum menyimpan, dan hapus buku punya konfirmasi dengan default "No". Empty state, toast sukses, dan pesan error (banner pink) semuanya ada.

| ID | Lokasi | Masalah | Dampak | Rekomendasi | Prioritas |
|---|---|---|---|---|---|
| A-01 | `UiKit.Link` (`Controls/UiKit.cs:39-45`), dipakai di: "Keluar akun" (`Sidebar.cs:68`), "← Kembali ke katalog" (`DetailBukuView.cs:28`), "Ganti siswa/buku/pinjaman" (`SirkulasiView.cs:102,122,195`; `DialogPinjamBuku.cs:79`), "Reset" (`KatalogView.cs:135`), "Lihat semua" (`AppView.cs:83`), ✕ toast (`Tiles.cs:207`) | Tautan berupa `Label` + `Click`, tanpa `TabStop` dan tanpa respons tombol Enter. | Pengguna keyboard **tidak bisa logout** dan tidak bisa mengganti siswa yang sudah dipilih. | Buat `Link` dari `BrutalButton` flat atau `LinkLabel` (bisa difokus, Enter/Spasi). | HIGH |
| A-02 | `KatalogView.Opsi` (`KatalogView.cs:184-192`) | Opsi filter (kategori, ketersediaan) berupa `Label` dengan role RadioButton, tapi tidak bisa difokus. | Filter tidak bisa dipakai dari keyboard (chip kategori di atas masih bisa). | Pakai `BrutalButton` flat atau `RadioButton`. | MEDIUM |
| A-03 | `BrutalTextBox` (`Controls/BrutalTextBox.cs:23-31`) | `TextBox` di dalamnya tidak punya `AccessibleName`, dan label di atasnya tidak terhubung. | Screen reader hanya membaca "edit". | Set `_box.AccessibleName` dari label atau placeholder. | MEDIUM |
| A-04 | `BrutalButton` (`Controls/BrutalButton.cs:15-24`) | Kontrol custom tanpa `AccessibleRole = PushButton`. | Tidak diumumkan sebagai tombol. | Set `AccessibleRole` di constructor. | LOW |
| A-05 | `BrutalButton.OnPaint` (`:86-92`) | Penanda fokus hanya garis titik 1 px berwarna sama dengan teks. | Fokus sulit terlihat. | Garis 2 px atau perubahan bayangan saat fokus. | LOW |
| A-06 | Tombol nonaktif (`BrutalButton.cs:77-82`), teks kuning di hero login (`LoginView.cs:74`) | Kontras tombol nonaktif 1,49:1. Teks kuning 11 px di atas biru 4,0:1 (di bawah 4,5:1). | Sulit dibaca. Tombol nonaktif dikecualikan WCAG, tapi teksnya tetap perlu terbaca. | Naikkan alpha teks nonaktif. Pakai putih untuk teks kecil di hero. | LOW |
| A-07 | `ToastCard` (`Tiles.cs:220`) | Info sukses (mis. ID transaksi) hanya muncul di toast yang hilang dalam 5 detik. | Informasi bisa terlewat. | Perpanjang waktunya, atau tampilkan juga di riwayat (sudah ada di tabel Sirkulasi). | LOW |
| U-01 | Footer `MainForm.Footer` (`MainForm.cs:215-224`) | "Butuh bantuan? Tanya petugas ↗" tampak seperti tautan tapi tidak bisa diklik. | Affordance palsu. | Hapus panahnya atau beri aksi. | LOW |
| U-02 | Banner tip filter Katalog (`InfoBanner.WithWidth`, `Tiles.cs:155`) | Lebar teks selalu dikurangi `S(40)` walaupun tidak ada glyph, jadi teks terbungkus terlalu sempit. | Kosmetik. | Kurangi lebar hanya bila ada glyph. | LOW |
| U-03 | `Theme.Fonts` | Font Space Grotesk/Inter belum dibundel, jadi tampil dengan Segoe UI. | Kurang setia ke Figma. | Tambahkan font OFL ke `assets/fonts`. | LOW |
| U-04 | Dokumentasi: `screenshots/45_petugas_gelap_1024.png`, `Draft PBO [Kel1].md` | Screenshot 45 masih menampilkan layar placeholder "Segera hadir". Draft laporan masih memakai screenshot 01–30 (UI lama). | Laporan UAS tidak cocok dengan aplikasi. | Ambil ulang screenshot 45 dan perbarui draft. | MEDIUM (untuk UAS) |
| U-05 | Seluruh view (`AppView.Rebuild`) | Klik filter, tab, atau Enter membangun ulang seluruh halaman: 220–320 ms (lihat §5). | Jeda kecil yang terasa saat klik. | Lihat P-02. | LOW |

---

## 5. Performance Report

**Pengukuran** (mesin ini, 125% DPI, Release, DB lokal aktif kecuali disebut lain):

| Skenario | Hasil |
|---|---|
| Konstruktor service (koneksi DB + muat data) | 498 ms |
| `--test` (start + 5 koneksi/auth), DB aktif | 1,5 s |
| `--test`, DB tidak terjangkau | 3,3 s (UI thread menunggu timeout koneksi) |
| Bangun + gambar ulang satu layar (median 35 kali, lebar 1300) | Katalog 321 ms · Sirkulasi 221 ms · Laporan 270 ms |
| Kebocoran setelah 35 kali bangun ulang per layar | GDI 50→55 (Katalog), 62→62, 62→62; USER 25→25; memori managed stabil (578→580 KB) → **tidak ada kebocoran** |
| Repaint per langkah scroll (diukur di sesi perbaikan kedip) | 476 → 69 setelah perbaikan `37c6343` |

| ID | Lokasi | Temuan | Jenis | Severity |
|---|---|---|---|---|
| P-01 | `SimpanSemua` (`PerpustakaanService.cs:142-143`), `DatabaseHelper.SimpanBuku/SimpanTransaksi` | Setiap aksi (pinjam, kembali, ubah) meng-upsert **semua** buku dan **semua** transaksi, satu koneksi per baris. Sekarang 16 round-trip per aksi, dan jumlahnya tumbuh O(n) seiring data, semuanya di UI thread. | Terbukti (kode), dampak waktu belum diukur | MEDIUM |
| P-02 | `AppView.Rebuild` | Satu klik filter atau tab membuat ulang seluruh kontrol halaman (±130 kontrol) → 220–320 ms. | Terukur | LOW |
| P-03 | `Theme.Fonts.Body/Display` | Setiap pemanggilan membuat objek `Font` baru yang tidak pernah di-dispose. Pengukuran menunjukkan handle stabil (dibersihkan GC), jadi bukan kebocoran, hanya alokasi berulang. | Terukur, tidak bermasalah | INFO |
| P-04 | `LoginView.Masuk`, `MainForm` ctor | Akses DB sinkron di UI thread. Saat DB mati, jendela tidak merespons selama timeout (3 s per percobaan). | Terukur | LOW |
| P-05 | `DialogTambahBuku` (`:84,104`) | Gambar preview lama tidak di-dispose. Foto yang sudah disalin tetap tertinggal kalau dialog dibatalkan. | Kode | LOW |

Kueri DB tidak bermasalah untuk skala ini (tabel kecil, ada indeks di `transaksi.kode_buku`). Tidak ada `async`, dan untuk aplikasi seukuran ini memang belum perlu, kecuali untuk P-04.

---

## 6. Security & Reliability Report

**Yang sudah baik (terbukti di kode):** hash password PBKDF2 + salt 16 byte (`DatabaseHelper.cs:55-56`), perbandingan waktu-konstan (`:91`), seluruh query berparameter (tidak ada celah SQL injection), login gagal-tertutup (`:95-98`, diverifikasi `--test` saat DB mati), tidak ada deserialisasi berbahaya (format txt dipisah `|`), dan `dotnet list package --vulnerable` bersih.

| ID | Lokasi | Temuan | Severity |
|---|---|---|---|
| S-01 | `EnsureUsersTable` (`DatabaseHelper.cs:34-38`) + `DemoData` | Database kosong otomatis diisi akun `admin/admin` dan `siswa/siswa`. Untuk demo UAS ini sengaja, tapi di sekolah sungguhan akan jadi password default. | MEDIUM (bila dipakai sungguhan) |
| S-02 | `Autentikasi` (`:85` vs `:93`) | Pesan berbeda untuk username yang tidak ada dan password salah, sehingga keberadaan username bisa ditebak. | LOW |
| S-03 | `Autentikasi` (`:97`), `TestKoneksi` (`:125`) | `ex.Message` (nama server, detail jaringan) ditampilkan ke pengguna di layar login. | LOW |
| S-04 | `LoginView.Masuk` | Tidak ada batas percobaan login. | LOW (aplikasi desktop lokal) |
| S-05 | `MainForm.BuatView`, `PerpustakaanService` | Otorisasi hanya di lapisan UI (menu dan tombol per peran). Service tidak mengecek peran pemanggil. | LOW (satu proses, tanpa API) |
| S-06 | Connection string default | `TrustServerCertificate=True`. Wajar untuk SQL Express lokal, tapi tidak untuk server jaringan. | INFO |
| R-01 | F-01, F-02, F-03 | Risiko keandalan terbesar adalah sinkronisasi dua penyimpanan (lihat §3). | CRITICAL/HIGH |
| R-02 | `SimpanDaftarBuku/Transaksi` (`PerpustakaanService.cs:158-168`) | `File.WriteAllLines` langsung menimpa file. Kalau aplikasi crash di tengah penulisan, txt bisa rusak. | LOW |
| R-03 | Global | Tidak ada handler `Application.ThreadException` / `UnhandledException`. Exception tak terduga (mis. disk penuh saat simpan) menutup aplikasi dengan dialog bawaan .NET. | LOW |

---

## 7. Testing Results

| Test | Status | Hasil | Keterangan |
|---|---|---|---|
| `dotnet --version` | ✅ | 11.0.100 | |
| `dotnet build` (Debug) | ✅ | 0 warning, 0 error | Setelah folder `bin/obj` dibersihkan |
| `dotnet build -c Release` + `AnalysisLevel=latest-recommended` | ⚠️ | 0 error, 49 warning | Lihat F-13 |
| `dotnet test` | ✅ | 65/65 lulus (5 s) | Model, service, aturan tanggal, tema, skala, UI, repaint |
| `dotnet list package --vulnerable` | ✅ | Tidak ada | |
| `dotnet list package --outdated` | ℹ️ | SqlClient 6.1.2 → 7.1.2 | Bukan masalah keamanan |
| Self-check `--test`, DB aktif | ✅ | Semua cek lulus, 1,5 s | Dijalankan dari salinan output, bukan file project |
| Self-check `--test`, DB mati | ✅ | Fallback file + login gagal-tertutup, 3,3 s | |
| Harness bangun ulang layar ×40 | ✅ | Tidak ada kebocoran GDI/USER/memori | Katalog, Sirkulasi, Laporan |
| Konfigurasi FK di DB (read-only) | ✅ | `fk_transaksi_buku` = CASCADE | Dasar bukti F-01 |
| Reproduksi F-01 di DB | ⛔ | Tidak dijalankan | Ditolak pengaman lingkungan (menyentuh DB asli) |
| Klik manual semua kontrol, screen reader | ⛔ | Tidak dijalankan | Lihat §0 |
| Edge case dari test yang ada | ✅ | Kuota, pinjam ganda, buku tidak ada, hapus buku dipinjam, denda, tanggal tidak valid, nama panjang, sel tabel terpotong | `ServiceTests`, `ReviewFixTests`, `PeminjamanTests` |

**Celah test:** tidak ada test integrasi SQL (jalur F-01/F-02/F-03 sama sekali tidak teruji), dan tidak ada test untuk validasi `|` di kategori (F-04).

---

## 8. Severity Classification

| Severity | Terbukti | Dugaan / potensi |
|---|---|---|
| CRITICAL | — | F-01 (◐ bukti kode + FK, belum direproduksi) |
| HIGH | A-01 | F-02 (◐) |
| MEDIUM | F-04, F-06, F-08, F-09, A-02, A-03, U-04, P-01 | F-03 (◐), F-07 (○), S-01 (bila dipakai sungguhan) |
| LOW | F-05, F-10, F-11, F-12, F-13, A-04–A-07, U-01–U-03, U-05, P-02, P-04, P-05, S-02–S-05, R-02, R-03 | |
| INFO | F-14, P-03, S-06, paket outdated | |

---

## 9. Overall Score

| Aspek | Score | Alasan |
|---|---:|---|
| Functionality | 74/100 | Alur inti lengkap dan teruji, tapi ada jalur kehilangan data (F-01), kontrol palsu (F-08), dan login NIS yang tidak sesuai teks (F-09). |
| Code Quality | 72/100 | File kecil, nama konsisten, enkapsulasi, `Nullable` aktif, build bersih. Minus: kode mati, status disimpan sebagai teks, validasi hanya di UI. |
| Architecture | 64/100 | Lapisan jelas dan polimorfisme tepat guna. Minus: service gemuk, DB helper statis yang tidak bisa diuji, dan desain dua penyimpanan dengan sinkronisasi lemah. |
| UI/UX | 74/100 | Visual konsisten dan setia ke Figma, dengan state lengkap. Minus besar di aksesibilitas keyboard (A-01, A-02), plus beberapa affordance palsu. |
| Performance | 76/100 | Tidak ada kebocoran (terukur), scroll sudah mulus. Minus: simpan O(n) per aksi di UI thread, dan bangun ulang 220–320 ms. |
| Security | 75/100 | Hash, query berparameter, dan gagal-tertutup sudah benar. Minus: akun default otomatis, enumerasi username, detail error ditampilkan. |
| Reliability | 55/100 | Error DB ditelan diam-diam, tanpa transaksi, tulis file tidak atomik, tanpa handler exception global. |
| Testing | 68/100 | 65 test lulus dan cakupan logika bagus, tapi jalur SQL (yang paling berisiko) tidak teruji sama sekali. |

---

## 10. Prioritized Improvement Roadmap

**Priority 1 — Critical Fixes**
1. F-01: blokir hapus buku yang punya riwayat (atau ganti FK dari CASCADE ke NO ACTION/arsip), dan tambahkan test-nya. — *Small*
2. F-02/F-03: simpan per operasi dalam satu `SqlTransaction`. Kalau DB gagal, tampilkan error dan jangan diam-diam pindah mode. — *Medium*

**Priority 2 — Core Improvements**
3. A-01/A-02: jadikan `UiKit.Link` dan opsi filter bisa difokus dan diaktifkan dengan keyboard. — *Small*
4. F-09: login dengan username **atau** NIS (atau ganti teks placeholder). — *Small*
5. F-04 + F-05: validasi `|` dan field wajib di service, beserta test. — *Small*
6. F-08: simpan kondisi buku atau hapus combo-nya. — *Small*
7. U-04: perbarui screenshot 45 dan `Draft PBO [Kel1].md` untuk UAS. — *Small*
8. Tambahkan test integrasi SQL opsional (dilewati bila DB tidak ada) untuk pinjam/kembali/hapus. — *Medium*

**Priority 3 — Optimization**
9. P-01: simpan hanya baris yang berubah, bukan semua data. — *Small* (setelah poin 2)
10. F-06/F-07: kolom `denda` angka dan status sebagai kode; `Tersedia` dihitung dari transaksi. — *Medium* (perlu migrasi skema)
11. F-11/R-02: satu lokasi data tetap, dan tulis ke file sementara lalu `File.Replace`. — *Small*
12. F-12/F-13: hapus kode mati, tambahkan `InvariantCulture` di tanggal penyimpanan. — *Small*
13. R-03: handler exception global yang mencatat log dan menampilkan pesan ramah. — *Small*

**Priority 4 — Polish**
14. A-03–A-06: `AccessibleName` untuk input, `AccessibleRole` untuk tombol, penanda fokus 2 px, kontras teks nonaktif. — *Small*
15. F-10, U-01, U-02: teks status untuk peminjam sendiri, footer tanpa panah palsu, lebar banner. — *Small*
16. U-03: bundel font Space Grotesk dan Inter. — *Small*
17. P-02: perbarui hanya grid saat filter berubah. — *Medium* (opsional, manfaatnya kecil)
18. S-01–S-03: akun awal tanpa password default untuk penggunaan nyata, satu pesan login generik, dan detail error hanya di log. — *Small*

---

## Status perbaikan

| Item | Status | Perubahan |
|---|---|---|
| F-01 | ✅ Diperbaiki | `HapusBukuAman` menolak buku yang punya riwayat. Baris DB dihapus dulu, baru memori. Kalau DB gagal, buku tetap ada. |
| F-02 | ✅ Diperbaiki | `SimpanSemua` diganti `Simpan(...)`: kalau DB gagal, perubahan di memori dikembalikan, aksi ditolak dengan pesan, dan `DatabaseAktif` tidak dimatikan diam-diam. |
| F-03 | ✅ Diperbaiki | `DatabaseHelper.SimpanPerubahan` menulis hanya baris yang berubah, dalam satu `SqlTransaction` (sekaligus menyelesaikan P-01). |
| Test | ✅ | `DataSafetyTests` (7 test). Total 72/72 lulus. |
| A-01, A-02 | ✅ Diperbaiki | `UiKit.Link` memakai `LinkLabel` (Tab + Enter); opsi filter Katalog ikut. Urutan Tab: sidebar lalu konten. Test: `Layar_TeksYangBisaDiklikBisaDifokus`. |
| F-09 | ✅ Diperbaiki | Login dengan username atau NIS (username didahulukan). |
| F-04, F-05 | ✅ Diperbaiki | `ValidasiBuku` di service untuk tambah dan ubah, termasuk `|` di kategori. |
| F-08 | ✅ Diperbaiki | Kondisi buku disimpan (`kondisi_kembali`, kolom ke-9 txt), tampil di Laporan dan Pinjamanku. |
| U-04 | ✅ Diperbaiki | Screenshot 45 diambil ulang; Draft PBO memakai screenshot 31–45 dan hasil uji terbaru. |
| Test SQL | ✅ | `SqlServerTests` (3 test, opt-in) lulus di database uji `pbo_perpustakaan_test`. Total 94/94. |
| P-01 | ✅ Diperbaiki | Sudah selesai di Priority 1 (`SimpanPerubahan`). |
| F-06 | ✅ Diperbaiki | `Transaksi.Denda` (angka) + kolom `denda`; status hanya "Dipinjam"/"Dikembalikan". Data lama dibaca otomatis. |
| F-07 | ✅ Diperbaiki | `SelaraskanKetersediaan()` saat muat: `Tersedia` = tidak ada pinjaman aktif. |
| F-11 | ✅ Diperbaiki | File cadangan selalu di folder aplikasi; fallback ke folder `JAVA/` dihapus. |
| R-02 | ✅ Diperbaiki | `TulisAtomik`: tulis `.tmp` lalu rename. |
| F-12 | ✅ Sebagian | Helper sampul lama, `Theme.Changed`, dan `BrutalButton.IsHovered` dihapus. `Pengguna.DaftarBuku/DaftarTransaksi` dipertahankan karena bagian dari desain kelas PBO. |
| F-13 | ✅ Diperbaiki | Tanggal penyimpanan memakai `InvariantCulture` (`PerpustakaanService.Tgl`). |
| R-03 | ✅ Diperbaiki | `Application.ThreadException` + `UnhandledException` → pesan + `error.log`. |
| Temuan baru | ✅ Diperbaiki | Sel tabel tinggi 0 setelah rebuild (isi tabel hilang), label header putih, sorotan fokus sidebar saat jendela dibuka. Ditemukan saat verifikasi di layar. |
| Test | ✅ | 102/102 lulus (termasuk 3 test SQL). |
| A-03 | ✅ Diperbaiki | `AccessibleName` pada kotak input (label atau placeholder). |
| A-04 | ✅ Diperbaiki | `BrutalButton` ber-`AccessibleRole.PushButton` dengan nama = teks tombol. Pengecekan di aplikasi yang berjalan menunjukkan peran saja belum cukup: tombol baru bisa diaktifkan alat bantu setelah diberi objek aksesibilitas dengan aksi default "Tekan" (diuji di `AksesibilitasTests`). |
| A-05 | ✅ Diperbaiki | Cincin fokus 2 px putus-putus. |
| A-06 | ✅ Diperbaiki | Tombol nonaktif ≥ 4,5:1 (diuji di kedua mode); teks kuning kecil di atas biru diganti putih. Placeholder di mode gelap masih redup (warna sistem). |
| A-07 | ⏭ Tidak diubah | Toast tetap 5 detik; info penting juga ada di tabel/riwayat. |
| F-10 | ✅ Diperbaiki | "Lagi kamu pinjam · cek Pinjamanku" untuk peminjam sendiri. |
| U-01, U-02 | ✅ Diperbaiki | Footer tanpa panah; lebar teks banner tanpa ikon. |
| U-03 | ✅ Diperbaiki | Font Space Grotesk dan Inter dibundel (OFL). Simbol yang tidak ada di font tetap tergambar lewat fallback GDI+ (dicek). |
| P-02 | ⏭ Dilewati | Atas keputusan pengguna: manfaat kecil setelah kedip hilang. |
| S-01 | ✅ Sebagian | Akun demo tetap (kebutuhan UAS); layar login memberi peringatan selama password admin bawaan. Belum ada fitur kelola akun. |
| S-02, S-03 | ✅ Diperbaiki | Pesan login seragam; detail error database hanya di `error.log`. |
| S-04, S-05, S-06 | ⏭ Tidak diubah | Bukan bagian roadmap (LOW/INFO untuk aplikasi desktop lokal). |
| Test | ✅ | 110/110 lulus (termasuk 4 test SQL). |

### Perbaikan setelah audit (di luar roadmap)

| Perubahan | Keterangan |
|---|---|
| Kembali dari Detail | Tautan "← Kembali", Esc, atau Alt+← kembali ke layar asal di posisi scroll yang sama. Pencarian, filter, dan halaman Katalog bertahan selama sesi. |
| Meja sirkulasi dengan keyboard atau pemindai | Hasil tunggal langsung terpilih, fokus pindah siswa → buku → tombol Catat, Enter mencatat. Setelah mencatat, fokus kembali ke kotak siswa. Dicoba dengan ketikan sungguhan di aplikasi. |
| Preferensi diingat | Mode gelap, ukuran dan posisi jendela, serta peran terakhir di login (`pengaturan.json`). File rusak atau posisi di luar layar memakai pengaturan bawaan. |
| Bug klik kartu buku | Klik pada sampul, judul, dan teks kartu tidak membuka Detail (hanya pinggir dan tombol). Sudah diperbaiki, ada test-nya. |
| Bahasa | Sapaan "lo" diganti "kamu" di seluruh teks aplikasi. |
| Test | 116 test (112 lulus, 4 test SQL dilewati bila `PERPUSTAKAAN_TEST_SQLSERVER` tidak diisi; semuanya lulus saat diisi). |

### Masih terbuka

| ID | Kondisi |
|---|---|
| P-04 | Login dan start masih sinkron di UI thread; jendela membeku ±3 detik bila SQL Server mati. |
| P-05 | Gambar preview di dialog Tambah/Ubah buku tidak di-dispose, dan foto yang sudah disalin tertinggal bila dialog dibatalkan. |
| S-04 | Belum ada batas percobaan login. |
| S-05, S-06 | Tidak diubah (LOW/INFO untuk aplikasi desktop lokal). |
| F-14 | `--test` masih memakai `throw new Exception` (INFO). |
| Paket | `Microsoft.Data.SqlClient` 6.1.2 (terbaru 7.1.2); bukan masalah keamanan. |
| Placeholder mode gelap | Teks placeholder kotak input masih redup (warna sistem Windows). |

### Skor sesudah perbaikan

Penilaian ulang oleh penulis dokumen, bukan audit independen kedua. Skor "sebelum" ada di bagian 9.

| Aspek | Sebelum | Sesudah | Alasan |
|---|---:|---:|---|
| Functionality | 74 | 88 | Jalur kehilangan data, kontrol palsu, dan login NIS sudah beres; denda dan ketersediaan konsisten. |
| Code Quality | 72 | 80 | Kode mati dihapus, validasi di service, denda angka. Masih ada beberapa warning analyzer kosmetik. |
| Architecture | 64 | 70 | Simpan atomik dan teruji; `PerpustakaanService` masih memegang banyak tanggung jawab dan `DatabaseHelper` masih statis. |
| UI/UX | 74 | 88 | Keyboard, aksesibilitas, font Figma, navigasi kembali, dan alur pemindai. Belum diuji dengan screen reader sungguhan. |
| Performance | 76 | 80 | Simpan hanya baris yang berubah. P-04 (UI membeku saat DB mati) masih terbuka. |
| Security | 75 | 80 | Pesan login seragam, detail error hanya di log, peringatan akun demo. Belum ada batas percobaan login atau kelola akun. |
| Reliability | 55 | 85 | Aksi dibatalkan bila DB gagal, simpan dalam transaksi, tulis file atomik, handler error global. |
| Testing | 68 | 85 | 116 test termasuk test SQL di database uji dan test perilaku UI. |

## Kesimpulan

**Sebelum perbaikan: Needs Improvement. Sesudah perbaikan: Ready for Use** untuk demo dan penilaian UAS, dengan catatan di bawah.

Tiga masalah terbesar dari audit (kehilangan data saat hapus buku, error database yang ditelan diam-diam, dan tautan yang tidak bisa dipakai dengan keyboard) sudah diperbaiki dan teruji. Untuk pemakaian sungguhan di sekolah, masih perlu: fitur kelola akun dan ganti password (akun demo masih bawaan), batas percobaan login, memindahkan akses database ke luar UI thread (P-04), dan uji dengan screen reader sungguhan.
