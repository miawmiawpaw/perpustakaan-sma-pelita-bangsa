# Redesign UI Figma "desain baru" Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Membangun ulang UI WinForms Pelita Pustaka supaya mengikuti Figma "desain baru" (alur, layar, gaya neo-brutalism, mode gelap), dengan data siswa (nama, NIS, kelas) dan transaksi yang terhubung ke NIS.

**Architecture:** Logika data tetap di `PerpustakaanService` + `DatabaseHelper` (SQL Server, fallback txt), diperluas untuk profil siswa dan NIS. UI dipecah: `MainForm` jadi shell (sidebar melayang + header + host view), dan tiap layar jadi `UserControl` di `Forms/Views/`. Komponen visual digambar manual di `Controls/` dan membaca warna dari `Theme.Current` (palet terang/gelap).

**Tech Stack:** C# / .NET 10 WinForms (`net10.0-windows`), Microsoft.Data.SqlClient 6.1.2, SQL Server Express, xUnit untuk test logika.

**Spec:** `docs/superpowers/specs/2026-11-24-figma-redesign-design.md`. Figma file `T21TkvpUsa6jHrg2sxyZ60`, frame per layar: Beranda `48:1134`, Katalog `48:894`, Detail `48:762`, Pinjamanku `48:590`, Meja sirkulasi `48:334`, Beranda gelap `48:99`, Etalase status `48:3`. Ambil ukuran/jarak persis dengan `get_design_context` per frame saat mengerjakan task UI.

## Global Constraints

- Tetap WinForms .NET 10 + SQL Server Express + fallback `buku.txt`/`transaksi.txt`. Tidak ada framework UI baru.
- Login tetap wajib database (fail-closed). Pesan gagal saat DB mati tetap diawali `"Database login tidak tersedia:"`.
- Token: page `#FFFAEB`, surface `#FFFFFF`, ink `#111111`, muted `#595953`, biru `#3B5BFF`, mint `#5EEAD4`, kuning `#FFE45E`, pink `#FF6B9D`, lavender `#C4B5FD`, tint `#E8EAFF`. Garis 2 px ink. Bayangan offset 4×4 tanpa blur; hover kartu naik 4 px + bayangan 8×8; tombol ditekan geser 3 px + bayangan 1×1.
- Radius: sidebar 24, kartu 20–24, nav item 16, input/tombol 12–16, stiker pill.
- Font display Space Grotesk Bold, teks Inter; fallback Segoe UI kalau file font tidak ada.
- Menu siswa: Beranda · Katalog · Pinjamanku · Profil. Menu petugas: Sirkulasi · Katalog · Siswa · Laporan.
- "Pinjam buku ini" (siswa) hanya menampilkan pesan "Silakan ke meja petugas"; siswa tidak punya jalur tulis.
- Satu buku = satu salinan ("1 dari 1 tersedia" / "0 dari 1 tersedia"). Kondisi buku saat kembali tidak disimpan.
- `BatasHariPinjam = 7`, `DendaPerHari = 1000`, `KuotaPinjamMaksimal = 3` tidak berubah.
- Akun: `admin/admin` (petugas, nama "Bu Rani"), `siswa/siswa` = Alya Putri. Siswa lain: username = NIS, password `siswa`.
- Ukuran jendela minimum 1024×640; workspace bisa di-scroll; tidak boleh ada kontrol yang terpotong di ukuran itu.
- Bahasa UI: santai ("lo") untuk siswa, netral untuk petugas, ikuti teks Figma.
- Unduhan file (font) harus dimintakan izin ke pengguna dulu.

## Review Focus

1. **SQL Server mati.** App tetap jalan dari txt; login menolak dengan pesan fail-closed; Sirkulasi/Siswa yang butuh daftar siswa menampilkan kartu kosong "Data siswa butuh koneksi database", bukan crash. (Test di Task 3.)
2. **Baris transaksi lama 7 kolom tanpa NIS.** Tetap terbaca; pinjaman siswa dicocokkan lewat nama kalau NIS kosong. (Test di Task 1 dan Task 3.)
3. **Siswa tanpa pinjaman.** Beranda/Pinjamanku menampilkan empty state Figma, stat tile 0. (Test logika di Task 3; cek visual di Task 7.)
4. **Buku tanpa gambar sampul atau path sampul rusak.** Pakai sampul flat buatan `UiHelper`, tidak crash. (Test di Task 5.)
5. **Judul/nama panjang dan jendela 1024×640.** Teks dipotong dengan elipsis, kartu tidak saling tumpuk. (Cek visual di Task 6–8.)

---

## File Structure

