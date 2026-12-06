# Sistem Informasi Manajemen Perpustakaan SMA Pelita Bangsa

Aplikasi desktop Windows Forms berbasis C# untuk mengelola katalog buku, peminjaman, pengembalian, transaksi, dan laporan perpustakaan.

## Fitur

- Tampilan mengikuti desain Figma "Pelita Pustaka" (neo-brutalism, mode terang dan gelap, menyesuaikan skala layar).
- Login dua peran dengan menu berbeda (polimorfisme `Pengguna.AmbilMenu()`):
  - Siswa: Beranda, Katalog, Pinjamanku, Profil.
  - Petugas: Meja sirkulasi, Katalog, Data siswa, Laporan.
- Data siswa (nama, NIS, kelas); peminjaman tercatat per NIS dengan batas kembali dan status terlambat.
- Autentikasi username, password, dan role melalui tabel SQL Server `pengguna`.
- Hash password PBKDF2-SHA256 dengan salt acak per akun.
- CRUD katalog buku, pencarian, kategori, status ketersediaan, dan cover lokal.
- Peminjaman, pengembalian, kuota maksimal 3 pinjaman aktif, tenggat 7 hari, dan denda.
- Fallback file untuk data buku/transaksi saat SQL Server tidak tersedia.
- Login fail-closed: file `.txt` tidak pernah menjadi sumber autentikasi.

## Teknologi dan prasyarat

- Windows 10/11 x64.
- C# / .NET 10 Windows Forms.
- SQL Server Express, instance `SQLEXPRESS`, aktif.
- SQL Server Management Studio (SSMS).
- NuGet package `Microsoft.Data.SqlClient`.

## Struktur penting

```text
Services/DatabaseHelper.cs   koneksi dan operasi SQL Server
database/schema.sql          schema database SQL Server
database/seed.sql            9 buku dan 7 transaksi contoh
buku.txt                     data awal buku, disalin ke folder build
transaksi.txt                data awal transaksi, disalin ke folder build
Program.cs                   entry point, penanganan error global, dan self-check
```

Saat berjalan, file cadangan `buku.txt` dan `transaksi.txt` selalu dibaca dan ditulis di folder aplikasi (di samping `.exe`, mis. `bin/Debug/net10.0-windows/`), bukan di folder kerja, jadi file di repo tidak ikut berubah. Penulisannya atomik: tulis ke file `.tmp` lalu ganti nama. Error tak terduga ditampilkan sebagai pesan dan dicatat di `error.log` di folder yang sama.

## Setup SQL Server

1. Jalankan service **SQL Server (SQLEXPRESS)**.
2. Buka SSMS.
3. Connect ke `localhost\SQLEXPRESS` dengan Windows Authentication.
4. Buka dan jalankan `database/schema.sql`.
5. Buka dan jalankan `database/seed.sql`.
6. Pastikan database `pbo_perpustakaan` berisi tabel `pengguna`, `buku`, dan `transaksi`.

Aplikasi membuat akun demo yang belum ada saat start (password ter-hash PBKDF2):

```text
Petugas: admin / admin        Bu Rani
Siswa:   siswa / siswa        Alya Putri, XI IPA 2, NIS 11240
Siswa:   11261 / siswa        Bima Pratama, XI IPS 1
Siswa:   11302 / siswa        Nadia Azzahra, X IPA 1
Siswa:   11189 / siswa        Raka Saputra, XII IPA 1
```

Siswa juga bisa masuk dengan NIS, misalnya `11240 / siswa` untuk Alya Putri.

Aplikasi membuat tabel yang belum ada dan menambahkan kolom baru (mis. `transaksi.kondisi_kembali`) secara otomatis saat start.

Untuk mengembalikan data demo (buku, transaksi, akun) dengan tanggal yang dihitung dari hari ini, supaya status "Telat nih" dan "Masih 7 hari" muncul saat demo:

```powershell
dotnet run -- --reset-demo
```

Connection string default:

```text
Server=.\SQLEXPRESS;Database=pbo_perpustakaan;Trusted_Connection=True;TrustServerCertificate=True;Connection Timeout=3;
```

Untuk mengatur koneksi sementara di PowerShell:

```powershell
$env:PERPUSTAKAAN_SQLSERVER_CONNECTION = "Server=localhost\SQLEXPRESS;Database=pbo_perpustakaan;Trusted_Connection=True;TrustServerCertificate=True;Connection Timeout=3;"
```

Jangan commit connection string berisi password.

## Build dan jalankan

```powershell
dotnet restore
dotnet build -c Release
dotnet run
```

Self-check:

```powershell
dotnet run -- --test
```

Self-check menguji serialisasi model, pemuatan service, koneksi SQL Server, login benar/salah, role salah, user tidak dikenal, proteksi hapus, dan kuota pinjaman.

Unit test (model, aturan tanggal, data demo, service, tema, dan layar UI untuk kedua peran):

```powershell
dotnet test Tests/PerpustakaanPelitaBangsa.Tests
```

