**‘’PENGEMBANGAN SISTEM INFORMASI MANAJEMEN PERPUSTAKAAN SMA PELITA BANGSA BERBASIS C\#’’**

Disusun untuk memenuhi tugas Ujian Akhir Semester pada mata kuliah: Pemograman Berbasis Objek

Dosen Pengampu: Arya

 

 

 

 

 

 

 

 

*Disusun oleh:*

  **Rena Ade Widya  		              2507431021**

**Fadlan Ahmad Kamil  		2507431064**

              **Ribby Julina Bangun  		  25074310**

**PROGRAM STUDI TEKNIK MULTIMEDIA DIGITAL**

**POLITEKNIK NEGERI JAKARTA**

**2026**

1.1 Latar Belakang

Perkembangan teknologi informasi telah memberikan kemudahan dalam berbagai bidang, salah satunya dalam pengelolaan data dan administrasi perpustakaan. Pengelolaan perpustakaan secara manual masih memiliki berbagai keterbatasan, terutama dalam pencatatan data buku, proses peminjaman dan pengembalian, serta pencarian informasi koleksi buku.

Pada studi kasus SMA Pelita Bangsa, perpustakaan memiliki lebih dari 5.000 koleksi buku yang masih dikelola menggunakan buku catatan secara manual. Kondisi tersebut dapat menimbulkan berbagai permasalahan, seperti antrean panjang, kesulitan melacak riwayat peminjaman, risiko kehilangan data, serta proses pencarian buku yang membutuhkan waktu cukup lama.

Berdasarkan permasalahan tersebut, dikembangkan sebuah aplikasi manajemen perpustakaan berbasis C\# (C-Sharp) dengan menerapkan konsep Pemrograman Berorientasi Objek (Object-Oriented Programming). Aplikasi ini dirancang untuk membantu pengelolaan data buku, pencarian koleksi, serta pencatatan transaksi peminjaman dan pengembalian buku secara digital.

Melalui pengembangan aplikasi ini, diharapkan pengelolaan perpustakaan SMA Pelita Bangsa menjadi lebih efektif, terstruktur, dan efisien. Selain itu, proyek ini juga menjadi bentuk penerapan konsep Pemrograman Berorientasi Objek dalam membangun perangkat lunak.

### 1.2 Rumusan Masalah

1. Bagaimana mengatasi pengelolaan data perpustakaan yang masih dilakukan secara manual?  
2. Bagaimana mempermudah proses pencarian dan pengelolaan koleksi buku?  
3. Bagaimana mengelola data peminjaman dan pengembalian buku secara digital?  
4. Bagaimana menerapkan konsep Pemrograman Berorientasi Objek menggunakan bahasa C\#?

### 1.3 Tujuan Pengembangan

1. Mengembangkan aplikasi manajemen perpustakaan berbasis C\#.  
2. Mempermudah pengelolaan dan pencarian data buku.  
3. Membantu pencatatan transaksi peminjaman dan pengembalian.  
4. Menerapkan konsep Pemrograman Berorientasi Objek dalam pengembangan aplikasi.

## **BAB II. PROGRES PENGERJAAN**

### **2.1 Progres Pengembangan**

### Berikut merupakan beberapa perkembangan yang telah dilakukan selama proses pengembangan aplikasi manajemen perpustakaan SMA Pelita Bangsa:

### 1\. Pengembangan Aplikasi Menggunakan C\#

### Aplikasi manajemen perpustakaan dikembangkan menggunakan bahasa pemrograman C\# dengan menerapkan konsep Pemrograman Berorientasi Objek (Object-Oriented Programming).

### 2. Uji Coba Kompilasi Aplikasi Menjadi File `.exe`

Aplikasi berhasil dikompilasi menjadi berkas executable mandiri (`PerpustakaanPelitaBangsa.exe`) berbasis .NET 10 Windows Forms (`win-x64`) pada direktori `publish/win-x64/`. Kendala path MSBuild akibat karakter spasi/apostrof telah diidentifikasi dan diselesaikan sehingga executable dapat didistribusikan dan dijalankan secara langsung tanpa crash.

### 3. Penambahan Fitur Login Multi-Peran

Fitur autentikasi memvalidasi username, password, dan peran melalui tabel `pengguna` pada SQL Server. Password demo disimpan sebagai hash PBKDF2-SHA256 dengan salt acak. Akun demo awal (`admin`/`admin` untuk Pustakawan dan `siswa`/`siswa` untuk Siswa) hanya dibuat saat tabel akun masih kosong. Jika database tidak tersedia, login ditolak; fallback flat-file hanya berlaku untuk data buku/transaksi.

