namespace PerpustakaanPelitaBangsa.Tests;

public class DemoDataTests
{
    [Fact]
    public void Demo_AlyaPunyaSatuTelatTigaHari()
    {
        var hari = new DateTime(2026, 10, 21);
        var p = DemoData.Buat(hari);
        var alya = p.Transaksi.Where(t => t.NisPeminjam == "11240" && Peminjaman.SedangDipinjam(t)).ToList();
        Assert.Equal(2, alya.Count);
        Assert.Contains(alya, t => Peminjaman.HariTerlambat(t, hari) == 3 && t.KodeBuku == "BK-001");
        Assert.Contains(alya, t => Peminjaman.SisaHari(t, hari) == 7);
    }

    [Fact]
    public void Demo_StatusBukuKonsisten()
    {
        var p = DemoData.Buat(DateTime.Today);
        foreach (var b in p.Buku)
            Assert.Equal(!p.Transaksi.Any(t => t.KodeBuku == b.KodeBuku && Peminjaman.SedangDipinjam(t)), b.Tersedia);
    }

    [Fact]
    public void Demo_AkunSiswaPakaiNis()
    {
        var p = DemoData.Buat(DateTime.Today);
        Assert.Contains(p.Akun, a => a.Profil.Username == "siswa" && a.Profil.Nis == "11240" && a.Profil.NamaLengkap == "Alya Putri");
        Assert.Contains(p.Akun, a => a.Profil.Username == "11261" && a.Password == "siswa");
        Assert.Contains(p.Akun, a => a.Profil.Username == "admin" && a.Profil.Role == "admin" && a.Profil.NamaLengkap == "Bu Rani");
    }

    [Fact]
    public void Demo_BK001LaskarPelangi()
    {
        var b = DemoData.Buat(DateTime.Today).Buku.Single(x => x.KodeBuku == "BK-001");
        Assert.Equal("Laskar Pelangi", b.Judul);
        Assert.Equal("book-covers/BK-001.jpg", b.FotoPath);
    }

    [Fact]
    public void Demo_TigaPuluhBukuSiswa_DanRiwayatTransaksi_TanpaDuplikat()
    {
        var p = DemoData.Buat(DateTime.Today);
        Assert.Equal(30, p.Buku.Count);
        Assert.Equal(70, p.Transaksi.Count);
        Assert.Equal(30, p.Akun.Count(a => a.Profil.IsSiswa));
        Assert.Equal(30, p.Buku.Select(b => b.KodeBuku).Distinct().Count());
        Assert.Equal(70, p.Transaksi.Select(t => t.IdTransaksi).Distinct().Count());
        Assert.Equal(30, p.Akun.Where(a => a.Profil.IsSiswa).Select(a => a.Profil.Nis).Distinct().Count());
        // kuota 3 pinjaman aktif per siswa tidak dilanggar
        Assert.All(p.Transaksi.Where(Peminjaman.SedangDipinjam).GroupBy(t => t.NisPeminjam), g => Assert.True(g.Count() <= 3));
    }

    [Theory]
    [InlineData(2026, 11, 30), InlineData(2026, 12, 1), InlineData(2027, 3, 15)]
    public void Demo_GrafikEnamBulanTerisiDanNaik(int y, int m, int d)
    {
        var hari = new DateTime(y, m, d);
        var p = DemoData.Buat(hari);
        var awal = new DateTime(hari.Year, hari.Month, 1);
        var perBulan = Enumerable.Range(1, 5).Reverse().Select(i => awal.AddMonths(-i))
            .Select(b => p.Transaksi.Count(t => Peminjaman.TanggalPinjam(t) is DateTime x && x.Year == b.Year && x.Month == b.Month)).ToList();
        Assert.Equal(perBulan.OrderBy(x => x), perBulan);
        Assert.All(perBulan, c => Assert.True(c >= 4));
        Assert.All(p.Transaksi.Where(t => !Peminjaman.SedangDipinjam(t)), t => Assert.True(DateTime.Parse(t.TanggalKembali, System.Globalization.CultureInfo.InvariantCulture) <= hari));
    }

    [Fact]
    public void Demo_SetiapTransaksiPunyaNisSiswaTerdaftar()
    {
        var p = DemoData.Buat(DateTime.Today);
        var nis = p.Akun.Select(a => a.Profil.Nis).ToHashSet();
        Assert.All(p.Transaksi, t => Assert.Contains(t.NisPeminjam, nis));
    }
}