Test integrasi SQL Server dilewati kecuali `PERPUSTAKAAN_TEST_SQLSERVER` diisi. Arahkan ke database uji yang **terpisah**, karena setiap test mengisi ulang database itu dengan data demo. Test menolak berjalan di `pbo_perpustakaan`.

```powershell
$env:PERPUSTAKAAN_TEST_SQLSERVER = "Server=.\SQLEXPRESS;Database=pbo_perpustakaan_test;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet test Tests/PerpustakaanPelitaBangsa.Tests
```

Database uji cukup dibuat kosong (`CREATE DATABASE pbo_perpustakaan_test;`), karena tabelnya dibuat otomatis.

Etalase komponen UI (bandingkan dengan Figma "Etalase status antarmuka"):

```powershell
dotnet run -- --gallery
```

Tes database tidak tersedia:

```powershell
$env:PERPUSTAKAAN_SQLSERVER_CONNECTION = "Server=127.0.0.1,1;Database=missing;User ID=x;Password=x;TrustServerCertificate=True;Connection Timeout=1;"
dotnet run -- --test
Remove-Item Env:PERPUSTAKAAN_SQLSERVER_CONNECTION
```

## Publish Windows

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o publish/win-x64
```

Jika path sumber mengandung spasi/apostrof dan publish gagal dengan `MSB3094`, jalankan publish dari path staging tanpa karakter tersebut. Folder `bin/`, `obj/`, dan `publish/` tidak disimpan di Git.

## Batasan yang diketahui

- Jika SQL Server mati **di tengah** sesi, aksi pinjam, kembali, tambah, ubah, dan hapus ditolak dengan pesan error, dan data kembali seperti sebelum aksi. Pinjam, kembali, tambah, dan ubah buku disimpan dalam satu transaksi SQL (hapus buku memakai satu perintah SQL), lalu disalin ke `buku.txt`/`transaksi.txt` sebagai cadangan.
- Buku yang punya riwayat peminjaman tidak bisa dihapus, supaya riwayat dan laporan tetap utuh.
- Akun demo hanya dibuat otomatis jika tabel `pengguna` masih kosong. Untuk mengembalikan semua akun dan data demo, jalankan `--reset-demo`. Perintah ini **menghapus semua** buku, transaksi, dan pengguna di database tujuan.
- Akun demo `admin` dan `siswa` memakai password bawaan. Peringatan di layar login hanya tampil pada build mandiri (`-p:Mandiri=true`), jadi ganti atau hapus akun itu sebelum pemakaian sungguhan. Build mandiri berjalan tanpa SQL Server dan memakai password demo bawaan, hanya untuk demo. Aplikasi belum punya fitur kelola akun atau ganti password, jadi untuk pemakaian sungguhan akun perlu dibuat dan dihapus langsung di tabel `pengguna`.
- Pesan login sama untuk username tak dikenal maupun password atau peran yang salah. Detail error database tidak ditampilkan ke pengguna, tapi dicatat di `error.log`.

Batasan: aplikasi dirancang untuk satu meja petugas. Jika dua komputer memakai database yang sama, ID transaksi dan stok dihitung dari memori masing-masing dan bisa bentrok. Kondisi "Rusak berat" saat pengembalian hanya dicatat, tidak mengubah status atau denda.

## Tips pemakaian

- **Kembali dari detail buku**: tautan "← Kembali", tombol Esc, atau Alt+←. Kamu kembali ke layar asal di posisi scroll yang sama, dan pencarian serta filter Katalog tetap seperti tadi.
- **Meja sirkulasi dengan keyboard atau pemindai barcode**: ketik atau pindai NIS lalu Enter. Kalau hasilnya hanya satu, siswa langsung terpilih dan fokus pindah ke kotak buku. Lakukan hal yang sama untuk kode buku, lalu Enter sekali lagi untuk mencatat. Pengembalian juga begitu: pindai NIS atau kode buku, lalu Enter.
- **Preferensi** (mode gelap, ukuran jendela, peran terakhir di login) disimpan di `pengaturan.json` di samping `.exe`. Hapus file itu untuk kembali ke pengaturan bawaan.

## Font

`assets/fonts` berisi Space Grotesk Bold (judul) dan Inter Regular/Bold (teks), sesuai Figma. Keduanya berlisensi SIL Open Font License 1.1 (`SpaceGrotesk-OFL.txt`, `Inter-OFL.txt`). Sumbernya Space Grotesk 2.0.0 (github.com/floriankarsten/space-grotesk) dan Inter 4.1 (github.com/rsms/inter). Kalau file font tidak ada, aplikasi memakai Segoe UI.

## Data dan privasi

Data pada file teks, database seed, dan screenshot adalah data contoh tugas. Jangan commit password, connection string berisi password, hash/salt produksi, atau data anggota nyata.

## Dokumentasi

- `Draft PBO [Kel1].md` — laporan progres dan pengujian.
- `CHANGELOG.md` — riwayat perubahan.
- `database/schema.sql` — schema SQL Server.
- `database/seed.sql` — data awal buku dan transaksi.