* **Pustakawan**: hak akses pengelolaan buku, sirkulasi, dan laporan.
* **Siswa**: hak akses terbatas untuk katalog dan pemantauan pinjaman.

### 4. Integrasi Database SQL Server Express

Konektivitas menggunakan `Microsoft.Data.SqlClient` ke instance `localhost\SQLEXPRESS` pada database `pbo_perpustakaan`. `database/schema.sql` membuat tabel `pengguna`, `buku`, dan `transaksi`; `database/seed.sql` memasukkan 9 buku dan 7 transaksi contoh. Data buku/transaksi memakai fallback flat-file saat server berhenti; autentikasi login tidak memakai fallback.

### 5. Redesain Antarmuka Mengikuti Figma

Seluruh tampilan dibangun ulang mengikuti desain Figma "desain baru" bergaya neo-brutalism: sidebar melayang, kartu bergaris 2 px dengan bayangan tegas, mode terang dan gelap, serta ukuran yang mengikuti skala DPI layar. Menu tiap peran diambil dari method `AmbilMenu()` yang di-override oleh `Siswa` (Beranda, Katalog, Pinjamanku, Profil) dan `Pustakawan` (Sirkulasi, Katalog, Siswa, Laporan), sebagai contoh penerapan polimorfisme. Peminjaman sekarang dicatat per NIS siswa, dan siswa dapat masuk dengan username atau NIS.

### 6. Audit Program dan Perbaikan Keandalan Data

Audit menyeluruh (fungsi, UI/UX, performa, keamanan, dan pengujian) dicatat di `docs/audit/2026-11-26-audit-program.md`. Perbaikan yang sudah diterapkan:

* Buku yang memiliki riwayat peminjaman tidak dapat dihapus, sehingga riwayat dan laporan tetap utuh.
* Setiap aksi (pinjam, kembali, tambah, ubah, hapus) disimpan dalam satu transaksi SQL. Bila database gagal, aksi dibatalkan dan pengguna mendapat pesan, bukan diam-diam hanya tersimpan di file.
* Kondisi buku saat dikembalikan (baik, rusak ringan, rusak berat) disimpan dan tampil di Laporan serta Pinjamanku.
* Validasi data buku (field wajib dan larangan karakter `|`) dipindahkan ke service.
* Tautan dan opsi filter dapat diakses dengan keyboard (Tab dan Enter).

### 2.2 Dokumentasi Progres

Tangkapan layar versi terbaru (setelah redesain Figma) tersimpan pada direktori `screenshots/`:

1. **Halaman login dengan tab peran Siswa/Petugas**: `screenshots/31_login_figma.png`.
2. **Beranda siswa**: `screenshots/32_beranda_siswa.png`; kartu pinjaman aktif, peringatan terlambat, dan saran bacaan.
3. **Beranda siswa bagian bawah**: `screenshots/33_beranda_siswa_bawah.png`.
4. **Beranda mode gelap**: `screenshots/34_beranda_mode_gelap.png`.
5. **Katalog siswa**: `screenshots/35_katalog_siswa.png`; pencarian, chip kategori, filter, dan kartu buku dengan status.
6. **Detail buku**: `screenshots/36_detail_buku.png`; sampul, lokasi rak, status, dan tombol "Pinjam buku ini".
7. **Pinjamanku**: `screenshots/37_pinjamanku.png`; pinjaman aktif dengan batas kembali dan peringatan terlambat.
8. **Riwayat Pinjamanku**: `screenshots/38_pinjamanku_riwayat.png`.
9. **Profil siswa**: `screenshots/39_profil_siswa.png`; kartu anggota dengan NIS.
10. **Meja sirkulasi petugas**: `screenshots/40_meja_sirkulasi.png`; catat peminjaman dan pengembalian.
11. **Riwayat transaksi hari ini**: `screenshots/41_sirkulasi_riwayat.png`.
12. **Katalog petugas**: `screenshots/42_katalog_petugas.png`; tombol tambah buku.
13. **Data siswa**: `screenshots/43_data_siswa.png`.
14. **Laporan**: `screenshots/44_laporan.png`; statistik, grafik sirkulasi 6 bulan, dan semua transaksi.
15. **Meja sirkulasi mode gelap pada jendela kecil**: `screenshots/45_petugas_gelap_1024.png`.

