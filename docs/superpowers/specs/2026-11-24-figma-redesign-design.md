# Redesign UI mengikuti Figma "desain baru" — Pelita Pustaka

Tanggal: 2026-11-24
Sumber desain: Figma file `T21TkvpUsa6jHrg2sxyZ60` (PBO-UAS), page "desain baru" (node `48:2`).

## 1. Tujuan dan alasan

Aplikasi WinForms perpustakaan SMA Pelita Bangsa dibuat ulang tampilannya dan alurnya supaya **mengikuti Figma sepenuhnya**. Ini untuk **tugas UAS** mata kuliah PBO: hasilnya didemokan dan dinilai, jadi yang penting adalah (1) tampilan semirip mungkin dengan Figma, (2) alur siswa dan petugas sesuai Figma, (3) semua fitur yang sudah ada tetap jalan, (4) konsep OOP yang sudah ada (pewarisan `Pengguna` → `Siswa`/`Pustakawan`, polimorfisme `TampilMenu`, enkapsulasi model) tetap terlihat.

### Goals
- Gaya visual Figma: latar krem `#FFFAEB`, garis tepi hitam 2 px `#111`, bayangan keras offset 4×4 px tanpa blur, sudut membulat, kartu warna cerah, sidebar melayang.
- Navigasi per peran sesuai Figma:
  - **Siswa:** Beranda · Katalog · Pinjamanku · Profil
  - **Petugas:** Sirkulasi · Katalog · Siswa · Laporan
- Siswa punya identitas nyata (nama lengkap, NIS, kelas) yang muncul di sidebar, kartu anggota, Pinjamanku, dan form sirkulasi petugas.
- Batas kembali dan status "Telat nih" tampil di semua tempat yang ada di Figma.
- Mode gelap (frame "Beranda siswa · Mode gelap"), diganti lewat tombol matahari di header.
- Status feedback dari frame "Etalase status antarmuka": pencarian kosong, notifikasi berhasil pinjam, peringatan terlambat, efek hover kartu (naik, bayangan membesar), efek tombol ditekan (geser, bayangan mengecil).

### Non-goals
- **Eksemplar** (banyak salinan per buku, kode `E-0142-01`). Satu buku = satu salinan. Teks "3 dari 5 tersedia" ditampilkan sebagai "1 dari 1 tersedia" atau "0 dari 1 tersedia"; panel "Cek eksemplarnya" di Detail buku menampilkan satu salinan saja (kode buku).
- **Kondisi buku saat diterima** tidak disimpan. Dropdown di form pengembalian tetap ada untuk tampilan, nilainya tidak disimpan.
- Sinopsis, penerbit, jumlah halaman, dan tag buku (Detail buku) tidak ditambahkan ke database. Bagian itu disembunyikan, atau diganti info yang sudah ada (kategori, tahun, lokasi rak).
- Tidak pindah framework (tetap WinForms .NET 10), tidak pindah database (tetap SQL Server Express + fallback file txt).

### Anti-goals (gagal walau "jalan")
- Hasil yang cuma ganti warna tapi struktur layar tetap seperti sekarang. Ini persis redesign sebelumnya (commit `4388492`) yang akhirnya di-revert.
- Fitur lama hilang atau rusak: login berbasis database, tambah/ubah/hapus buku, pinjam, kembali + denda, unggah sampul, fallback ke file txt saat SQL Server mati.
- Layout pecah di ukuran jendela minimum (1024×640) atau saat dimaksimalkan.

## 2. Kondisi sekarang (ringkas)

