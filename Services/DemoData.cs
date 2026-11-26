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
        var akun = new List<(ProfilPengguna, string)>
        {
            (new ProfilPengguna("admin", "admin", "Bu Rani", "", ""), "admin"),
            (new ProfilPengguna("siswa", "siswa", "Alya Putri", "11240", "XI IPA 2"), "siswa"),
            (new ProfilPengguna("11261", "siswa", "Bima Pratama", "11261", "XI IPS 1"), "siswa"),
            (new ProfilPengguna("11302", "siswa", "Nadia Azzahra", "11302", "X IPA 1"), "siswa"),
            (new ProfilPengguna("11189", "siswa", "Raka Saputra", "11189", "XII IPA 1"), "siswa"),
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
        };

        string Tgl(int offset) => PerpustakaanService.Tgl(hariIni.Date.AddDays(offset));
        Transaksi Trx(int no, string kode, int nisIdx, int pinjam, int? kembali)
        {
            var b = buku.Single(x => x.KodeBuku == kode);
            var p = akun[nisIdx].Item1;
            return new Transaksi($"TRX-{no:D3}", kode, b.Judul, p.NamaLengkap, Tgl(pinjam),
                kembali is int k ? Tgl(k) : "-", kembali is null ? "Dipinjam" : "Dikembalikan", p.Nis)
                { KondisiKembali = kembali is null ? "" : "Baik" };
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
        };

        foreach (var b in buku)
            b.Tersedia = !transaksi.Any(t => t.KodeBuku == b.KodeBuku && Peminjaman.SedangDipinjam(t));

        return new Paket(buku, transaksi, akun);
    }
}