```
C#.csproj                         modify: <Compile Remove="Tests/**" />, font assets copy
Tests/PerpustakaanPelitaBangsa.Tests/   create: xUnit project (logika model + service)
Models/Pengguna.cs                modify: NamaLengkap, Siswa.Nis/Kelas, AmbilMenu()
Models/MenuItem.cs                create: record menu per peran
Models/Transaksi.cs               modify: NisPeminjam, kolom txt ke-8 opsional
Services/Peminjaman.cs            create: aturan tanggal (batas kembali, hari telat)
Services/DatabaseHelper.cs        modify: kolom profil/NIS, Autentikasi → profil, AmbilSemuaSiswa
Services/PerpustakaanService.cs   modify: pinjam per NIS, query siswa/statistik, ctor untuk test
Services/DemoData.cs              create: data demo relatif tanggal + reset
database/schema.sql, seed.sql     modify
buku.txt, transaksi.txt           regenerate lewat --reset-demo
Theme.cs                          rewrite: Palette terang/gelap, Theme.Current, ThemeChanged, font loader
assets/fonts/                     create: Inter + Space Grotesk TTF (OFL)
Controls/ThemeControls.cs         rewrite → dipecah:
  Controls/BrutalPanel.cs, BrutalButton.cs, BrutalTextBox.cs, StatusSticker.cs,
  Controls/StatTile.cs, NavItem.cs, BookCard.cs, BookRow.cs, InfoBanner.cs,
  Controls/ToastCard.cs, EmptyStateCard.cs, BrutalTable.cs
Controls/DasborBarChart.cs        modify: warna dari Theme.Current
Helpers/UiHelper.cs               modify: sampul flat gaya Figma, LoadCover aman
Forms/MainForm.cs                 rewrite: shell saja
Forms/AppShell/Sidebar.cs, HeaderBar.cs   create
Forms/Views/LoginView.cs, BerandaView.cs, KatalogView.cs, DetailBukuView.cs,
  PinjamankuView.cs, ProfilView.cs, SirkulasiView.cs, SiswaView.cs, LaporanView.cs   create
Forms/DialogTambahBuku.cs, DialogPinjamBuku.cs   modify: komponen baru, pemilih siswa
Forms/UiGallery.cs                modify: etalase komponen baru
Program.cs                        modify: --reset-demo, RunSelfCheck diperbarui
design.md, README.md              modify
```

---

### Task 1: Model + aturan tanggal (dengan test project)

**Files:**
- Create: `Tests/PerpustakaanPelitaBangsa.Tests/PerpustakaanPelitaBangsa.Tests.csproj` (xUnit, `net10.0-windows`, ProjectReference ke `../../C#.csproj`)
- Create: `Tests/PerpustakaanPelitaBangsa.Tests/ModelTests.cs`, `PeminjamanTests.cs`
- Modify: `C#.csproj` (tambah `<Compile Remove="Tests/**" />` dan `<None Remove="Tests/**" />`)
- Create: `Models/MenuItem.cs`, `Services/Peminjaman.cs`
- Modify: `Models/Pengguna.cs`, `Models/Transaksi.cs`

**Interfaces:**
- Produces:
  - `public record MenuItem(string Key, string Label, string Glyph);` (Glyph = karakter Segoe Fluent Icons)
  - `Pengguna`: `public string NamaLengkap { get; set; }`; `public abstract IReadOnlyList<MenuItem> AmbilMenu();`; `public abstract string LabelPeran { get; }` ("SISWA" / "PETUGAS"). `TampilMenu()` dihapus.
  - `Siswa(string username, string namaLengkap, string nis, string kelas, List<Buku>, List<Transaksi>)`; `Nis`, `Kelas`. `AmbilMenu()` → keys `BERANDA, KATALOG, PINJAMANKU, PROFIL`.
  - `Pustakawan(string username, string namaLengkap, List<Buku>, List<Transaksi>)`. `AmbilMenu()` → keys `SIRKULASI, KATALOG, SISWA, LAPORAN`.
  - `Transaksi.NisPeminjam` (string, default `""`), ctor tambahan parameter opsional `string nisPeminjam = ""` di akhir. `ToFileFormat()` menulis 8 kolom; `FromFileFormat` menerima 7 atau 8 kolom.
  - `public static class Peminjaman`: `DateTime BatasKembali(DateTime tanggalPinjam)` (= +`PerpustakaanService.BatasHariPinjam` hari); `int HariTerlambat(Transaksi t, DateTime hariIni)` (0 kalau belum lewat batas, tidak sedang dipinjam, atau tanggal tak terbaca); `int SisaHari(Transaksi t, DateTime hariIni)`; `bool SedangDipinjam(Transaksi t)` (status diawali "Dipinjam").

- [ ] **Step 1: Buat test project dan exclude dari proyek utama.** Run: `dotnet new xunit -o Tests/PerpustakaanPelitaBangsa.Tests -f net10.0`, set `<TargetFramework>net10.0-windows</TargetFramework>` dan `<UseWindowsForms>true</UseWindowsForms>`, lalu `dotnet add Tests/PerpustakaanPelitaBangsa.Tests reference "C#.csproj"`. Butuh unduh paket NuGet xUnit (bagian dari rencana yang disetujui).
- [ ] **Step 2: Tulis test yang gagal.**

```csharp
[Fact] public void Siswa_AmbilMenu_UrutanFigma() =>
    Assert.Equal(new[] { "BERANDA", "KATALOG", "PINJAMANKU", "PROFIL" },
        new Siswa("siswa", "Alya Putri", "11240", "XI IPA 2", new(), new()).AmbilMenu().Select(m => m.Key));
[Fact] public void Pustakawan_AmbilMenu_UrutanFigma() =>
    Assert.Equal(new[] { "SIRKULASI", "KATALOG", "SISWA", "LAPORAN" },
        new Pustakawan("admin", "Bu Rani", new(), new()).AmbilMenu().Select(m => m.Key));
[Fact] public void Transaksi_Baca7Kolom_NisKosong() {
    var t = Transaksi.FromFileFormat("TRX-001|BK-002|Bumi Manusia|Dimas Saputra|2026-10-12|-|Dipinjam");
    Assert.NotNull(t); Assert.Equal("", t!.NisPeminjam); }
[Fact] public void Transaksi_Roundtrip8Kolom() {
    var t = new Transaksi("TRX-9","BK-1","Bumi","Alya Putri","2026-11-01","-","Dipinjam","11240");
    Assert.Equal("11240", Transaksi.FromFileFormat(t.ToFileFormat())!.NisPeminjam); }
[Fact] public void BatasKembali_Tujuh_Hari() =>
    Assert.Equal(new DateTime(2026,10,18), Peminjaman.BatasKembali(new DateTime(2026,10,11)));
[Fact] public void HariTerlambat_Tiga() =>
    Assert.Equal(3, Peminjaman.HariTerlambat(new Transaksi("T","B","J","N","2026-10-11","-","Dipinjam"), new DateTime(2026,10,21)));
[Fact] public void HariTerlambat_NolJikaSudahKembali() =>
    Assert.Equal(0, Peminjaman.HariTerlambat(new Transaksi("T","B","J","N","2026-10-01","2026-10-05","Dikembalikan"), new DateTime(2026,10,21)));
[Fact] public void HariTerlambat_NolJikaTanggalRusak() =>
    Assert.Equal(0, Peminjaman.HariTerlambat(new Transaksi("T","B","J","N","bukan-tanggal","-","Dipinjam"), new DateTime(2026,10,21)));
[Fact] public void SisaHari_Tujuh() =>
    Assert.Equal(7, Peminjaman.SisaHari(new Transaksi("T","B","J","N","2026-10-21","-","Dipinjam"), new DateTime(2026,10,21)));
```

