# DRAF ISI LAPORAN TUGAS AKHIR PBO

Draf ini mengikuti urutan template "Pertemuan 15 dan 16 - Tugas Akhir PBO". Teks di antara tanda **[ ... ]** harus dilengkapi atau dicek kelompok. Format Word: Times New Roman 12 pt, spasi single, baris pertama menjorok 1 cm, margin 3 cm.

---

## SAMPUL

- **Nama dan NIM:** Rena Ade Widya (2507431021); Fadlan Ahmad Kamil (2507431064); Ribby Julina Bangun (2507431055)
- **Program Studi:** Teknik Multimedia Digital **[cek: draf UAS sebelumnya menulis ini, sedangkan template menulis "Teknik Informatika"]**
- **Judul Tugas Akhir:** Aplikasi Manajemen Perpustakaan SMA Pelita Bangsa "Pelita Pustaka" Berbasis C# dan SQL Server
- **Dosen Pengampu:** Aryajaya Alamsyah, S.Kom., M.Kom., MTA.
- **Hari/Tanggal, Waktu, Tempat:** **[diisi sesuai jadwal presentasi]**

**Judul halaman isi (14 pt, maksimal 15 kata dan 3 baris):**
APLIKASI MANAJEMEN PERPUSTAKAAN SMA PELITA BANGSA "PELITA PUSTAKA" BERBASIS C# DAN SQL SERVER

Rena Ade Widya, Fadlan Ahmad Kamil, Ribby Julina Bangun
Teknik Multimedia Digital, Politeknik Negeri Jakarta

---

## PENDAHULUAN

Pengelolaan perpustakaan sekolah yang masih bergantung pada buku catatan sering menimbulkan masalah. Data buku sulit dicari, status ketersediaan tidak selalu sesuai dengan kondisi rak, dan petugas harus menghitung tenggat serta denda secara manual. Pada studi kasus SMA Pelita Bangsa, perpustakaan memiliki lebih dari 5.000 koleksi yang dicatat dengan cara tersebut, sehingga antrean di meja sirkulasi panjang dan riwayat peminjaman rawan hilang atau salah catat.

Untuk menjawab masalah itu, kelompok kami mengembangkan aplikasi desktop "Pelita Pustaka" menggunakan bahasa C# dan Windows Forms pada .NET 10, dengan SQL Server Express sebagai basis data. Aplikasi menerapkan konsep Pemrograman Berorientasi Objek, antara lain pewarisan, polimorfisme, enkapsulasi, dan penanganan *exception*. Keluaran proyek ini adalah aplikasi desktop Windows berupa berkas executable (`PerpustakaanPelitaBangsa.exe`) yang dapat dijalankan langsung dengan klik ganda. Ada dua peran pengguna: siswa, yang mencari buku dan memantau pinjamannya, serta petugas, yang mencatat peminjaman dan pengembalian, mengelola katalog, melihat data siswa, dan membaca laporan.

Tujuan pengembangan ini ada empat: (1) mengganti pencatatan manual dengan sistem digital, (2) mempermudah pencarian dan pengelolaan koleksi, (3) mencatat peminjaman dan pengembalian lengkap dengan tenggat, keterlambatan, dan denda, dan (4) menerapkan konsep PBO pada aplikasi yang bisa dipakai sungguhan.

---

## ARSITEKTUR DAN DESAIN SISTEM

### Kebutuhan Perangkat Keras dan Lunak

Aplikasi dikembangkan dan diuji pada perangkat berikut.

| Komponen | Kebutuhan |
|---|---|
| Sistem operasi | Windows 10 atau 11, 64-bit |
| Prosesor dan memori | Prosesor 64-bit dua inti atau lebih, RAM 4 GB atau lebih **[rekomendasi, cocokkan dengan laptop uji]** |
| Layar | Resolusi minimal 1024 × 640; tampilan menyesuaikan skala DPI |
| Runtime | .NET 10 Desktop Runtime (x64) terpasang di komputer yang menjalankan `.exe` |
| Basis data | SQL Server Express, instance `SQLEXPRESS`, database `pbo_perpustakaan` |
| Pustaka | `Microsoft.Data.SqlClient` (NuGet) |
| Alat pengembangan | Visual Studio atau `dotnet` CLI, SQL Server Management Studio, Figma (desain), Balsamiq (wireframe) |

**[Jika template memakai Tabel 1 di bagian ini, letakkan tabel di atas sebagai Tabel 1: Kebutuhan perangkat keras dan lunak.]**

### Narasi dan Alur Proses Bisnis

Alur dimulai dari login. Pengguna memilih peran (siswa atau petugas), mengisi username atau NIS dan password, lalu sistem mencocokkannya dengan tabel `pengguna` di SQL Server. Password disimpan sebagai hash PBKDF2-SHA256 dengan salt acak. Bila database tidak tersedia, login ditolak (*fail-closed*), sehingga berkas teks tidak pernah menjadi sumber autentikasi.