- `Forms/MainForm.cs` (±2000 baris) membangun login dan shell aplikasi secara manual (tanpa Designer). Ada 6 halaman yang sama untuk dua peran: Dasbor, Pencarian, Data Buku, Peminjaman, Anggota, Laporan. Siswa hanya mendapat versi read-only.
- `Controls/ThemeControls.cs`: `RoundedPanel`, `RoundedButton`, `RoundedTextBox`, `StatusBadge`, `SidebarButton`, `StatCard`, `EmptyState`, `Toast`.
- `Theme.cs`: token warna biru/abu-abu, font Segoe UI.
- `Helpers/UiHelper.cs`: membuat sampul tiruan dan thumbnail, path sudut bulat.
- `Services/PerpustakaanService.cs`: logika bisnis. `BatasHariPinjam = 7`, `DendaPerHari = 1000`, `KuotaPinjamMaksimal = 3`. Pinjam dan kembali dicatat **per nama peminjam** (string bebas).
- `Services/DatabaseHelper.cs`: SQL Server, tabel `buku`, `transaksi`, `pengguna(username, password_hash, salt, role)`. Akun bawaan `admin/admin` dan `siswa/siswa`.
- `design.md` sudah mendeskripsikan sistem desain ini, tapi dengan angka perkiraan dari screenshot.

## 3. Pendekatan

| | Pendekatan | Kelebihan | Kekurangan |
|---|---|---|---|
| A | Tampilan saja, database tidak diubah | Paling cepat, risiko paling kecil | NIS/kelas tidak ada; siswa tetap "siswa" generik; Figma terasa palsu |
| B | Tampilan + data lengkap (siswa, batas kembali, eksemplar, kondisi, sinopsis) | Semua isi Figma nyata | Paling besar; semua query dan alur pinjam/kembali berubah; risiko regresi tinggi menjelang UAS |
| **C** | **Tampilan penuh + data siswa + transaksi terhubung ke siswa** | Terasa seperti Figma di semua layar, perubahan database kecil dan mudah dijelaskan | Eksemplar, kondisi buku, dan sinopsis tetap disederhanakan |

**Dipilih: C** (keputusan pengguna).

Batas kembali **tidak perlu kolom baru**: nilainya dihitung `tanggal_pinjam + BatasHariPinjam`, sama dengan logika denda yang sudah ada. Satu fungsi di service (`HitungBatasKembali`, `HariTerlambat`) dipakai semua layar.

## 4. Perubahan data

### 4.1 Tabel `pengguna`: tambah kolom profil
```
nama_lengkap VARCHAR(150) NULL
nis          VARCHAR(20)  NULL   -- hanya siswa
kelas        VARCHAR(20)  NULL   -- hanya siswa, mis. "XI IPA 2"
```
Ditambahkan lewat `ALTER TABLE ... ADD` bersyarat di `DatabaseHelper.EnsureUsersTable()`, seperti pola kolom `foto_path` yang sudah ada. `schema.sql` dan `seed.sql` ikut diperbarui.

Seed: akun petugas `admin` → nama "Bu Rani". Beberapa akun siswa dengan nama/NIS/kelas (minimal yang muncul di Figma: Alya Putri 11240 XI IPA 2, Bima Pratama 11261 XI IPS 1, Nadia Azzahra 11302 X IPA 1, Raka Saputra 11189 XII IPA 1). Akun `siswa/siswa` dipertahankan dan dipetakan ke Alya Putri, supaya cara login lama tetap jalan.

### 4.2 Tabel `transaksi`: tambah `nis_peminjam`
```
nis_peminjam VARCHAR(20) NULL
```
`nama_peminjam` tetap disimpan, supaya data lama dan tampilan riwayat tetap jalan. Transaksi baru menyimpan keduanya. Pinjamanku siswa memfilter berdasarkan `nis_peminjam`, dengan fallback ke `nama_peminjam` untuk baris lama tanpa NIS.

### 4.3 Model C#
- `Pengguna` mendapat `NamaLengkap`. `Siswa` mendapat `Nis` dan `Kelas`. `Pustakawan` tidak berubah. Pewarisan tetap jadi poin OOP.
- `Transaksi` mendapat `NisPeminjam`, plus properti hitung `BatasKembali` dan `HariTerlambat`, atau keduanya ditaruh di service. Lihat bagian 7.
- `DatabaseHelper.Autentikasi` mengembalikan profil lengkap (nama, NIS, kelas), bukan hanya role.