- [ ] **Step 3: Jalankan, pastikan gagal.** Run: `dotnet test Tests/PerpustakaanPelitaBangsa.Tests`. Expected: build error (tipe/anggota belum ada).
- [ ] **Step 4: Implementasi** sesuai Interfaces. Perbarui pemanggil konstruktor `Siswa`/`Pustakawan` dan `TampilMenu()` di `MainForm.cs` secukupnya supaya proyek utama tetap build. `MainForm` lama tetap jalan sampai Task 6.
- [ ] **Step 5: Jalankan test dan build.** Run: `dotnet test Tests/PerpustakaanPelitaBangsa.Tests` lalu `dotnet build "C#.csproj"`. Expected: semua PASS, build 0 error.
- [ ] **Step 6: Commit** `feat: add student profile, role menus, and loan date rules`.

---

### Task 2: Database dan data demo

**Files:**
- Modify: `Services/DatabaseHelper.cs`, `database/schema.sql`, `database/seed.sql`, `Program.cs`
- Create: `Services/DemoData.cs`
- Test: `Tests/PerpustakaanPelitaBangsa.Tests/DemoDataTests.cs`

**Interfaces:**
- Consumes: `Siswa`, `Pustakawan`, `Transaksi(…, nisPeminjam)`, `Peminjaman` (Task 1).
- Produces:
  - `public record ProfilPengguna(string Username, string Role, string NamaLengkap, string Nis, string Kelas);`
  - `DatabaseHelper.Autentikasi(...)` → `(bool Sukses, ProfilPengguna? Profil, string Pesan)`.
  - `DatabaseHelper.AmbilSemuaSiswa()` → `List<ProfilPengguna>` (role siswa).
  - `DatabaseHelper.SimpanTransaksi` dan `AmbilSemuaTransaksi` ikut `nis_peminjam`.
  - `DatabaseHelper.ResetDemo(DemoData.Paket paket)`: hapus transaksi + buku + pengguna, isi ulang dari paket.
  - `public static class DemoData`: `record Paket(List<Buku> Buku, List<Transaksi> Transaksi, List<(ProfilPengguna Profil, string Password)> Akun)`; `Paket Buat(DateTime hariIni)`.
  - CLI: `PerpustakaanPelitaBangsa.exe --reset-demo` → tulis `buku.txt` + `transaksi.txt` dari `DemoData.Buat(DateTime.Today)`, dan kalau DB aktif panggil `ResetDemo`.

Isi demo (tetap, sesuai Figma). Akun: `admin`/admin "Bu Rani"; `siswa`/siswa Alya Putri 11240 XI IPA 2; `11261` Bima Pratama XI IPS 1; `11302` Nadia Azzahra X IPA 1; `11189` Raka Saputra XII IPA 1. Buku BK-001…BK-009 dari seed sekarang (BK-001 = Laskar Pelangi / Andrea Hirata). Lokasi rak gaya Figma, mis. `F-03 · B2 · 014`. Transaksi relatif `hariIni`:
- Alya, BK-001 Laskar Pelangi, pinjam `hariIni-10`, Dipinjam (telat 3 hari).
- Alya, BK-002 Bumi Manusia, pinjam `hariIni`, Dipinjam (sisa 7 hari).
- Alya, BK-004 Filosofi Teras, pinjam `-20`, kembali `-13`, Dikembalikan. Alya, BK-003 Negeri 5 Menara, pinjam `-30`, kembali `-23`, Dikembalikan.
- Bima, BK-004, pinjam `-1`, kembali `hariIni`, Dikembalikan. Nadia Azzahra, BK-003, pinjam `hariIni`, Dipinjam. Raka, BK-005 Hujan, pinjam `-2`, Dipinjam.
- `Buku.Tersedia` konsisten: false tepat untuk buku yang punya transaksi "Dipinjam".

- [ ] **Step 1: Tulis test yang gagal.**

