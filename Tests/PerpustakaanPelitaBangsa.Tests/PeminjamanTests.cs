namespace PerpustakaanPelitaBangsa.Tests;

public class PeminjamanTests
{
    private static Transaksi Trx(string pinjam, string kembali = "-", string status = "Dipinjam") =>
        new("T", "B", "J", "N", pinjam, kembali, status);

    [Fact]
    public void BatasKembali_Tujuh_Hari() =>
        Assert.Equal(new DateTime(2026, 10, 18), Peminjaman.BatasKembali(new DateTime(2026, 10, 11)));

    [Fact]
    public void HariTerlambat_Tiga() =>
        Assert.Equal(3, Peminjaman.HariTerlambat(Trx("2026-10-11"), new DateTime(2026, 10, 21)));

    [Fact]
    public void HariTerlambat_NolJikaSudahKembali() =>
        Assert.Equal(0, Peminjaman.HariTerlambat(Trx("2026-10-01", "2026-10-05", "Dikembalikan"), new DateTime(2026, 10, 21)));

    [Fact]
    public void HariTerlambat_NolJikaTanggalRusak() =>
        Assert.Equal(0, Peminjaman.HariTerlambat(Trx("bukan-tanggal"), new DateTime(2026, 10, 21)));

    [Fact]
    public void HariTerlambat_NolSebelumBatas() =>
        Assert.Equal(0, Peminjaman.HariTerlambat(Trx("2026-10-18"), new DateTime(2026, 10, 21)));

    [Fact]
    public void SisaHari_Tujuh() =>
        Assert.Equal(7, Peminjaman.SisaHari(Trx("2026-10-21"), new DateTime(2026, 10, 21)));

    [Fact]
    public void SedangDipinjam_BacaStatus()
    {
        Assert.True(Peminjaman.SedangDipinjam(Trx("2026-10-21")));
        Assert.False(Peminjaman.SedangDipinjam(Trx("2026-10-21", "2026-10-22", "Dikembalikan")));
    }
}