### 4.4 Fallback file txt
- `transaksi.txt`: kolom ke-8 opsional `nis_peminjam`. Pembaca harus menerima baris lama 7 kolom.
- Profil siswa saat SQL Server mati: login memang wajib database (fail-closed, sudah begitu sekarang), jadi tidak perlu `pengguna.txt`.

## 5. Sistem desain (dari Figma, nilai pasti)

Nilai di bawah diambil dari Figma dan menggantikan perkiraan di `design.md`. `design.md` diperbarui supaya cocok.

- **Warna (terang):** page `#FFFAEB`, surface `#FFFFFF`, ink `#111111`, muted `#595953`, biru `#3B5BFF`, mint `#5EEAD4`, kuning `#FFE45E`, pink `#FF6B9D`, lavender `#C4B5FD`, tint lavender muda `#E8EAFF`. Nilai mint/pink/tint dicek ulang ke Figma saat implementasi.
- **Warna (gelap):** diambil dari frame `48:99` saat implementasi.
- **Garis:** 2 px `#111` di semua kartu, tombol, input, stiker, sidebar.
- **Bayangan:** offset 4×4 px, warna `#111`, tanpa blur. Hover kartu: naik 4 px, bayangan 8×8. Tombol ditekan: geser 3 px, bayangan 1×1.
- **Radius:** sidebar 24, kartu besar 20–24, item navigasi 16, input/tombol 12–16, stiker pill penuh.
- **Tipografi:** judul/display **Space Grotesk Bold**, teks **Inter** (Regular/Bold). Font dibundel di proyek (lisensi OFL) dan dimuat lewat `PrivateFontCollection`. Kalau gagal dimuat, fallback ke Segoe UI.
- **Ikon:** ikon garis dari Figma (house, search, book-open, user-round, dst.). Diunduh dari Figma sebagai SVG lalu dikonversi ke PNG, atau diganti glyph Segoe Fluent Icons yang mirip.
- **Stiker status:** warna + teks + titik/simbol: "Ready dipinjam" (mint), "Lagi dipinjam" (pink), "Telat nih" (kuning), "Sudah kembali" (mint + ✓), "Pinjam"/"Kembali" (lavender/mint).

Komponen dasar dibangun ulang di `Controls/ThemeControls.cs`, satu kelas per komponen, semua digambar manual (`OnPaint`) supaya garis dan bayangan keras konsisten:
`BrutalPanel` (kartu + bayangan), `BrutalButton` (varian biru/kuning/mint/putih, state hover/tekan/nonaktif), `BrutalTextBox` (dengan ikon cari), `StatusSticker`, `StatTile`, `NavItem`, `BookCard` (grid), `BookRow` (horizontal), `InfoBanner`, `ToastCard`, `EmptyStateCard`, dan tabel bergaya Figma (header lavender, baris dengan divider). Komponen lama yang tak terpakai dihapus.

## 6. Layar

Semua layar aplikasi memakai shell yang sama: **sidebar melayang** di kiri (logo "pelita pustaka.", nama sekolah, navigasi, kartu "Buku baru, perspektif baru.", blok akun "Masuk sebagai …" + "Keluar akun") dan **workspace** di kanan (breadcrumb "PERPUSTAKAAN / RUANG SISWA|PETUGAS", tanggal, tombol mode gelap, avatar inisial, judul besar, subjudul, isi, footer). Workspace bisa di-scroll.