```csharp
[Fact] public void Demo_AlyaPunyaSatuTelatTigaHari() {
    var hari = new DateTime(2026,10,21); var p = DemoData.Buat(hari);
    var alya = p.Transaksi.Where(t => t.NisPeminjam == "11240" && Peminjaman.SedangDipinjam(t)).ToList();
    Assert.Equal(2, alya.Count);
    Assert.Contains(alya, t => Peminjaman.HariTerlambat(t, hari) == 3 && t.KodeBuku == "BK-001");
    Assert.Contains(alya, t => Peminjaman.SisaHari(t, hari) == 7); }
[Fact] public void Demo_StatusBukuKonsisten() {
    var p = DemoData.Buat(DateTime.Today);
    foreach (var b in p.Buku)
        Assert.Equal(!p.Transaksi.Any(t => t.KodeBuku == b.KodeBuku && Peminjaman.SedangDipinjam(t)), b.Tersedia); }
[Fact] public void Demo_AkunSiswaPakaiNis() {
    var p = DemoData.Buat(DateTime.Today);
    Assert.Contains(p.Akun, a => a.Profil.Username == "siswa" && a.Profil.Nis == "11240");
    Assert.Contains(p.Akun, a => a.Profil.Username == "11261" && a.Password == "siswa"); }
```

- [ ] **Step 2: Jalankan, pastikan gagal.** `dotnet test Tests/PerpustakaanPelitaBangsa.Tests --filter Demo`. Expected: build error.
- [ ] **Step 3: Implementasi `DemoData`, migrasi kolom, dan `ResetDemo`.** Migrasi di `EnsureUsersTable()` mengikuti pola `COL_LENGTH(...) IS NULL → ALTER TABLE ADD`: `pengguna.nama_lengkap VARCHAR(150) NULL`, `pengguna.nis VARCHAR(20) NULL`, `pengguna.kelas VARCHAR(20) NULL`, `transaksi.nis_peminjam VARCHAR(20) NULL`. Seed akun default dibuat dari `DemoData.Buat(...).Akun` (bukan hardcode). `schema.sql` mendapat kolom yang sama. `seed.sql` ditulis ulang dengan isi demo yang sama memakai `CONVERT(varchar(10), DATEADD(day, -10, GETDATE()), 23)` untuk tanggal relatif.
- [ ] **Step 4: Jalankan test.** Expected: PASS. Lalu `dotnet run --project "C#.csproj" -- --reset-demo`. Expected: `buku.txt`/`transaksi.txt` berisi data demo, BK-001 = Laskar Pelangi.
- [ ] **Step 5: Perbarui `RunSelfCheck`.** Login `siswa/siswa` mengembalikan `Profil.Nis == "11240"`, dan nama yang dicek dari "Dimas Saputra" diganti "Alya Putri". Run: `dotnet run --project "C#.csproj" -- --test`. Expected: `[TEST SUKSES]`.
- [ ] **Step 6: Commit** `feat: add student profile columns, NIS on loans, and dated demo data`.

---

### Task 3: Service untuk alur baru

**Files:**
- Modify: `Services/PerpustakaanService.cs`
- Test: `Tests/PerpustakaanPelitaBangsa.Tests/ServiceTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 2 (`ProfilPengguna`, `DatabaseHelper.AmbilSemuaSiswa`).
- Produces:
  - Ctor test: `internal PerpustakaanService(List<Buku> buku, List<Transaksi> trx, List<ProfilPengguna> siswa)`: tanpa DB/file, `SimpanSemua()` jadi no-op. Tambah `[assembly: InternalsVisibleTo("PerpustakaanPelitaBangsa.Tests")]`.
  - `List<ProfilPengguna> DaftarSiswa` (dari DB; kosong kalau DB mati) dan `bool DataSiswaTersedia`.
  - `PinjamBuku(string kodeBuku, ProfilPengguna siswa)` → `(bool Sukses, string Pesan, Transaksi? Trx)`. Kuota dan duplikasi dihitung per NIS (cocok kalau `NisPeminjam == siswa.Nis`, atau `NisPeminjam` kosong dan nama sama). Overload lama `PinjamBuku(kode, nama)` dihapus.
  - `KembalikanBuku(string kodeBuku)` tetap.
  - `IEnumerable<Transaksi> PinjamanSiswa(ProfilPengguna siswa)` (semua status, terbaru dulu); `int HitungPinjamanAktifSiswa(ProfilPengguna siswa)`.
  - `IEnumerable<ProfilPengguna> CariSiswa(string kata)` (nama atau NIS, case-insensitive, kosong = semua).
  - `IEnumerable<Transaksi> CariPinjamanAktif(string kata)` (NIS, nama, judul, kode buku).
  - `(int PinjamHariIni, int KembaliHariIni, int PerluDicek) StatistikHariIni(DateTime hariIni)` (PerluDicek = aktif & telat).
  - `(int Dipinjam, int Terlambat, int Dikembalikan) StatistikSiswa(ProfilPengguna s, DateTime hariIni)`.
  - `IEnumerable<Buku> CariBuku(string kata, string? kategori, bool? tersedia, string? rak)`; `IReadOnlyList<string> DaftarKategori()`; `IReadOnlyList<string> DaftarRak()` (segmen pertama `LokasiRak` sebelum " · ").

- [ ] **Step 1: Tulis test yang gagal** (pakai ctor test dan `DemoData.Buat(new DateTime(2026,10,21))`):

```csharp
[Fact] public void Pinjam_KuotaPerNis() // siswa dgn 3 aktif ditolak, pesan mengandung "batas maksimal"
[Fact] public void Pinjam_SimpanNis()   // Trx.NisPeminjam == siswa.Nis, buku.Tersedia == false
[Fact] public void Pinjam_BukuDipinjamDitolak()
[Fact] public void PinjamanSiswa_FallbackNamaUntukBarisLama() // baris 7-kolom "Alya Putri" tanpa NIS ikut terhitung
[Fact] public void StatistikSiswa_TanpaPinjaman_SemuaNol()      // Raka setelah hapus trx-nya → (0,0,0)
[Fact] public void StatistikHariIni_Demo()  // hari 2026-10-21: PinjamHariIni=2, KembaliHariIni=1, PerluDicek=1
[Fact] public void CariSiswa_ByNisDanNama() // "1124" → Alya; "bima" → Bima
[Fact] public void DataSiswa_KosongSaatDbMati() // ctor dgn list siswa kosong → DataSiswaTersedia == false, CariSiswa("") kosong, tidak throw
[Fact] public void CariBuku_FilterTersedia()
```

Tulis tiap test dengan assertion konkret seperti komentarnya.
- [ ] **Step 2: Jalankan, pastikan gagal.** `dotnet test … --filter ServiceTests`.
- [ ] **Step 3: Implementasi** sesuai Interfaces. `AmbilStatistik()` lama boleh tetap untuk Laporan, dengan perhitungan telatnya diganti `Peminjaman.HariTerlambat`. Pemanggil lama di `MainForm`/`DialogPinjamBuku` disesuaikan minimal supaya tetap build.
- [ ] **Step 4: Test + build.** Expected: semua PASS, build 0 error.
- [ ] **Step 5: Commit** `feat: loan service keyed by student NIS with search and daily stats`.

---

### Task 4: Theme (palet terang/gelap + font)

**Files:**
- Rewrite: `Theme.cs`
- Create: `assets/fonts/` (Inter-Regular.ttf, Inter-Bold.ttf, SpaceGrotesk-Bold.ttf), `C#.csproj` (copy `assets/**` ke output)
- Test: `Tests/PerpustakaanPelitaBangsa.Tests/ThemeTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record Palette(Color Page, Color Surface, Color SurfaceWarm, Color Tint, Color Ink, Color Muted, Color Divider, Color Blue, Color Mint, Color Yellow, Color Pink, Color Lavender, Color OnBlue, Color Shadow, Color Border);`
  - `Theme.Light`, `Theme.Dark` (Palette); `Theme.Current` (Palette); `Theme.IsDark`; `Theme.Toggle()`; `event Action? Theme.Changed`.
  - `Theme.Fonts`: `Display(float px)` (Space Grotesk Bold), `Body(float px, bool bold = false)` (Inter), `Icon(float px)` (Segoe Fluent Icons). Font dimuat sekali via `PrivateFontCollection` dari `assets/fonts`. Kalau file tidak ada, pakai Segoe UI.
  - `Theme.Metrics`: `Border = 2`, `Shadow = 4`, `ShadowHover = 8`, `ShadowPressed = 1`, `PressOffset = 3`, `HoverLift = 4`, `RadiusSidebar = 24`, `RadiusCard = 20`, `RadiusNav = 16`, `RadiusInput = 14`, `SidebarWidth = 228`, `Gap = 28`.