Tangkapan layar `01`–`30` adalah dokumentasi versi antarmuka sebelum redesain; `08_dotnet_build_success.png` dan `10_kode_autentikasi_database.png` masih relevan sebagai bukti kompilasi dan kode autentikasi.

**Matriks uji aktual**:

| Skenario | Hasil |
|---|---|
| `dotnet build` | Lulus; 0 warning, 0 error |
| `dotnet test` (unit dan UI) | Lulus; 91 test (model, aturan pinjam/denda, service, keamanan data, tema, skala DPI, layar, repaint, akses keyboard) |
| Test integrasi SQL Server (database uji terpisah) | Lulus; 3 test: login dengan username/NIS, pinjam lalu kembali tersimpan di database, hapus buku berriwayat ditolak |
| Self-check dengan SQL Server Express aktif | Lulus; koneksi `localhost\\SQLEXPRESS`, 9 buku, 7 transaksi |
| Login admin dan siswa dengan akun demo | Lulus; keduanya terautentikasi via SQL Server dan hash PBKDF2-SHA256 |
| Password salah, username tak dikenal, role salah | Ditolak |
| DB tak tersedia | Login ditolak; fallback hanya memuat data buku/transaksi dari file |
| Kegagalan database saat menyimpan | Aksi dibatalkan, data kembali seperti semula, pesan error tampil |
| Hapus buku yang punya riwayat | Ditolak dengan pesan |
| Fitur foto cover buku | Lulus; cover lokal dibaca dari `book-covers/` |
| Seed SQL Server | Lulus; 9 buku dan 7 transaksi masuk melalui `database/seed.sql` |

**Perintah uji ulang**:

```powershell
dotnet build --nologo -v q
dotnet test Tests/PerpustakaanPelitaBangsa.Tests
dotnet run --no-build -- --test
$env:PERPUSTAKAAN_SQLSERVER_CONNECTION = 'Server=127.0.0.1,1;Database=missing;User ID=x;Password=x;TrustServerCertificate=True;Connection Timeout=1;'
dotnet run --no-build -- --test
```

Perintah terakhir menguji mode database tidak tersedia; hasil yang dicatat ialah autentikasi gagal tertutup, sementara data buku/transaksi memakai fallback berkas. Test integrasi SQL Server dijalankan dengan mengisi `PERPUSTAKAAN_TEST_SQLSERVER` ke database uji kosong (mis. `pbo_perpustakaan_test`).

### 2.3 Kendala yang Dihadapi dan Solusi

1. **Bug Kompilasi MSBuild saat Publish `.exe`**: Ditemukan galat `MSB3094` saat eksekusi `dotnet publish` yang disebabkan oleh karakter khusus (apostrof dan spasi) pada path direktori sumber.  
   *Solusi*: Proses staging build dipisahkan ke direktori terstandarisasi sebelum didistribusikan ke `publish/win-x64/`.
2. **Ketergantungan Eksternal Server Database**: Apabila SQL Server Express belum dijalankan oleh pengguna, aplikasi berpotensi gagal inisialisasi.
   *Solusi*: Diimplementasikan kelas `DatabaseHelper` dengan pola *graceful degradation* (fallback otomatis ke flat file `.txt`).
3. **Sinkronisasi Data Dua Arah**: Perubahan data pada file teks perlu tetap konsisten dengan tabel SQL. Audit menemukan bahwa versi awal (`SimpanSemua()`) menelan error database secara diam-diam, sehingga perubahan bisa hilang saat aplikasi dibuka ulang, misalnya setelah menghapus buku yang punya riwayat.
   *Solusi*: Setiap aksi menyimpan baris yang berubah dalam satu transaksi SQL terlebih dahulu, baru kemudian ke berkas `.txt` sebagai cadangan. Bila database gagal, aksi dibatalkan dan pengguna diberi pesan.
4. **Layar berkedip saat scroll dan pindah halaman**: Kontrol berlatar transparan memaksa induknya menggambar ulang berkali-kali.
   *Solusi*: Latar kontrol dibuat solid, area konten digambar sebagai satu frame (`WS_EX_COMPOSITED`), dan gambar ditahan selama halaman dibangun. Repaint per langkah scroll turun dari 476 menjadi 69.

### 2.4 Rencana Pengembangan Selanjutnya

1. Menyiapkan installer Windows (`.msi` / Inno Setup) untuk mempermudah distribusi ke laboratorium sekolah.  
2. Menambahkan fitur ekspor laporan sirkulasi ke format PDF / Excel.  
3. Menyusun laporan akhir dan presentasi UAS Pemrograman Berorientasi Objek.