### Ada di Figma (ikuti sedekat mungkin)
1. **Beranda siswa** (`48:1134`): hero biru "Halo, {nama}!" + CTA "Jelajahi katalog", kartu anggota lavender (nama, kelas, NIS, barcode dekoratif), bar pencarian, 3 stat tile (Dipinjam / Terlambat / Dikembalikan milik siswa), "Lagi lo baca" (pinjaman aktif + batas kembali + banner sisa hari/telat), "Buat bacaan berikutnya" (3 buku tersedia), banner kuning info rak.
2. **Katalog** (`48:894`): bar pencarian, chip kategori, panel filter (kategori, ketersediaan, lokasi rak), grid kartu buku 3 kolom (sampul, stiker, judul, penulis, rak, "x dari 1 tersedia", tombol "Lihat buku"), paginasi. Kategori dan lokasi rak diambil dari data yang ada.
3. **Detail buku** (`48:762`): sampul besar di kartu lavender, kartu kuning "Petualangan dimulai dari rak …", chip kategori, judul, penulis, tahun; panel mint/pink berisi status, lokasi rak, "Kalau dipinjam hari ini: kembali {tanggal}", tombol "Pinjam buku ini"; panel "Cek eksemplarnya" (versi satu salinan); banner kuning penutup. Bagian sinopsis dan tag disembunyikan (non-goal).
4. **Pinjamanku** (`48:590`): kartu identitas lavender, banner telat (kalau ada), tab Sedang dipinjam / Riwayat / Terlambat, kartu pinjaman aktif dengan kotak batas kembali (kuning kalau telat, mint kalau aman), tabel riwayat, banner mint "Mau balikin?".
5. **Meja sirkulasi** (petugas, `48:334`): 3 stat tile (Pinjam hari ini / Kembali hari ini / Perlu dicek = terlambat), kartu **Catat peminjaman** (cari siswa → kartu siswa terpilih; cari buku → kartu buku terpilih; tanggal pinjam & batas kembali; peringatan kalau siswa punya pinjaman telat; tombol biru), kartu **Catat pengembalian** (cari pinjaman → kartu pinjaman dengan info telat; dropdown kondisi; tombol mint), tabel "Riwayat transaksi hari ini" dengan pencarian dan filter jenis.
6. **Mode gelap** (`48:99`): palet gelap untuk semua layar di atas.
7. **Etalase status** (`48:3`): bukan layar sendiri. Isinya jadi komponen feedback yang dipakai di layar lain (pencarian kosong, toast berhasil pinjam, kartu peringatan telat, efek hover/tekan).

### Tidak ada di Figma (diturunkan dari komponen Figma)
8. **Login:** kartu putih besar di atas latar krem. Kiri panel hero biru dengan logo dan tagline; kanan form dengan tab peran Siswa/Petugas (gaya chip), input username/password bergaya Figma, tombol biru "Masuk". Pesan gagal pakai kartu peringatan.
9. **Profil (siswa):** kartu anggota besar, data diri (nama, NIS, kelas, username), ringkasan statistik pinjam, tombol keluar.
10. **Katalog (petugas):** layar Katalog yang sama, ditambah tombol "Tambah buku" dan aksi ubah/hapus di detail buku. Ini menggantikan halaman "Data Buku" lama.
11. **Siswa (petugas):** daftar siswa sebagai tabel bergaya Figma (nama, NIS, kelas, pinjaman aktif, terlambat), plus pencarian. Read-only. Menggantikan halaman "Anggota" lama.
12. **Laporan (petugas):** stat tile + bar chart (`DasborBarChart` digaya ulang) + tabel semua transaksi dengan filter. Menggantikan halaman "Laporan" lama.
13. **Dialog Tambah/Ubah buku** dan **dialog Pinjam** (`DialogTambahBuku`, `DialogPinjamBuku`): digaya ulang dengan komponen baru. Field tetap sama.

## 7. Struktur kode