- Palet gelap: ambil warna persis dari frame `48:99` (`get_design_context` pada `48:100` dan `48:133`).

- [ ] **Step 1: Minta izin unduh font** (Inter + Space Grotesk, lisensi OFL, dari repo `github.com/google/fonts`, tiga file TTF, ±1 MB). Kalau ditolak, lewati `assets/fonts` dan andalkan fallback Segoe UI.
- [ ] **Step 2: Test gagal:**

```csharp
[Fact] public void Light_TokenFigma() { Assert.Equal(ColorTranslator.FromHtml("#FFFAEB"), Theme.Light.Page); Assert.Equal(ColorTranslator.FromHtml("#3B5BFF"), Theme.Light.Blue); Assert.Equal(ColorTranslator.FromHtml("#111111"), Theme.Light.Ink); }
[Fact] public void Toggle_GantiPaletDanEvent() { int n = 0; Theme.Changed += () => n++; var awal = Theme.Current; Theme.Toggle(); Assert.NotEqual(awal, Theme.Current); Assert.Equal(1, n); Theme.Toggle(); }
[Fact] public void Font_FallbackTidakNull() => Assert.NotNull(Theme.Fonts.Display(22));
```

- [ ] **Step 3: Jalankan → gagal. Step 4: Implementasi.** Kelas lama `Theme.Colors`/`Spacing`/`Radius`/`Sizes` tetap ada sementara (ditandai `[Obsolete]`) sampai Task 8, supaya build tidak pecah. **Step 5: Test + build → PASS.**
- [ ] **Step 6: Commit** `feat: add light/dark palettes and bundled fonts from Figma`.

---

### Task 5: Komponen dasar + UI Gallery

**Files:**
- Create: `Controls/BrutalPanel.cs`, `BrutalButton.cs`, `BrutalTextBox.cs`, `StatusSticker.cs`, `StatTile.cs`, `NavItem.cs`, `BookCard.cs`, `BookRow.cs`, `InfoBanner.cs`, `ToastCard.cs`, `EmptyStateCard.cs`, `BrutalTable.cs`
- Modify: `Helpers/UiHelper.cs`, `Controls/DasborBarChart.cs`, `Forms/UiGallery.cs`
- Test: `Tests/PerpustakaanPelitaBangsa.Tests/UiHelperTests.cs`

