namespace PerpustakaanPelitaBangsa.Tests;

public class ModelTests
{
    [Fact]
    public void Siswa_AmbilMenu_UrutanFigma() =>
        Assert.Equal(new[] { "BERANDA", "KATALOG", "PINJAMANKU", "PROFIL" },
            new Siswa("siswa", "Alya Putri", "11240", "XI IPA 2", new(), new()).AmbilMenu().Select(m => m.Key));

    [Fact]
    public void Pustakawan_AmbilMenu_UrutanFigma() =>
        Assert.Equal(new[] { "SIRKULASI", "KATALOG", "SISWA", "LAPORAN" },
            new Pustakawan("admin", "Bu Rani", new(), new()).AmbilMenu().Select(m => m.Key));

    [Fact]
    public void Siswa_SimpanProfil()
    {
        var s = new Siswa("siswa", "Alya Putri", "11240", "XI IPA 2", new(), new());
        Assert.Equal("Alya Putri", s.NamaLengkap);
        Assert.Equal("11240", s.Nis);
        Assert.Equal("XI IPA 2", s.Kelas);
        Assert.Equal("SISWA", s.LabelPeran);
    }

    [Fact]
    public void Transaksi_Baca7Kolom_NisKosong()
    {
        var t = Transaksi.FromFileFormat("TRX-001|BK-002|Bumi Manusia|Dimas Saputra|2026-10-12|-|Dipinjam");
        Assert.NotNull(t);
        Assert.Equal("", t!.NisPeminjam);
    }

    [Fact]
    public void Transaksi_Roundtrip8Kolom()
    {
        var t = new Transaksi("TRX-9", "BK-1", "Bumi", "Alya Putri", "2026-11-01", "-", "Dipinjam", "11240");
        Assert.Equal("11240", Transaksi.FromFileFormat(t.ToFileFormat())!.NisPeminjam);
    }

    [Fact]
    public void Transaksi_Roundtrip9Kolom_KondisiKembali()
    {
        var t = new Transaksi("TRX-9", "BK-1", "Bumi", "Alya Putri", "2026-11-01", "2026-11-05", "Dikembalikan", "11240") { KondisiKembali = "Rusak ringan" };
        var baca = Transaksi.FromFileFormat(t.ToFileFormat())!;
        Assert.Equal("Rusak ringan", baca.KondisiKembali);
        Assert.Equal("11240", baca.NisPeminjam);
    }

    [Fact]
    public void Transaksi_Baca8Kolom_KondisiKosong() =>
        Assert.Equal("", Transaksi.FromFileFormat("TRX-1|BK-1|Bumi|Alya|2026-11-01|-|Dipinjam|11240")!.KondisiKembali);
}