Setelah masuk, siswa mencari buku di katalog dengan kata kunci, kategori, status ketersediaan, dan lokasi rak. Siswa membuka detail buku untuk melihat sampul, lokasi rak, dan status. Peminjaman tidak dicatat sendiri oleh siswa: siswa datang ke meja sirkulasi, lalu petugas yang mencatatnya.

Di meja sirkulasi, petugas mencari siswa (nama atau NIS, boleh dipindai dengan pembaca barcode) dan buku (judul atau kode), lalu menekan "Catat peminjaman". Sistem memeriksa kuota (maksimal 3 pinjaman aktif per siswa) dan ketersediaan buku, kemudian menetapkan tenggat 7 hari. Saat buku kembali, petugas memilih pinjaman, memilih kondisi buku (baik, rusak ringan, rusak berat), dan sistem menghitung denda Rp 1.000 untuk tiap hari keterlambatan. Ketersediaan buku dihitung ulang dari pinjaman aktif setiap data dimuat, sehingga tidak bisa berselisih dengan transaksi.

Aksi pinjam, kembali, tambah, dan ubah buku disimpan dalam satu transaksi SQL, sedangkan hapus buku memakai satu perintah SQL yang atomik. Jika penyimpanan gagal, aksi dibatalkan dan data kembali seperti semula. Salinan cadangan ditulis ke `buku.txt` dan `transaksi.txt`. Petugas membaca hasilnya di halaman Laporan: total koleksi, jumlah pinjaman aktif, jumlah terlambat, total denda, grafik sirkulasi 6 bulan, dan daftar semua transaksi.

**[Sisipkan diagram alur (flowchart) sederhana: Login → pilih peran → menu → proses → simpan ke database. Bisa dibuat di Figma.]**

### Hak Akses dan Modularisasi

Aplikasi memakai kelas abstrak `Pengguna` dengan dua turunan, `Siswa` dan `Pustakawan`. Tiap turunan menimpa (*override*) `LabelPeran` dan `AmbilMenu()`, jadi menu yang tampil berbeda per peran tanpa percabangan `if` di setiap layar (polimorfisme).

| Peran | Menu | Hak akses |
|---|---|---|
| Siswa | Beranda, Katalog, Pinjamanku, Profil | Mencari dan melihat buku, memantau pinjaman dan riwayat sendiri, melihat profil. Tidak bisa mengubah data. |
| Petugas | Meja sirkulasi, Katalog, Data siswa, Laporan | Mencatat peminjaman dan pengembalian, tambah, ubah, dan hapus buku, melihat data siswa dan laporan. |

Kode dibagi menjadi modul berikut.

| Modul | Isi | Tanggung jawab |
|---|---|---|
| `Models/` | `Buku`, `Transaksi`, `Pengguna`, `Siswa`, `Pustakawan`, `ProfilPengguna` | Data dan aturan sederhana per objek |
| `Services/` | `PerpustakaanService`, `DatabaseHelper`, `Peminjaman`, `DemoData` | Aturan bisnis (kuota, tenggat, denda, validasi) dan akses SQL Server |
| `Controls/` | `BrutalPanel`, `BrutalButton`, `BrutalTable`, `BookCard`, dan lainnya | Komponen UI yang dipakai ulang di semua layar |
| `Forms/` | `MainForm`, `AppShell`, `Views/` | Shell aplikasi dan satu layar per fitur |
| `Tests/` | Proyek xUnit | Pengujian otomatis |

Pemisahan ini membuat aturan bisnis dapat diuji tanpa membuka layar, dan tampilan memanggil service untuk data dan transaksi (hanya proses login yang langsung memanggil helper autentikasi).

### Desain User Interface

Desain awal dibuat hitam putih sebagai wireframe, lalu dikembangkan menjadi desain akhir bergaya neo-brutalism di Figma. Wireframe mencakup 11 layar: login, beranda, katalog, detail buku, pinjamanku, dan profil (siswa), serta meja sirkulasi, katalog petugas, data siswa, laporan, dan dialog tambah buku (petugas).

- **Gambar 1** Desain Login. *(Figma, halaman "Wireframe", bingkai "Login")*
- **Gambar 2** Desain Menu Utama. *(bingkai "Siswa · Beranda")*
- **Gambar 3** Desain Transaksi. *(bingkai "Petugas · Meja sirkulasi")*

**[Template meminta wireframe dibuat dengan Balsamiq. Wireframe di Figma bergaya sama; bila dosen mensyaratkan Balsamiq, gambar ulang tiga layar ini di Balsamiq.]**

---

## HASIL DAN PEMBAHASAN