**Interfaces:**
- Consumes: `Theme.Current`, `Theme.Metrics`, `Theme.Fonts`, `Theme.Changed` (Task 4); `Buku`, `Peminjaman` (Task 1).
- Produces (semua `DoubleBuffered`, digambar di `OnPaint` dengan anti-alias, berlangganan `Theme.Changed` → `Invalidate()`):
  - `BrutalPanel : Panel`: `Color Fill`, `int Radius`, `bool Hoverable` (naik 4 px + bayangan 8×8 saat hover).
  - `enum BrutalVariant { Blue, Yellow, Mint, White, Ink }`; `BrutalButton : Control`: `Variant`, `string? Glyph` (ikon kanan, mis. ↗), state hover/pressed/disabled sesuai Metrics, `Click` lewat mouse + Enter/Space, fokus terlihat.
  - `BrutalTextBox : UserControl`: `string Text`, `string Placeholder`, `string? LeadingGlyph`, `string? ActionText` (chip kanan, contoh "Cari buku ↵"), `event EventHandler? Submitted`, `bool UseSystemPasswordChar`.
  - `enum StatusKind { Ready, Dipinjam, Telat, SudahKembali, Pinjam, Kembali }`; `StatusSticker : Control`: `Kind`, `static StatusKind DariBuku(Buku)`, `static StatusKind DariTransaksi(Transaksi, DateTime)`. Teks persis: "Ready dipinjam", "Lagi dipinjam", "Telat nih", "Sudah kembali", "Pinjam", "Kembali".
  - `StatTile : BrutalPanel`: ctor `(string angka, string label, Color fill)`; angka 2 digit (`"02"`).
  - `NavItem : Control`: `MenuItem Item`, `bool Active` (biru + bayangan), `event Action<string>? Selected`.
  - `BookCard : BrutalPanel` (grid katalog): ctor `(Buku, bool showButton)`, `event Action<Buku>? LihatBuku`.
  - `BookRow : BrutalPanel` (horizontal, "Buat bacaan berikutnya"/pinjaman): ctor `(Buku, string? subtitle, Control? footer)`.
  - `InfoBanner : BrutalPanel`: `(string text, Color fill, string glyph = "✦")`.
  - `ToastCard : BrutalPanel`: `static void Show(Control host, string judul, string detail, Color fill)`, hilang setelah 4 detik atau ✕.
  - `EmptyStateCard : BrutalPanel`: `(string judul, string helper, string? tombol, Action? aksi)`.
  - `BrutalTable : BrutalPanel`: header lavender, divider 1 px; `SetColumns(params (string Header, float Weight)[] kolom)`, `SetRows(IEnumerable<Control[]> rows)` (sel boleh berisi `StatusSticker`).
  - `UiHelper.LoadCover(Buku b, Size size) → Bitmap`: gambar dari `FotoPath` kalau ada dan valid, selain itu `CreateBookCover` gaya Figma (warna solid, penulis kecil + judul tebal di kiri atas, garis tepi ink). Tidak pernah throw.

- [ ] **Step 1: Test gagal:**

```csharp
[Fact] public void LoadCover_PathRusak_TetapBitmap() { using var bmp = UiHelper.LoadCover(new Buku("BK-X","Judul","Penulis","F-01",true,"Novel","2020","tidak/ada.jpg"), new Size(80,110)); Assert.Equal(80, bmp.Width); }
[Fact] public void LoadCover_TanpaPath_TetapBitmap() { using var bmp = UiHelper.LoadCover(new Buku("BK-X","Judul","Penulis","F-01",true,"Novel","2020"), new Size(80,110)); Assert.NotNull(bmp); }
[Fact] public void Sticker_TelatDariTransaksi() => Assert.Equal(StatusKind.Telat, StatusSticker.DariTransaksi(new Transaksi("T","B","J","N","2026-10-11","-","Dipinjam"), new DateTime(2026,10,21)));
```

- [ ] **Step 2: Jalankan → gagal. Step 3: Implementasi komponen.** Ukuran mengacu frame Etalase `48:3` dan kartu di `48:894`/`48:1134`. **Step 4: Test → PASS.**
- [ ] **Step 5: Perbarui `UiGallery`.** Tampilkan semua komponen di kedua mode, dengan tombol toggle mode. Run: `dotnet run --project "C#.csproj" -- --gallery`, ambil screenshot, bandingkan dengan Figma `48:3`. Expected: garis 2 px, bayangan keras, efek hover/tekan terlihat, stiker sama dengan Figma.
- [ ] **Step 6: Commit** `feat: neo-brutalist control set matching Figma status showcase`.

---

### Task 6: Shell aplikasi + Login

**Files:**
- Rewrite: `Forms/MainForm.cs`
- Create: `Forms/AppShell/Sidebar.cs`, `Forms/AppShell/HeaderBar.cs`, `Forms/Views/LoginView.cs`, `Forms/Views/IAppView.cs`
- Create (sementara): view kosong untuk tiap key menu, supaya navigasi bisa dicoba

