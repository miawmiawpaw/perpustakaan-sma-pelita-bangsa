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
    public void Demo_SetiapTransaksiPunyaNisSiswaTerdaftar()
    {
        var p = DemoData.Buat(DateTime.Today);
        var nis = p.Akun.Select(a => a.Profil.Nis).ToHashSet();
        Assert.All(p.Transaksi, t => Assert.Contains(t.NisPeminjam, nis));
    }
}