### Entity Relation Diagram

Basis data `pbo_perpustakaan` terdiri dari tiga tabel. Tabel `buku` menyimpan koleksi dengan kunci utama `kode_buku`. Tabel `transaksi` menyimpan satu baris per peminjaman dengan kunci utama `id_transaksi` dan kunci tamu `kode_buku` yang mengacu ke `buku` (satu buku ke banyak transaksi, `ON DELETE CASCADE`). Tabel `pengguna` menyimpan akun beserta hash dan salt password, peran (`admin` atau `siswa`), serta nama lengkap, NIS, dan kelas untuk siswa. Hubungan `pengguna` ke `transaksi` berjalan lewat NIS (`nis_peminjam`) tanpa kunci tamu, agar riwayat tetap utuh walaupun akun dihapus. Karena riwayat peminjaman harus tetap ada, aplikasi menolak menghapus buku yang pernah dipinjam.

- **Gambar 4.** Desain ERD. *(`docs/laporan/erd.png`)*

### Tampilan Aplikasi Pelita Pustaka

Aplikasi berjalan sebagai satu jendela dengan sidebar di kiri dan area kerja di kanan. Mode terang dan gelap tersedia lewat tombol di pojok kanan atas, dan pilihan itu diingat sampai aplikasi dibuka lagi.

**Halaman Login.** Pengguna memilih tab peran Siswa atau Petugas, mengisi username atau NIS dan password, lalu menekan Masuk. Pesan gagal login sama untuk username tidak dikenal maupun password atau peran yang salah, sehingga tidak membocorkan akun mana yang ada.

- **Gambar 5.** Halaman Login. *(ambil tangkapan baru dari aplikasi; `screenshots/31_login_figma.png` sudah lama)*

**Halaman Menu Utama.** Siswa disambut Beranda berisi kartu anggota, kolom pencarian, ringkasan pinjaman (dipinjam, terlambat, dikembalikan), dan daftar buku yang sedang dipinjam. Petugas mendarat di Meja sirkulasi.

- **Gambar 6.** Halaman Menu Utama. *(`docs/laporan/app-siswa-beranda.png`)*

**Halaman Transaksi.** Di Meja sirkulasi, petugas mengisi tiga langkah: cari siswa, cari buku, lalu catat. Panel di sebelahnya mencatat pengembalian dan kondisi buku. Seluruh langkah bisa dikerjakan lewat keyboard atau pemindai barcode: ketik NIS atau kode buku, lalu Enter.

- **Gambar 7.** Halaman Transaksi. *(`docs/laporan/app-petugas-sirkulasi.png`)*

**Halaman lain-lain.** Katalog menampilkan 6 buku per halaman dengan pencarian, kategori, dan filter. Data siswa dan Laporan menampilkan tabel 10 baris per halaman dengan tombol halaman berikutnya. Laporan juga memuat grafik sirkulasi 6 bulan terakhir.

- **Gambar 8.** Halaman Laporan. *(`docs/laporan/app-petugas-laporan.png`)*

Tangkapan lain bila dibutuhkan: `app-siswa-katalog.png`, `app-siswa-pinjamanku.png`, `app-siswa-profil.png`, `app-petugas-siswa.png`, dan `app-petugas-katalog.png`.

### Hasil Kompilasi Aplikasi (.exe)