**Interfaces:**
- Consumes: `Pengguna.AmbilMenu()`, `LabelPeran`, `NamaLengkap` (Task 1); `DatabaseHelper.Autentikasi → ProfilPengguna` (Task 2); `PerpustakaanService` (Task 3); komponen (Task 5).
- Produces:
  - `public sealed class AppContext { PerpustakaanService Service; Pengguna User; ProfilPengguna Profil; void Navigate(string key, object? arg = null); void Logout(); }`
  - `public interface IAppView { string Judul { get; } string Subjudul { get; } void Tampilkan(AppContext ctx, object? arg); }`: setiap view adalah `UserControl, IAppView`. `MainForm` memegang `Dictionary<string, Func<IAppView>>` untuk key `BERANDA, KATALOG, DETAIL, PINJAMANKU, PROFIL, SIRKULASI, SISWA, LAPORAN`.
  - `Sidebar(Pengguna user, ProfilPengguna profil)`: brand (kotak kuning + glyph buku + "pelita\npustaka."), "SMA PELITA BANGSA", NavItem dari `AmbilMenu()`, kartu lavender "Buku baru, perspektif baru." / "Buka Senin–Jumat 07.00–15.30 WIB", blok akun ("MASUK SEBAGAI SISWA|PETUGAS", nama, "XI IPA 2 · NIS 11240" atau "Pustakawan", "Keluar akun ↗"); `event Action<string>? NavigateRequested`, `SetActive(string key)`.
  - `HeaderBar`: breadcrumb "PERPUSTAKAAN / RUANG SISWA|PETUGAS", tanggal "Rabu, 21 Oktober 2026" (`id-ID`), tombol bulat matahari (`Theme.Toggle()`), avatar bulat pink berisi inisial; judul (Display 40) + subjudul.
  - Layout: margin 28, sidebar 228 lebar tetap (tinggi konten, tidak full), workspace sisa lebar, workspace `AutoScroll`, footer "Pelita Pustaka · SMA Pelita Bangsa" / "Butuh bantuan? Tanya petugas ↗".
  - `LoginView`: sesuai spec §6.8. Tab peran "Siswa"/"Petugas", `BrutalTextBox` username/password, tombol biru "Masuk", pesan gagal di `InfoBanner` pink. Login sukses membentuk `Siswa` (dari profil) atau `Pustakawan`, lalu navigasi ke `BERANDA` (siswa) atau `SIRKULASI` (petugas).

- [ ] **Step 1: Implementasi shell, sidebar, header, login.** Kode halaman lama (Dasbor/Pencarian/Data Buku/Peminjaman/Anggota/Laporan) dihapus dari `MainForm`. Logika yang masih dibutuhkan dipindah ke view di Task 7–8.
- [ ] **Step 2: Build.** `dotnet build "C#.csproj"`. Expected: 0 error.
- [ ] **Step 3: Verifikasi manual.** Jalankan app. Login `siswa/siswa` → sidebar menu siswa + "Alya Putri · XI IPA 2 · NIS 11240". Logout, login `admin/admin` → menu petugas. Toggle mode gelap mengganti semua warna. Ubah ukuran ke 1024×640 → tidak ada yang terpotong, workspace scroll. Login salah → banner gagal. Screenshot sidebar dibandingkan dengan Figma `48:1135`.
- [ ] **Step 4: Test + self-check tetap lulus.** `dotnet test Tests/PerpustakaanPelitaBangsa.Tests` dan `-- --test`.
- [ ] **Step 5: Commit** `feat: floating sidebar shell, header, and login in Figma style`.

---

### Task 7: Layar siswa (Beranda, Katalog, Detail, Pinjamanku, Profil)

**Files:**
- Create: `Forms/Views/BerandaView.cs`, `KatalogView.cs`, `DetailBukuView.cs`, `PinjamankuView.cs`, `ProfilView.cs`

**Interfaces:**
- Consumes: `AppContext`, `IAppView` (Task 6); service queries (Task 3); komponen (Task 5).
- Produces: `KatalogView` dan `DetailBukuView` dipakai juga oleh petugas di Task 8. Keduanya membaca `ctx.User is Pustakawan` untuk menampilkan aksi petugas. `Navigate("DETAIL", buku)` membuka detail; tombol "← Kembali ke katalog" → `Navigate("KATALOG")`.

Isi per layar mengikuti spec §6.1–6.4 dan §6.9, dengan frame Figma sebagai acuan ukuran:
- **Beranda** (`48:1134`): judul "Beranda", subjudul "Tempat nemu bacaan dan pantau pinjaman lo.". Hero biru "Halo, {nama depan}! 👋" + "Jelajahi katalog ↗" → KATALOG. Kartu anggota lavender. Search → KATALOG dengan kata kunci. 3 StatTile dari `StatistikSiswa` (mint Dipinjam, pink Terlambat, kuning Dikembalikan). "Lagi lo baca" = 2 pinjaman aktif teratas, dengan banner "Telat {n} hari · yuk, balikin dulu" (kuning) atau "Masih {n} hari · lanjut baca, yuk" (mint). "Buat bacaan berikutnya" = 3 buku tersedia. Banner kuning info rak. Tanpa pinjaman → `EmptyStateCard` "Belum ada yang lo pinjam".
- **Katalog** (`48:894`): judul "Cari bacaan lo.", chip kategori dari `DaftarKategori()`, panel filter (kategori/ketersediaan radio, rak combo, "Reset"), grid `BookCard` 3 kolom (2 kolom kalau workspace < 900 px), paginasi 6 per halaman. Hasil kosong → `EmptyStateCard` "Yah, bukunya nggak ketemu 😭" + "Reset pencarian".
- **Detail** (`48:762`): spec §6.3. Panel status mint (tersedia) atau pink (dipinjam). "Kalau dipinjam hari ini: Kembali {BatasKembali(today)}". Tombol "Pinjam buku ini ↗" (siswa) → `ToastCard` kuning "Silakan ke meja petugas" / "Bawa bukunya dan kartu siswa, petugas yang catat peminjamannya." "Cek eksemplarnya" versi satu salinan.
- **Pinjamanku** (`48:590`): kartu identitas + chip "{n} buku sudah kembali ✦", banner telat (kalau ada), tab Sedang dipinjam/Riwayat/Terlambat dengan hitungan, kartu pinjaman aktif (kotak batas kembali kuning/mint), tabel riwayat `BrutalTable` (Buku/Transaksi, Dipinjam, Batas kembali, Dikembalikan, Status), banner mint "Mau balikin? Langsung ke meja petugas.".
- **Profil**: kartu anggota besar, data diri, 3 StatTile, tombol "Keluar akun".

