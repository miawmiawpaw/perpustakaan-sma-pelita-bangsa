# design.md — Pelita Pustaka

Sistem desain untuk aplikasi peminjaman buku perpustakaan **SMA Pelita Bangsa** (Windows desktop, C#). Dokumen ini disusun dari 7 layar desain: Beranda siswa (terang &amp; gelap), Katalog buku, Detail buku, Pinjamanku, Meja sirkulasi (petugas), dan Etalase status antarmuka.

> **Catatan:** warna, garis, bayangan, radius, dan font sudah **dicocokkan dengan file Figma** (PBO-UAS, page "desain baru"). Angka lain (jarak, skala tipografi) masih estimasi dari screenshot 1440 px. Implementasinya di aplikasi dijelaskan di bagian 10.

---

## 1. Karakter desain

**Neo-brutalism yang ramah.** Dasarnya krem hangat, garis tepi hitam tebal, bayangan tegas tanpa blur, warna-warna cerah (biru, mint, kuning, pink, lavender). Terasa seperti stiker dan kartu perpustakaan, bukan dashboard korporat.

Prinsip utama:

1. **Tebal dan tegas.** Setiap kartu, tombol, input, dan stiker punya garis tepi hitam dan bayangan keras. Tidak ada gradient, tidak ada blur shadow.
2. **Warna = makna.** Setiap warna punya peran tetap (lihat bagian 2.2). Jangan memakai warna hanya untuk hiasan.
3. **Status tidak bergantung warna.** Selalu pasangkan warna + teks + simbol.
4. **Satu aksi utama per area.** Biru = aksi utama, kuning = aksi/CTA sekunder di katalog dan hero.
5. **Bahasa santai tapi jelas.** Siswa disapa dengan "kamu"; petugas dengan bahasa netral dan ringkas.
6. **Dua peran, satu sistem.** Ruang Siswa dan Ruang Petugas memakai komponen yang sama; yang berbeda hanya isi navigasi dan konten.

---

## 2. Design tokens

### 2.1 Warna dasar (mode terang)


| Token          | Hex (Figma)    | Pemakaian                                             |
| -------------- | -------------- | ----------------------------------------------------- |
| `bg-page`      | `#FFFAEB`      | Latar halaman (krem)                                  |
| `surface`      | `#FFFFFF`      | Kartu, input pencarian, tabel                         |
| `surface-warm` | `#FFFAEB`      | Kartu hasil pilihan di form petugas, kotak cover buku |
| `surface-tint` | `#E8EAFF`      | Panel "Catat pengembalian" (lavender muda)            |
| `ink`          | `#111111`      | Teks utama, garis tepi, bayangan keras, chip aktif    |
| `ink-muted`    | `#595953`      | Teks sekunder, subjudul, footer                       |
| `border`       | `#111111`      | Semua garis tepi komponen (2 px)                      |
| `divider`      | `#D9D9D9`      | Garis antar baris tabel (1 px)                        |


### 2.2 Warna aksen dan perannya


| Token             | Hex (Figma)    | Peran                                                                                                                   |
| ----------------- | -------------- | ----------------------------------------------------------------------------------------------------------------------- |
| `accent-blue`     | `#3B5BFF`      | Aksi utama, menu aktif sidebar, tombol "Pinjam buku ini", "Catat peminjaman", tautan, kartu statistik "Pinjam hari ini" |
| `accent-mint`     | `#5EEAD4`      | Sukses, tersedia, "Ready dipinjam", "Sudah kembali", notifikasi berhasil, "Catat pengembalian"                          |
| `accent-yellow`   | `#FFE45E`      | Peringatan, "Telat nih", banner info, tombol "Lihat buku", logo, CTA hero                                               |
| `accent-pink`     | `#FF6B9D`      | "Lagi dipinjam" (tidak tersedia), avatar, kartu statistik "Terlambat" (siswa)                                           |
| `accent-lavender` | `#C4B5FD`      | Kartu identitas/anggota, header tabel, kartu promo sidebar, badge "Pinjam"                                              |


### 2.3 Warna sampul buku (ilustrasi)

Sampul dibuat flat dengan satu ikon garis. Dipakai sebagai konten, bukan token UI.


| Buku            | Warna sampul             | Ikon                    |
| --------------- | ------------------------ | ----------------------- |
| Bumi            | `#1F3A6E` (biru tua)     | Bulan sabit + gelombang |
| Laskar Pelangi  | `#F59A4A` (oranye)       | Matahari + bukit        |
| Laut Bercerita  | `#8ED8DC` (tosca)        | Gelombang               |
| Filosofi Teras  | `#E04F38` (merah)        | Pilar                   |
| Negeri 5 Menara | `#F2D580` (kuning pasir) | Menara                  |
| Sapiens         | `#EDE6D3` (krem)         | Sidik jari              |


### 2.4 Mode gelap

Hanya diperlihatkan di Beranda siswa. Struktur sama; yang berubah adalah permukaan dan teks.


| Token        | Hex (Figma)    | Catatan                                                                          |
| ------------ | -------------- | -------------------------------------------------------------------------------- |
| `bg-page`    | `#0F172A`      | Biru-navy sangat gelap                                                           |
| `surface`    | `#1E293B`      | Kartu, sidebar, kolom pencarian                                                  |
| `ink` (teks) | `#FFFBF0`      | Teks utama                                                                       |
| `ink-muted`  | `#CBD5E1`      | Teks sekunder                                                                    |
| `border`     | `#111111`      | Garis tepi dan bayangan tetap hitam; menyatu dengan latar gelap                  |
| Tautan       | `#5EEAD4`      | Tautan berubah dari biru ke mint agar kontras                                    |
| Warna aksen  | sama           | Kartu statistik, banner, dan stiker tetap memakai warna terang dengan teks hitam |


Tombol mode: ikon matahari (terang) ↔ ikon bulan di chip lavender (gelap).

### 2.5 Tipografi


| Peran                             | Font                                | Catatan                             |
| --------------------------------- | ----------------------------------- | ----------------------------------- |
| Judul, angka statistik, nama buku | **Space Grotesk** (Bold/SemiBold)   | Karakter geometris, khas desain ini |
| Isi, label, tabel, tombol kecil   | **Inter** (Regular/Medium/SemiBold) |                                     |


Skala (estimasi):


| Gaya           | Ukuran / Line-height | Weight       | Contoh                                                     |
| -------------- | -------------------- | ------------ | ---------------------------------------------------------- |
| Display angka  | 32 / 40              | 700          | "18", "02" di kartu statistik                              |
| H1 halaman     | 40 / 48              | 700          | "Meja sirkulasi", "Pinjamanku"                             |
| H2 section     | 24 / 32              | 700          | "Lagi kamu baca", "Riwayat terbaru"                          |
| H3 judul kartu | 20 / 28              | 700          | "Laskar Pelangi", "Catat peminjaman"                       |
| Body           | 14 / 20              | 400          | Subjudul halaman, isi banner                               |
| Label / tombol | 14 / 20              | 600          | Tombol, item menu                                          |
| Caption        | 12 / 16              | 400–500      | Metadata (NIS, kode eksemplar), footer, catatan bawah form |
| Overline       | 12 / 16              | 600, kapital | "PERPUSTAKAAN / RUANG SISWA", header tabel                 |


Catatan: di screenshot beberapa teks kecil tampak di bawah 12 px (mis. judul di sampul mini, catatan kaki). Di aplikasi, **batas minimum 12 px** untuk teks informatif.

### 2.6 Spacing (skala 4 pt)

`4 · 8 · 12 · 16 · 24 · 32 · 48`


| Pemakaian                    | Nilai  |
| ---------------------------- | ------ |
| Padding dalam kartu          | 24     |
| Jarak antar kartu dalam grid | 24–32  |
| Jarak antar section          | 32–48  |
| Padding horizontal tombol    | 16–24  |
| Padding chip/stiker          | 4 × 12 |
| Jarak ikon ↔ teks            | 8      |


### 2.7 Bentuk, garis, dan bayangan


| Token                   | Nilai                                           | Pemakaian                                      |
| ----------------------- | ----------------------------------------------- | ---------------------------------------------- |
| `border-width`          | 2 px (kartu/tombol/input), 1 px (divider tabel) | Tetap, tidak berubah saat hover                |
| `radius-sm`             | 8                                               | Kotak cover kecil                              |
| `radius-md`             | 12–16                                           | Tombol, input, banner                          |
| `radius-lg`             | 20                                              | Kartu besar, sidebar, panel                    |
| `radius-pill`           | 999                                             | Stiker status, chip filter, badge              |
| `shadow-card`           | offset 4 × 4, blur 0, warna `ink`               | Kartu, panel, input pencarian, kartu statistik |
| `shadow-card-hover`     | offset 8 × 8, blur 0                            | Kartu saat disorot (kartu naik 4 px)           |
| `shadow-button`         | offset 4 × 4, blur 0                            | Tombol normal                                  |
| `shadow-button-pressed` | offset 1 × 1, blur 0                            | Tombol ditekan (tombol bergeser 3 px)          |


Kartu dan stiker boleh sedikit miring (±1–2°) untuk kesan "tempel" (notifikasi berhasil, label "Masuk dunia paralel"). Pakai hemat, hanya untuk momen hangat, bukan tabel atau form.

### 2.8 Ikon

Gaya garis (outline), stroke ±2 px, ukuran 20–24 px, warna `ink`. Dipakai: beranda, pencarian, buku terbuka, profil, pemindai (scan), kalender, jam, centang, panah keluar (↗), panah kembali, filter, matahari/bulan, kartu identitas. Ikon dekoratif berbentuk bintang 4 sudut (✦) dipakai sebagai penanda banner info dan logo kartu promo.

---

## 3. Layout

### 3.1 Kerangka halaman (desktop, 1440 px)

```
┌────────────┬──────────────────────────────────────────────┐
│  Sidebar   │  Topbar: breadcrumb (kiri) · tanggal · tema · avatar (kanan)
│  ±230 px   │  Judul halaman (H1) + subjudul
│  (kartu    │  Konten (grid)
│  melayang) │  ...
│            │  Footer: "Pelita Pustaka · SMA Pelita Bangsa" · "Butuh bantuan? Tanya petugas ↗"
└────────────┴──────────────────────────────────────────────┘

```

- Margin luar halaman ≈ 30 px. Sidebar adalah **kartu** (radius 20, border 2, shadow 4) setinggi konten, bukan panel yang menempel ke tepi.
- Konten dimulai ±30 px di kanan sidebar dan memakai grid 12 kolom.
- Jendela C# dengan lebar kurang dari 1100 px: sidebar boleh diciutkan menjadi ikon saja (lihat bagian 8).

### 3.2 Sidebar

Dari atas ke bawah:

1. **Logo**: kotak kuning 40 × 40 (radius 12, border 2) berisi ikon buku + teks "pelita pustaka." (Space Grotesk, huruf kecil, titik di akhir).
2. Label kecil "SMA PELITA BANGSA" (overline).
3. **Menu navigasi** (tinggi item ±48, radius 12):
   - Siswa: Beranda · Katalog · Pinjamanku · Profil
   - Petugas: Sirkulasi · Katalog · Siswa · Laporan
   - Aktif: latar `accent-blue`, teks putih, border 2, shadow 4 × 4
   - Tidak aktif: tanpa latar, teks `ink`, ikon di kiri
4. **Kartu promo**: latar lavender, ikon ✦, teks "Buku baru, perspektif baru.", jam buka "Buka Senin–Jumat 07.00–15.30 WIB".
5. **Blok akun** di bagian bawah: "MASUK SEBAGAI SISWA/PETUGAS" → nama → info (kelas + NIS, atau peran "Pustakawan") → tautan "Keluar akun ↗".

### 3.3 Topbar

- Kiri: breadcrumb overline, mis. `PERPUSTAKAAN / RUANG SISWA` atau `RUANG PETUGAS`.
- Kanan: tanggal (`Rabu, 21 Oktober 2026`), tombol tema (kotak 40 radius 12, border 2), avatar bulat pink dengan inisial ("AP", "BR").

---

## 4. Komponen

### 4.1 Tombol


| Varian  | Latar           | Teks       | Pemakaian                                           |
| ------- | --------------- | ---------- | --------------------------------------------------- |
| Primary | `accent-blue`   | putih, 600 | "Pinjam buku ini ↗", "Catat peminjaman ✓"           |
| Success | `accent-mint`   | `ink`      | "Catat pengembalian ✓"                              |
| Accent  | `accent-yellow` | `ink`      | "Lihat buku ↗", "Cari buku ↵", "Jelajahi katalog ↗" |
| Outline | putih           | `ink`      | "Lihat detail buku ↗", "Reset pencarian"            |


Spesifikasi: tinggi 40 (kecil) / 48 (utama, lebar penuh di kartu), radius 12–16, border 2, shadow 4 × 4. State:

- **Hover**: sedikit lebih terang atau tetap, kursor tangan.
- **Pressed**: tombol bergeser 3 px ke kanan-bawah, shadow mengecil dari 4 × 4 menjadi 1 × 1 (efek "ditekan masuk").
- **Focus (keyboard)**: ring 2 px `accent-blue` dengan jarak 2 px di luar border (wajib; belum ada di desain, **ditambahkan**).
- **Disabled**: latar abu `#E5E5E5`, teks `ink-muted`, tanpa shadow.
- **Loading**: teks diganti spinner kecil, lebar tombol tetap.

Label: kata kerja + objek, huruf kecil biasa, ikon di kanan (↗ untuk pindah halaman, ✓ untuk konfirmasi, ↵ untuk cari).

### 4.2 Input dan pencarian

- Tinggi 48, radius 12, border 2, latar putih (di form petugas: krem), ikon pencarian di kiri, ikon pemindai di kanan (form petugas).
- Kolom pencarian besar (Beranda, Katalog): lebar penuh, shadow 4 × 4, tombol kuning "Cari buku ↵" di dalam sisi kanan.
- Dropdown: ikon chevron, teks nilai terpilih ("Baik — lengkap dan layak baca", "Semua rak").
- Input tanggal: ikon kalender di kiri.
- Label field: Inter 12–14, 600, diberi nomor langkah di form petugas ("1. Cari siswa · nama atau NIS").
- Teks bantu di bawah field: caption `ink-muted`.
- State error (belum ada di desain, **ditambahkan**): border `#D93025`, pesan di bawah dengan ikon ⚠ + teks, bukan hanya warna.

### 4.3 Kartu

- Latar putih, border 2, radius 20, shadow 4 × 4, padding 24.
- **Hover** (kartu buku di katalog): kartu naik 4 px, shadow 8 × 8, latar berubah kuning `accent-yellow`.
- Varian berwarna: biru/mint/kuning/pink/lavender untuk kartu statistik, banner, dan kartu info.
- **Kartu statistik**: angka besar dua digit (`02`, `18`) + label kecil. Warna per makna, lihat 5.1.

### 4.4 Stiker status (pill)

Pill dengan border 2, teks 12 / 600, titik/ikon bulat di kiri. Selalu **warna + teks + simbol**.


| Stiker         | Latar    | Simbol       | Arti                             |
| -------------- | -------- | ------------ | -------------------------------- |
| Ready dipinjam | mint     | titik hijau  | Ada eksemplar tersedia           |
| Lagi dipinjam  | pink     | titik merah  | Semua eksemplar sedang dipinjam  |
| Telat nih      | kuning   | titik kuning | Lewat batas kembali              |
| Sudah kembali  | mint     | ✓            | Transaksi selesai                |
| Pinjam         | lavender | tanpa        | Jenis transaksi di tabel petugas |
| Kembali        | mint     | tanpa        | Jenis transaksi di tabel petugas |


### 4.5 Chip filter

Pill tinggi ±32, border 2. Aktif: latar `ink`, teks putih ("Semua buku", "Sedang dipinjam (2)"). Tidak aktif: putih. Chip peringatan "Terlambat (1)" berlatar kuning. Dropdown kecil "Pilihan kami ⌄" berlatar lavender.

### 4.6 Banner info

Strip lebar penuh, radius 16, border 2, ikon di kiri, judul tebal + satu baris keterangan.


| Warna    | Pemakaian                                                                  |
| -------- | -------------------------------------------------------------------------- |
| Kuning   | Peringatan/tips: "Duh, udah telat 3 hari nih…", "Nggak perlu muter-muter…" |
| Mint     | Ajakan positif: "Mau balikin? Langsung ke meja petugas."                   |
| Lavender | Identitas siswa                                                            |


### 4.7 Tabel

- Dibungkus kartu putih (border 2, radius 20, shadow 4 × 4).
- Header: latar lavender, radius 12, teks overline 12 / 600 kapital.
- Baris: tinggi ±76, dua baris teks per sel (utama 600 + sekunder 12 `ink-muted`), divider 1 px `#D9D9D9`.
- Catatan kaki tabel: caption, mis. "4 transaksi terbaru dari 30 hari ini · Semua dicatat oleh Bu Rani".
- Kolom Siswa: **Riwayat siswa** punya Buku/Transaksi, Dipinjam, Batas kembali, Dikembalikan, Status. **Riwayat petugas** punya Waktu/ID, Siswa, Buku/Eksemplar, Jenis, Batas/Kembali.

### 4.8 Kartu buku

Dua bentuk:

- **Grid (Katalog)**: kotak cover krem (border 2, radius 16) → stiker status → judul (20, 700) → penulis → "Rak F-03 · B2 · 014" (600) → "3 dari 5 eksemplar tersedia" → tombol kuning "Lihat buku ↗" lebar penuh.
- **Horizontal (Beranda, Pinjamanku)**: cover kecil 80–100 di kiri; kanan: stiker + judul + metadata; bawah: strip batas kembali.

### 4.9 Kartu batas kembali

Kotak berwarna di dalam kartu pinjaman: overline "BATAS KEMBALI" → tanggal besar (Space Grotesk 28–32) → keterangan. Kuning = sudah lewat ("Sudah lewat 3 hari. Yuk, balikin hari ini."). Mint = aman ("Masih 7 hari lagi. Selamat lanjut baca!").

### 4.10 Notifikasi (toast)

Kartu mint miring ±2°, ikon konfeti, tombol ✕ di kanan atas, judul "Yeay, berhasil dipinjam!", detail satu baris, tautan "Lihat Pinjamanku ↗". Tampil 5 detik, bisa ditutup manual. Posisi: kanan atas konten.

### 4.11 Empty state

Kartu lavender di dalam kartu putih: ikon kaca pembesar, judul "Yah, bukunya nggak ketemu 😭 Coba kata kunci lain yuk!", keterangan hasil ("Hasil untuk "naga di kantin" · 0 buku"), tombol outline "Reset pencarian".

### 4.12 Paginasi

Tombol bulat 32–40, border 2. Aktif: latar `ink`, teks putih. Panah kiri/kanan di ujung. Di bawah: "Status buku diperbarui setiap transaksi petugas."

---

## 5. Layar

### 5.1 Beranda siswa (terang &amp; gelap)

1. **Hero** biru (lebar ±2/3): overline kuning "CERITA BARU NUNGGUIN KAMU ✦", "Halo, Alya! 👋", dua baris ajakan, garis zig-zag kuning, tombol kuning "Jelajahi katalog ↗". Kanan: tumpukan sampul buku miring + ikon kilau.
2. **Kartu anggota** lavender (±1/3): avatar bulat, nama, "XI IPA 2 · NIS 11240", barcode, "Aktif · Tahun ajaran 2026/2027".
3. **Kolom pencarian** besar.
4. **Tiga kartu statistik**: `02` Dipinjam (mint) · `01` Terlambat (pink) · `12` Dikembalikan (kuning).
5. **Lagi kamu baca**: dua kartu pinjaman horizontal + strip status di bawah (kuning "Telat 3 hari", mint "Masih 7 hari").
6. **Buat bacaan berikutnya**: tiga kartu buku (Ready dipinjam, judul, penulis, rak, "Lihat buku ↗").
7. **Banner kuning** tips rak.

### 5.2 Katalog buku

Judul "Cari bacaanmu." → kolom pencarian → chip kategori (Semua buku, Fiksi Indonesia, Fantasi, Pengembangan diri, Sejarah) → dua kolom:

- Kiri (±220): kartu **Filter buku** (Kategori radio, Ketersediaan radio, Lokasi rak dropdown, tautan "Reset") + kartu kuning "Biar nggak nyasar" (F = Fiksi, N = Nonfiksi).
- Kanan: "Koleksi pilihan", "Menampilkan 6 dari 5.240 buku", dropdown urutan, grid **3 kolom** kartu buku, paginasi.

### 5.3 Detail buku

Judul "Kenalan sama bukunya." + breadcrumb + tautan "← Kembali ke katalog".

- Kiri: kartu lavender dengan sampul besar miring dan label miring "✦ MASUK DUNIA PARALEL"; di bawahnya kartu kuning "Petualangan dimulai dari rak F-03."
- Kanan: chip kategori + ID buku → judul besar (Bumi) → penulis → penerbit · tahun · halaman → **kartu mint** (stiker "Ready dipinjam", "3 dari 5 tersedia", overline "LOKASI PASTINYA 📍", kode rak besar **F-03 · B2 · 014**, kotak putih "Kalau dipinjam hari ini: Kembali 28 Oktober 2026", tombol biru "Pinjam buku ini ↗", catatan konfirmasi petugas).
- "Tentang buku ini" + chip tema (kuning, pink, lavender).
- "Cek eksemplarnya": kartu putih dengan dua kotak, mint "3 siap dibawa pulang" (daftar kode) dan pink "2 lagi dipinjam" (daftar kode).
- Banner kuning penutup.

### 5.4 Pinjamanku

Kartu identitas lavender (nama, kelas, NIS, pil "12 buku sudah kembali ✦") → banner peringatan kuning (jika ada telat) → tab chip (Sedang dipinjam (2) aktif · Riwayat (12) · Terlambat (1)) → "Masih bareng kamu": dua kartu pinjaman (cover, stiker, judul, penulis, kode eksemplar + ID transaksi, tanggal pinjam, kartu batas kembali, lokasi pengembalian, tombol outline "Lihat detail buku ↗") → "Riwayat terbaru" tabel 3 baris + tautan "Lihat 12 catatan ↗" → banner mint "Mau balikin?".

### 5.5 Meja sirkulasi (petugas)

Judul "Meja sirkulasi" + subjudul "Cari siswa, cek buku, catat. Antrean jalan, riwayat aman."

1. Tiga kartu statistik: `18` Pinjam hari ini (biru) · `12` Kembali hari ini (mint) · `03` Perlu dicek (kuning).
2. Dua panel berdampingan:
   - **Catat peminjaman** (putih): ikon biru → langkah 1 cari siswa (hasil: kartu lavender nama + NIS + kelas + status anggota + jumlah pinjaman aktif/terlambat) → langkah 2 cari buku (hasil: kartu krem + stiker ketersediaan) → langkah 3 tanggal pinjam + batas kembali → banner peringatan kuning bila siswa punya buku terlambat → tombol biru "Catat peminjaman ✓" → catatan kaki.
   - **Catat pengembalian** (latar lavender muda): ikon mint → pencarian pinjaman (NIS/buku/kode) → kartu pinjaman (stiker "Telat nih", cover, data siswa, tanggal dipinjam/batas/diterima, strip kuning "Terlambat 3 hari · konfirmasi ke siswa sebelum menyimpan.") → dropdown "Kondisi buku saat diterima" → tombol mint "Catat pengembalian ✓".
3. **Riwayat transaksi hari ini**: kolom pencarian + dropdown jenis + chip tanggal kuning, tabel 4 baris, catatan kaki.

### 5.6 Etalase status

Halaman referensi (bukan layar produksi): empty state, notifikasi berhasil, peringatan terlambat, kartu saat disorot (naik 4 px, shadow 4→8), tombol saat ditekan (geser 3 px, shadow 4→1), dan deretan tiga stiker status. Pakai sebagai acuan perilaku state.

---

## 6. Interaksi dan gerak


| Interaksi         | Perilaku                                                | Durasi           |
| ----------------- | ------------------------------------------------------- | ---------------- |
| Hover kartu       | Naik 4 px, shadow 4 → 8, latar jadi kuning (kartu buku) | 150 ms, ease-out |
| Tekan tombol      | Geser 3 px, shadow 4 → 1                                | 100 ms           |
| Notifikasi muncul | Masuk dari kanan atas, sedikit miring                   | 250 ms           |
| Ganti tema        | Transisi warna latar &amp; teks                         | 200 ms           |


Hormati pengaturan "kurangi animasi" Windows: matikan transisi dan tampilkan state akhir langsung.

---

## 7. Konten dan nada bahasa

**Siswa** (santai, "kamu", sedikit emoji, kalimat pendek): "Halo, Alya!", "Yeay, berhasil dipinjam!", "Duh, udah telat 3 hari nih. Yuk balikin sebelum dendanya nambah", "Nggak perlu muter-muter."

**Petugas** (netral, ringkas, tanpa emoji): "Catat peminjaman", "Satu transaksi, satu catatan rapi.", "Terlambat 3 hari · konfirmasi ke siswa sebelum menyimpan."

Aturan:

- Judul halaman huruf kecil biasa, akhiri titik bila bernada kalimat ("Kenalan sama bukunya.").
- Tanggal: `21 Oktober 2026` (panjang) dan `21 Okt 2026` (tabel).
- Kode rak: `F-03 · B2 · 014` (zona-rak · sisi+tingkat · nomor urut).
- Kode eksemplar: `E-0142-01`; ID transaksi: `TR-2718`; ID buku: `BK-0142`.
- Angka statistik dua digit ("02", "18").
- Teks tombol: kata kerja + objek; maksimal tiga kata bila memungkinkan.

---

## 8. Aksesibilitas dan catatan implementasi C#

### Aksesibilitas

- Teks `ink` (`#111`) di atas semua warna aksen lulus kontras WCAG AA (≥ 4.5:1). **Teks putih di atas** `accent-blue` `#3B5BFF` perlu diverifikasi: jika &lt; 4.5:1 untuk teks kecil, gelapkan biru ke ±`#2F4BE0` atau pakai teks 14 px bold.
- Tautan biru di atas krem: cek kontras; di mode gelap pakai mint.
- Status selalu ada teks + simbol.
- Navigasi keyboard: urutan Tab = sidebar → topbar → konten; Enter/Space mengaktifkan tombol; Esc menutup notifikasi/dropdown.
- Target klik minimal 32 × 32 px (desktop), ideal 40+.
- Fokus terlihat jelas (ring 2 px biru, kontras ≥ 3:1).

### Pemetaan ke C#


| Kebutuhan              | WPF                                                                                          | WinForms                                                                 |
| ---------------------- | -------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------ |
| Token warna &amp; font | `ResourceDictionary` (`Colors.xaml`, `Typography.xaml`)                                      | Kelas statis `Theme`                                                     |
| Kartu + shadow keras   | `Border` + `Border` kedua di belakang (offset 4,4, tanpa blur)                               | Panel kustom dengan `OnPaint` (gambar persegi bayangan dulu, lalu kartu) |
| Tombol tekan           | `ControlTemplate` + `Trigger` (`IsPressed` → `TranslateTransform` 3,3 dan shadow offset 1,1) | Kontrol turunan `Button` dengan state pressed di `OnPaint`               |
| Stiker status          | `Border` `CornerRadius=999` + `Ellipse` + `TextBlock`                                        | Panel rounded + `Label`                                                  |
| Mode gelap             | `DynamicResource` + ganti `ResourceDictionary` saat runtime                                  | Ganti objek `Theme` lalu `Invalidate()`                                  |
| Font                   | Tanam Space Grotesk &amp; Inter sebagai resource aplikasi                                    | Muat lewat `PrivateFontCollection`                                       |


Saran: **WPF** lebih mudah untuk desain ini (rounded corner, bayangan offset, tema dinamis, animasi hover). WinForms bisa, tapi hampir semua komponen harus digambar sendiri.

### Responsivitas jendela

- ≥ 1280: tata letak penuh seperti desain.
- 1024–1279: grid katalog 2 kolom, kartu statistik tetap 3 kolom.
- &lt; 1024: sidebar menciut jadi ikon (lebar 72), panel "Catat peminjaman/pengembalian" ditumpuk vertikal.

---

## 9. Yang belum ada di desain (disarankan ditambah)

- State **error** dan **disabled** untuk input dan tombol.
- Ring **fokus** keyboard.
- **Loading/skeleton** untuk katalog dan tabel.
- Dialog **konfirmasi** (mis. batal catat, keluar akun).
- Tampilan **Siswa** dan **Laporan** petugas, **Profil** siswa, dan **Login**.
- Format **denda** / konfirmasi keterlambatan (tersirat di desain, belum tampil sebagai komponen).


---

## 10. Implementasi di aplikasi (C# WinForms)

Redesign mengikuti dokumen ini dan file Figma. Ringkasan pemetaannya:

| Desain | Kode |
| ------ | ---- |
| Token warna terang/gelap | `Theme.Light` / `Theme.Dark` (record `Palette`), mode aktif di `Theme.Current`, ganti lewat `Theme.Toggle()` |
| Garis 2 px, bayangan 4×4 (hover 8×8, ditekan 1×1), radius | `Theme.Metrics` |
| Space Grotesk (judul) dan Inter (teks) | `Theme.Fonts.Display()` / `Body()`; dimuat dari `assets/fonts`, fallback Segoe UI |
| Ukuran px Figma di layar berskala (125%, 150%) | `Theme.S(px)` mengalikan semua ukuran dengan skala DPI |
| Kartu, tombol, input, stiker, stat tile, tabel, banner, toast, empty state | `Controls/` (`BrutalPanel`, `BrutalButton`, `BrutalTextBox`, `StatusSticker`, `StatTile`, `BrutalTable`, `InfoBanner`, `ToastCard`, `EmptyStateCard`, `BookCard`, `BookRow`) |
| Sidebar melayang + topbar | `Forms/AppShell/Sidebar.cs`, `HeaderBar.cs` |
| Menu per peran | `Pengguna.AmbilMenu()` dioverride `Siswa` dan `Pustakawan` (polimorfisme) |

Layar per peran:

- **Siswa:** Beranda · Katalog · Detail buku · Pinjamanku · Profil. Tombol "Pinjam buku ini" hanya menampilkan pesan ke meja petugas.
- **Petugas:** Meja sirkulasi · Katalog (tambah/ubah/hapus buku) · Data siswa · Laporan.

Poin di bagian 9 yang sekarang sudah ada: tombol nonaktif, ring fokus keyboard, pesan error di form, dialog konfirmasi hapus, layar Login, Profil, Data siswa, dan Laporan, serta toast denda saat pengembalian. Etalase komponen bisa dilihat dengan `PerpustakaanPelitaBangsa.exe --gallery`.