Aplikasi dikompilasi dalam mode Release untuk Windows 64-bit dengan perintah berikut.

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o publish/win-x64
```

Hasilnya satu folder `publish/win-x64/` berukuran sekitar 12 MB. Berkas utamanya `PerpustakaanPelitaBangsa.exe`, ditemani `PerpustakaanPelitaBangsa.dll`, pustaka `Microsoft.Data.SqlClient`, folder `assets/fonts` (Space Grotesk dan Inter), folder `book-covers` (20 sampul buku), serta `buku.txt` dan `transaksi.txt` sebagai data cadangan. Aplikasi dibuat *framework-dependent*, jadi komputer tujuan cukup memasang .NET 10 Desktop Runtime dan menyiapkan SQL Server Express; ukuran paket tetap kecil.

Pada proses publish langsung dari folder proyek muncul galat `MSB3094` karena path folder mengandung spasi dan tanda apostrof. Solusinya, proyek disalin ke folder sementara tanpa karakter tersebut, dipublikasikan di sana, lalu hasilnya disalin kembali ke `publish/win-x64/`.
Berkas `.exe` hasil kompilasi diuji dengan menjalankan self-check (`PerpustakaanPelitaBangsa.exe --test`) pada mode database tidak tersedia. Seluruh verifikasi lolos: serialisasi model, pemuatan 9 buku dan 7 transaksi dari berkas cadangan, login ditolak tanpa database (*fail-closed*), proteksi hapus buku yang sedang dipinjam, dan penghitungan pinjaman aktif.

- **Gambar 9.** Hasil kompilasi: isi folder `publish/win-x64/`. **[ambil tangkapan layar File Explorer]**
- **Gambar 10.** Aplikasi berjalan dari `PerpustakaanPelitaBangsa.exe`. **[klik ganda .exe di komputer yang sudah punya SQL Server, lalu tangkap layar halaman login]**

### Hasil Pengujian Perangkat Lunak

Pengujian dilakukan dengan dua cara. Pertama, pengujian otomatis memakai xUnit: pada pengujian terakhir 119 tes lulus dan 4 dilewati (tes integrasi SQL Server yang hanya berjalan bila database uji terpisah disiapkan). Tes itu mencakup model, aturan tenggat dan denda, layanan, keamanan data, tema, skala layar, dan layar untuk kedua peran. Kedua, pengujian fungsi oleh pengguna lewat aplikasi.

**Tabel 2** Pengujian perangkat lunak

| Hak Akses | Sub-modul | Fungsi | Hasil | Ket |
|---|---|---|---|---|
| Semua | Login | Masuk dengan username atau NIS, password, dan peran yang benar | Berhasil | Hash PBKDF2-SHA256 |
| Semua | Login | Password salah, username tak dikenal, peran salah | Berhasil | Ditolak dengan pesan yang sama |
| Semua | Login | Database mati | Berhasil | Login ditolak, tidak jatuh ke berkas teks |
| Siswa | Katalog | Cari buku dan filter kategori, ketersediaan, rak | Berhasil | |
| Siswa | Katalog | Buka detail buku dan kembali ke posisi semula | Berhasil | Pencarian dan halaman tetap |
| Siswa | Pinjamanku | Lihat pinjaman aktif, batas kembali, status telat, dan riwayat | Berhasil | |
| Siswa | Profil | Lihat kartu anggota dan ganti mode terang/gelap | Berhasil | Pilihan tersimpan |
| Petugas | Sirkulasi | Catat peminjaman, tenggat 7 hari | Berhasil | |
| Petugas | Sirkulasi | Menolak pinjaman ke-4 oleh siswa yang sama | Berhasil | Kuota 3 pinjaman aktif |
| Petugas | Sirkulasi | Catat pengembalian dan kondisi buku | Berhasil | Denda Rp 1.000 per hari terlambat |
| Petugas | Buku | Tambah buku dengan validasi input | Berhasil | Field wajib, tanpa karakter pipa |
| Petugas | Buku | Hapus buku yang punya riwayat | Berhasil | Ditolak dengan pesan |
| Petugas | Data siswa | Cari siswa dan pindah halaman (10 baris per halaman) | Berhasil | |
| Petugas | Laporan | Statistik, grafik 6 bulan, dan daftar transaksi | Berhasil | |
| Sistem | Penyimpanan | Gagal simpan ke database | Berhasil | Aksi dibatalkan, data kembali |
| Sistem | Kompilasi | `dotnet publish` Release win-x64 menghasilkan `.exe` | Berhasil | Folder 12 MB; lihat Hasil Kompilasi |
| Sistem | Kompilasi | `PerpustakaanPelitaBangsa.exe --test` (database tidak tersedia) | Berhasil | Semua verifikasi logika bisnis lolos |

**[Kolom Hasil bersumber dari tes otomatis yang sudah lulus. Sebelum dikumpulkan, jalankan tiap skenario sekali secara manual di aplikasi dan ubah "Berhasil" bila ada yang berbeda. Salin tabel ke Word dengan spasi single dan jarak 6 pt sesudah.]**

---

## KESIMPULAN DAN SARAN

**Kesimpulan.** Aplikasi "Pelita Pustaka" berhasil menggantikan pencatatan manual perpustakaan SMA Pelita Bangsa dengan sistem digital berbasis C# dan SQL Server. Aplikasi memisahkan dua peran dengan menu berbeda lewat polimorfisme, mengelola katalog, peminjaman, pengembalian, kuota, tenggat, dan denda, serta menyimpan data dengan aman: password di-hash, setiap aksi disimpan dalam satu transaksi SQL, dan buku berriwayat tidak bisa dihapus. Aplikasi berhasil dikompilasi menjadi berkas `.exe` Windows 64-bit yang siap dijalankan, dan pengujian otomatis menunjukkan aturan bisnis dan layar berjalan sesuai rancangan.

**Saran.** Pengembangan berikutnya dapat mencakup: (1) fitur ganti password dan kelola akun, karena akun saat ini dibuat langsung di database, (2) ekspor laporan ke PDF atau Excel, (3) installer Windows agar mudah dipasang di laboratorium sekolah, dan (4) pembatasan percobaan login berulang untuk keamanan tambahan.