- [ ] **Step 1: Implementasi kelima view** (ambil `get_design_context` per frame untuk ukuran).
- [ ] **Step 2: Build → 0 error. Test + self-check → lulus.**
- [ ] **Step 3: Verifikasi visual.** Setelah `--reset-demo`, login `siswa/siswa`. Screenshot tiap layar (terang + Beranda gelap), lalu bandingkan berdampingan dengan `48:1134`, `48:894`, `48:762`, `48:590`, `48:99`. Cek: Laskar Pelangi "Telat nih" 3 hari, Bumi Manusia sisa 7 hari, judul panjang (BK-007 "Algoritma dan Pemrograman Java") terpotong elipsis, layout 1024×640 tidak tumpuk. Login sebagai `11189` (Raka, setelah pinjamannya dikembalikan lewat petugas) → empty state.
- [ ] **Step 4: Commit** `feat: student screens — beranda, katalog, detail, pinjamanku, profil`.

---

### Task 8: Layar petugas + dialog

**Files:**
- Create: `Forms/Views/SirkulasiView.cs`, `SiswaView.cs`, `LaporanView.cs`
- Modify: `Forms/Views/KatalogView.cs`, `DetailBukuView.cs` (aksi petugas), `Forms/DialogTambahBuku.cs`, `Forms/DialogPinjamBuku.cs`
- Delete: `Controls/ThemeControls.cs` (kelas lama), anggota `[Obsolete]` di `Theme.cs`

**Interfaces:**
- Consumes: Task 3 (`PinjamBuku(kode, ProfilPengguna)`, `KembalikanBuku`, `CariSiswa`, `CariPinjamanAktif`, `StatistikHariIni`, `AmbilStatistik`, `DataSiswaTersedia`), Task 5–7.
- Produces: `DialogPinjamBuku(PerpustakaanService svc, Buku buku)`: pemilih siswa (`BrutalTextBox` + daftar hasil `CariSiswa`), tanggal pinjam + batas kembali read-only, tombol "Catat peminjaman ✓".

- **Meja sirkulasi** (`48:334`): spec §6.5. Peringatan kuning "Ada {n} buku terlambat. Ingatkan {nama} untuk mengembalikan {judul}." muncul kalau siswa terpilih punya pinjaman telat. Sukses pinjam → `ToastCard` mint "Yeay, berhasil dipinjam! 🎉 Jangan lupa balikin tanggal {d MMMM}~" / "{judul} · {nama} · kembali {tanggal}". Sukses kembali → toast mint dengan info denda kalau ada. Dropdown kondisi: "Baik — lengkap dan layak baca", "Rusak ringan", "Rusak berat" (tidak disimpan). Tabel riwayat hari ini dengan pencarian + filter jenis (Semua/Pinjam/Kembali). Kalau `!DataSiswaTersedia` → kartu Catat peminjaman diganti `EmptyStateCard` "Data siswa butuh koneksi database".
- **Katalog petugas**: tombol biru "+ Tambah buku" di kanan judul → `DialogTambahBuku`. Detail buku petugas: tombol "Pinjamkan" → `DialogPinjamBuku`, "Ubah", "Hapus" (pakai `HapusBukuAman`, konfirmasi).
- **Siswa**: judul "Data siswa", search, `BrutalTable` (Nama, NIS, Kelas, Pinjaman aktif, Terlambat sebagai stiker).
- **Laporan**: 4 StatTile dari `AmbilStatistik()` (Total koleksi, Dipinjam, Terlambat, Total denda), `DasborBarChart` digaya ulang, `BrutalTable` semua transaksi dengan filter jenis.
- **DialogTambahBuku**: field sama, komponen baru, latar `Theme.Current.Page`.

- [ ] **Step 1: Implementasi** layar petugas, aksi katalog/detail, dan kedua dialog. Hapus kontrol dan token lama.
- [ ] **Step 2: Build → 0 error, 0 peringatan Obsolete. Test + self-check → lulus.**
- [ ] **Step 3: Verifikasi alur end-to-end** setelah `--reset-demo`:
  - Login `admin/admin`, catat peminjaman Bumi untuk Bima → toast berhasil, stok berubah, muncul di riwayat. Login sebagai Bima → pinjaman muncul di Pinjamanku.
  - Kembalikan Laskar Pelangi Alya → toast denda Rp 3.000.
  - Tambah buku tanpa sampul → kartu katalog pakai sampul flat.
  - Hentikan service SQL Server (atau set env `PERPUSTAKAAN_SQLSERVER_CONNECTION` ke server palsu) → app jalan dari txt, login menolak dengan pesan fail-closed.
  - Screenshot Meja sirkulasi dibandingkan dengan `48:334`.
- [ ] **Step 4: Commit** `feat: staff screens — sirkulasi, siswa, laporan — and restyled dialogs`.

---

### Task 9: Dokumentasi dan bukti

**Files:**
- Modify: `design.md` (ganti nilai perkiraan dengan nilai Figma dari Global Constraints + palet gelap dari Task 4), `README.md` (menu per peran, akun demo, `--reset-demo`, `--gallery`, cara jalankan test), `CHANGELOG.md`
- Create: `screenshots/31_…` sampai `screenshots/40_…` (layar baru, terang + gelap)

- [ ] **Step 1: Perbarui dokumen.**
- [ ] **Step 2: Ambil screenshot final** tiap layar ke `screenshots/` dengan nomor lanjutan.
- [ ] **Step 3: Verifikasi akhir.** `dotnet build -c Release`, `dotnet test`, `-- --test`. Expected: semua lulus.
- [ ] **Step 4: Commit** `docs: document Figma redesign, demo accounts, and screenshots`.