- `MainForm.cs` dipecah. Setiap layar jadi `UserControl` sendiri di `Forms/Views/` (`BerandaView`, `KatalogView`, `DetailBukuView`, `PinjamankuView`, `ProfilView`, `SirkulasiView`, `SiswaView`, `LaporanView`, `LoginView`). `MainForm` cukup memegang shell (sidebar + header) dan pergantian view.
- Navigasi per peran diambil dari polimorfisme: `Pengguna.AmbilMenu()` (abstract) dioverride `Siswa` dan `Pustakawan`, menggantikan `TampilMenu()` yang sekarang kosong. Ini bagus untuk penilaian OOP.
- `Theme` jadi punya palet terang dan gelap. Komponen membaca warna lewat `Theme.Current`, dan pergantian mode memicu `Invalidate`/refresh seluruh view.
- Logika data tetap di `PerpustakaanService`. Tambahan: cari siswa (nama/NIS), daftar siswa, pinjaman per siswa, `BatasKembali(trx)`, `HariTerlambat(trx)`, statistik hari ini.

## 8. Diputuskan oleh pengguna
- Pendekatan C.
- Alur mengikuti Figma sepenuhnya, termasuk menu per peran.
- **Tombol "Pinjam buku ini" (siswa) hanya tampilan.** Menekannya menampilkan pesan/toast "Silakan ke meja petugas" (bawa buku + kartu siswa); tidak ada transaksi, permintaan, atau status baru. Siswa tetap tidak punya jalur tulis.
- **Data demo boleh diganti.** Siswa dan transaksi demo diganti sesuai Figma (Alya Putri, Bima Pratama, Nadia Azzahra, Raka Saputra, dst.). Tanggal transaksi demo dihitung relatif dari hari aplikasi dijalankan/seed dibuat, supaya status "Telat nih" dan "Masih 7 hari" muncul: Alya punya satu pinjaman telat 3 hari (Laskar Pelangi) dan satu yang masih aman, plus beberapa riwayat "Sudah kembali". Data buku disesuaikan dengan sampul di `book-covers/` (BK-001 = Laskar Pelangi, dst.). Berlaku untuk `seed.sql`, `buku.txt`, `transaksi.txt`, dan daftar siswa yang sekarang di-hardcode di `MainForm`.

## 9. Keputusan perancang (bisa dikoreksi)
- Mode gelap ikut dibuat.
- Layar di bagian 6 nomor 8–13 dirancang dari komponen Figma.
- Sampul pakai gambar `book-covers/` yang sudah ada; buku tanpa gambar memakai sampul flat buatan `UiHelper` bergaya Figma (warna solid + judul).
- Font Space Grotesk + Inter dibundel ke proyek (perlu unduh file font, akan dimintakan izin).
- Halaman lama Dasbor/Pencarian/Data Buku/Peminjaman/Anggota dihapus, isinya pindah ke layar baru.

- **Dialog Pinjam (`DialogPinjamBuku`)**: kolom nama bebas diganti pemilih siswa (cari nama/NIS dari tabel `pengguna`). Peminjaman hanya untuk siswa terdaftar. `PinjamBuku` menerima NIS; cek kuota dan duplikasi pindah ke NIS (fallback nama untuk baris lama). Dialog dibuka dari detail buku di Katalog petugas ("Pinjamkan"); jalur utama tetap Meja sirkulasi.
- **Toast "Yeay, berhasil dipinjam!"** dari Etalase status dipakai di sisi petugas, setelah "Catat peminjaman" sukses di Meja sirkulasi atau dialog Pinjam. Isinya: judul buku · nama siswa · batas kembali.
- **Akun siswa baru**: username = NIS, password awal `siswa`. Akun `siswa/siswa` tetap ada sebagai Alya Putri. Halaman login tidak menampilkan daftar akun.

## 10. Diserahkan ke builder
- Ukuran dan jarak persis per layar (ambil dari Figma per frame lewat `get_design_context`).
- Cara teknis menggambar bayangan keras dan sudut bulat yang mulus di WinForms (double buffering, anti-alias, region).
- Detail palet gelap.
- Teks UI persis (ikuti Figma; layar baru ikut nada bahasa Figma: santai untuk siswa, netral untuk petugas).
- Cara verifikasi: build sukses, self-check `Program.RunSelfCheck()` diperbarui, dan screenshot tiap layar dibandingkan dengan Figma.
