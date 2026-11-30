using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Services;

/// <summary>
/// Data demo sesuai Figma. Tanggal transaksi relatif terhadap hariIni
/// supaya status "Telat nih" dan "Masih 7 hari" selalu muncul saat demo.
/// </summary>
public static class DemoData
{
    public record Paket(List<Buku> Buku, List<Transaksi> Transaksi, List<(ProfilPengguna Profil, string Password)> Akun);

    public static Paket Buat(DateTime hariIni)
    {
        static (ProfilPengguna, string) Siswa(string nis, string nama, string kelas) => (new ProfilPengguna(nis, "siswa", nama, nis, kelas), "siswa");
        var akun = new List<(ProfilPengguna, string)>
        {
            (new ProfilPengguna("admin", "admin", "Bu Rani", "", ""), "admin"),
            (new ProfilPengguna("siswa", "siswa", "Alya Putri", "11240", "XI IPA 2"), "siswa"),
            (new ProfilPengguna("11261", "siswa", "Bima Pratama", "11261", "XI IPS 1"), "siswa"),
            (new ProfilPengguna("11302", "siswa", "Nadia Azzahra", "11302", "X IPA 1"), "siswa"),
            (new ProfilPengguna("11189", "siswa", "Raka Saputra", "11189", "XII IPA 1"), "siswa"),
            Siswa("11205", "Citra Lestari", "X IPA 1"), Siswa("11217", "Dimas Prakoso", "X IPA 2"),
            Siswa("11223", "Eka Wulandari", "X IPS 1"), Siswa("11231", "Farhan Maulana", "X IPS 2"),
            Siswa("11250", "Gita Permata", "X IPA 1"), Siswa("11268", "Hendra Wijaya", "X IPA 2"),
            Siswa("11274", "Intan Kusuma", "X IPS 1"), Siswa("11281", "Joko Santoso", "XI IPA 1"),
            Siswa("11296", "Kirana Dewi", "XI IPA 1"), Siswa("11309", "Lutfi Hakim", "XI IPA 2"),
            Siswa("11315", "Maya Anggraini", "XI IPS 1"), Siswa("11327", "Naufal Rizki", "XI IPS 2"),
            Siswa("11338", "Olivia Handayani", "XI IPA 2"), Siswa("11342", "Putra Ramadhan", "XI IPS 1"),
            Siswa("11356", "Qonita Salsabila", "XI IPA 1"), Siswa("11363", "Rizal Fauzan", "XII IPA 1"),
            Siswa("11377", "Salma Nabila", "XII IPA 2"), Siswa("11384", "Taufik Hidayat", "XII IPS 1"),
            Siswa("11391", "Ulfa Maharani", "XII IPS 2"), Siswa("11403", "Vino Aditya", "XII IPA 1"),
            Siswa("11418", "Wulan Safitri", "XII IPA 2"), Siswa("11425", "Yusuf Ibrahim", "XII IPS 1"),
            Siswa("11432", "Zahra Amalia", "X IPA 1"), Siswa("11449", "Bagas Saputra", "X IPS 2"),
            Siswa("11457", "Dewi Rahmawati", "XI IPA 2"), Siswa("11466", "Fikri Alamsyah", "XII IPS 2"),
        };

        var buku = new List<Buku>
        {
            new("BK-001", "Laskar Pelangi", "Andrea Hirata", "F-01 · A2 · 008", true, "Fiksi Indonesia", "2005", "book-covers/BK-001.jpg"),
            new("BK-002", "Bumi Manusia", "Pramoedya Ananta Toer", "F-03 · B2 · 014", true, "Fiksi Indonesia", "1980", "book-covers/BK-002.jpg"),
            new("BK-003", "Negeri 5 Menara", "Ahmad Fuadi", "F-01 · A3 · 016", true, "Fiksi Indonesia", "2009", "book-covers/BK-003.jpg"),
            new("BK-004", "Filosofi Teras", "Henry Manampiring", "N-01 · A1 · 005", true, "Pengembangan diri", "2018", "book-covers/BK-004.jpg"),
            new("BK-005", "Hujan", "Tere Liye", "F-03 · B1 · 021", true, "Fiksi Indonesia", "2016", "book-covers/BK-005.jpg"),
            new("BK-006", "Pulang", "Tere Liye", "F-03 · B1 · 022", true, "Fiksi Indonesia", "2015", "book-covers/BK-006.jpg"),
            new("BK-007", "Algoritma dan Pemrograman Java", "Rinaldi Munir", "N-02 · C1 · 003", true, "Pendidikan", "2020", null),
            new("BK-008", "Fisika Dasar SMA Kelas XII", "Marthen Kanginan", "N-02 · C2 · 011", true, "Sains", "2019", null),
            new("BK-009", "Sejarah Indonesia Modern", "M.C. Ricklefs", "N-03 · A1 · 012", true, "Sejarah", "2008", null),
            new("BK-010", "Perahu Kertas", "Dee Lestari", "F-01 · A4 · 009", true, "Fiksi Indonesia", "2009", null),
            new("BK-011", "Ayat-Ayat Cinta", "Habiburrahman El Shirazy", "F-01 · A4 · 010", true, "Fiksi Indonesia", "2004", null),
            new("BK-012", "Dilan 1990", "Pidi Baiq", "F-02 · A1 · 004", true, "Fiksi Indonesia", "2014", "book-covers/BK-012.jpg"),
            new("BK-013", "Cantik Itu Luka", "Eka Kurniawan", "F-02 · A1 · 007", true, "Fiksi Indonesia", "2002", "book-covers/BK-013.jpg"),
            new("BK-014", "Laut Bercerita", "Leila S. Chudori", "F-02 · A2 · 012", true, "Fiksi Indonesia", "2017", "book-covers/BK-014.jpg"),
            new("BK-015", "Sang Pemimpi", "Andrea Hirata", "F-01 · A2 · 009", true, "Fiksi Indonesia", "2006", "book-covers/BK-015.jpg"),
            new("BK-016", "Harry Potter dan Batu Bertuah", "J.K. Rowling", "F-04 · B1 · 002", true, "Fiksi terjemahan", "1997", "book-covers/BK-016.jpg"),
            new("BK-017", "Pangeran Kecil", "Antoine de Saint-Exupery", "F-04 · B1 · 005", true, "Fiksi terjemahan", "1943", "book-covers/BK-017.jpg"),
            new("BK-018", "Atomic Habits", "James Clear", "N-01 · A1 · 008", true, "Psikologi", "2018", "book-covers/BK-018.jpg"),
            new("BK-019", "Sapiens", "Yuval Noah Harari", "N-03 · A2 · 003", true, "Sejarah", "2011", "book-covers/BK-019.jpg"),
            new("BK-020", "Nusantara: Sejarah Indonesia", "Bernard H.M. Vlekke", "N-03 · A2 · 006", true, "Sejarah", "1959", null),
            new("BK-021", "Matematika Dasar SMA Kelas X", "Sukino", "N-02 · C1 · 007", true, "Pendidikan", "2018", null),
            new("BK-022", "Kimia untuk SMA Kelas XI", "Unggul Sudarmo", "N-02 · C2 · 014", true, "Sains", "2017", null),
            new("BK-023", "Biologi Campbell", "Neil A. Campbell", "N-02 · C2 · 018", true, "Sains", "2010", "book-covers/BK-023.jpg"),
            new("BK-024", "Bahasa Indonesia untuk SMA", "Kosasih", "N-02 · C1 · 012", true, "Pendidikan", "2016", null),
            new("BK-025", "Pemrograman Web dengan PHP", "Abdul Kadir", "N-04 · D1 · 002", true, "Teknologi", "2019", null),
            new("BK-026", "Dasar-Dasar Jaringan Komputer", "Andrew S. Tanenbaum", "N-04 · D1 · 006", true, "Teknologi", "2011", "book-covers/BK-026.jpg"),
            new("BK-027", "Habis Gelap Terbitlah Terang", "R.A. Kartini", "N-05 · A1 · 003", true, "Biografi", "1911", "book-covers/BK-027.jpg"),
            new("BK-028", "Soekarno: Penyambung Lidah Rakyat", "Cindy Adams", "N-05 · A1 · 007", true, "Biografi", "1965", "book-covers/BK-028.jpg"),
            new("BK-029", "5 cm", "Donny Dhirgantoro", "F-02 · A3 · 003", true, "Fiksi Indonesia", "2005", null),
            new("BK-030", "Rich Dad Poor Dad", "Robert T. Kiyosaki", "N-01 · A1 · 011", true, "Keuangan", "1997", "book-covers/BK-030.jpg"),
        };

        string Tgl(int offset) => PerpustakaanService.Tgl(hariIni.Date.AddDays(offset));
        Transaksi Trx(int no, string kode, int nisIdx, int pinjam, int? kembali, string kondisi = "Baik")
        {
            var b = buku.Single(x => x.KodeBuku == kode);
            var p = akun[nisIdx].Item1;
            return new Transaksi($"TRX-{no:D3}", kode, b.Judul, p.NamaLengkap, Tgl(pinjam),
                kembali is int k ? Tgl(k) : "-", kembali is null ? "Dipinjam" : "Dikembalikan", p.Nis)
                { KondisiKembali = kembali is null ? "" : kondisi };
        }

        var transaksi = new List<Transaksi>
        {
            Trx(1, "BK-003", 1, -30, -23),
            Trx(2, "BK-004", 1, -20, -13),
            Trx(3, "BK-001", 1, -10, null),
            Trx(4, "BK-004", 2, -1, 0),
            Trx(5, "BK-005", 4, -2, null),
            Trx(6, "BK-002", 1, 0, null),
            Trx(7, "BK-003", 3, 0, null),
            // Riwayat dan pinjaman aktif siswa lain; tidak ada yang dipinjam atau dikembalikan hari ini.
            Trx(8, "BK-010", 5, -3, null), Trx(9, "BK-011", 6, -12, null), Trx(10, "BK-012", 7, -6, null),
            Trx(11, "BK-013", 8, -20, null), Trx(12, "BK-014", 9, -9, null), Trx(13, "BK-015", 10, -1, null),
            Trx(14, "BK-016", 11, -15, null), Trx(15, "BK-017", 12, -4, null), Trx(16, "BK-018", 13, -8, null),
            Trx(17, "BK-019", 14, -2, null),
            Trx(18, "BK-020", 15, -28, -22), Trx(19, "BK-021", 16, -27, -21), Trx(20, "BK-022", 17, -26, -20),
            Trx(21, "BK-023", 18, -25, -19), Trx(22, "BK-024", 19, -24, -18), Trx(23, "BK-025", 20, -23, -17),
            Trx(24, "BK-026", 21, -22, -15), Trx(25, "BK-027", 22, -21, -16), Trx(26, "BK-028", 23, -18, -12),
            Trx(27, "BK-029", 24, -17, -11, "Rusak ringan"), Trx(28, "BK-030", 25, -16, -10),
            Trx(29, "BK-010", 26, -40, -34), Trx(30, "BK-011", 27, -38, -33),
        };

        // Riwayat 5 bulan sebelumnya (4, 6, 8, 10, 12 transaksi per bulan) supaya grafik Laporan terlihat naik.
        // Semua dikembalikan tepat waktu; tanggalnya per bulan kalender, jadi tetap benar kapan pun --reset-demo dijalankan.
        int no = transaksi.Count + 1;
        var awalBulan = new DateTime(hariIni.Year, hariIni.Month, 1);
        foreach (var (mundur, jumlah) in new[] { (5, 4), (4, 6), (3, 8), (2, 10), (1, 12) })
            for (int k = 0; k < jumlah; k++, no++)
            {
                int hariPinjam = (int)(awalBulan.AddMonths(-mundur).AddDays(1 + k * 20 / jumlah).Date - hariIni.Date).TotalDays;
                transaksi.Add(Trx(no, $"BK-{10 + (mundur * 7 + k * 3) % 21:D3}", 1 + (mundur * 5 + k * 7) % 30,
                    hariPinjam, hariPinjam + 3 + k % 5, no % 9 == 0 ? "Rusak ringan" : "Baik"));
            }

        foreach (var b in buku)
            b.Tersedia = !transaksi.Any(t => t.KodeBuku == b.KodeBuku && Peminjaman.SedangDipinjam(t));

        return new Paket(buku, transaksi, akun);
    }
}
