using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Helpers;

namespace PerpustakaanPelitaBangsa.Tests;

public class UiHelperTests
{
    [Fact]
    public void LoadCover_PathRusak_TetapBitmap()
    {
        using var bmp = UiHelper.LoadCover(new Buku("BK-X", "Judul", "Penulis", "F-01", true, "Novel", "2020", "tidak/ada.jpg"), new Size(80, 110));
        Assert.Equal(80, bmp.Width);
        Assert.Equal(110, bmp.Height);
    }

    [Fact]
    public void LoadCover_TanpaPath_TetapBitmap()
    {
        using var bmp = UiHelper.LoadCover(new Buku("BK-X", "Judul", "Penulis", "F-01", true, "Novel", "2020"), new Size(80, 110));
        Assert.Equal(new Size(80, 110), bmp.Size);
    }

    [Fact]
    public void LoadCover_FileBukanGambar_TetapBitmap()
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, "bukan gambar");
        try
        {
            using var bmp = UiHelper.LoadCover(new Buku("BK-X", "Judul", "Penulis", "F-01", true, "Novel", "2020", path), new Size(60, 90));
            Assert.Equal(new Size(60, 90), bmp.Size);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Sticker_TelatDariTransaksi() =>
        Assert.Equal(StatusKind.Telat, StatusSticker.DariTransaksi(new Transaksi("T", "B", "J", "N", "2026-10-11", "-", "Dipinjam"), new DateTime(2026, 10, 21)));

    [Fact]
    public void Sticker_DipinjamBelumTelat() =>
        Assert.Equal(StatusKind.Dipinjam, StatusSticker.DariTransaksi(new Transaksi("T", "B", "J", "N", "2026-10-20", "-", "Dipinjam"), new DateTime(2026, 10, 21)));

    [Fact]
    public void Sticker_SudahKembali() =>
        Assert.Equal(StatusKind.SudahKembali, StatusSticker.DariTransaksi(new Transaksi("T", "B", "J", "N", "2026-10-01", "2026-10-05", "Dikembalikan"), new DateTime(2026, 10, 21)));

    [Fact]
    public void Sticker_DariBuku()
    {
        Assert.Equal(StatusKind.Ready, StatusSticker.DariBuku(new Buku("B", "J", "P", "R", true, "K", "2020")));
        Assert.Equal(StatusKind.Dipinjam, StatusSticker.DariBuku(new Buku("B", "J", "P", "R", false, "K", "2020")));
    }

    [Fact]
    public void Sticker_TeksFigma()
    {
        Assert.Equal("Ready dipinjam", StatusSticker.Label(StatusKind.Ready));
        Assert.Equal("Lagi dipinjam", StatusSticker.Label(StatusKind.Dipinjam));
        Assert.Equal("Telat nih", StatusSticker.Label(StatusKind.Telat));
        Assert.Equal("Sudah kembali", StatusSticker.Label(StatusKind.SudahKembali));
    }
}
