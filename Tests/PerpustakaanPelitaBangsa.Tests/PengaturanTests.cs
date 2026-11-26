using PerpustakaanPelitaBangsa.Forms.AppShell;

namespace PerpustakaanPelitaBangsa.Tests;

public class PengaturanTests
{
    private static string Temp() => Path.Combine(Path.GetTempPath(), $"pelita-{Guid.NewGuid():N}.json");

    [Fact]
    public void SimpanLaluMuat_NilaiSama()
    {
        string path = Temp();
        try
        {
            new Pengaturan { Gelap = true, Peran = "admin", Maksimal = false, X = 10, Y = 20, Lebar = 1300, Tinggi = 800 }.Simpan(path);
            var p = Pengaturan.Muat(path);
            Assert.True(p.Gelap);
            Assert.Equal("admin", p.Peran);
            Assert.False(p.Maksimal);
            Assert.Equal((10, 20, 1300, 800), (p.X, p.Y, p.Lebar, p.Tinggi));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FileRusakAtauHilang_PakaiBawaan()
    {
        string path = Temp();
        try
        {
            Assert.Equal("siswa", Pengaturan.Muat(path).Peran); // belum ada
            File.WriteAllText(path, "{ ini bukan json");
            var p = Pengaturan.Muat(path);
            Assert.False(p.Gelap);
            Assert.True(p.Maksimal);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Bingkai_TerlaluKecilAtauDiLuarLayar_Diabaikan()
    {
        var min = new Size(1024, 640);
        Assert.Null(new Pengaturan { X = 0, Y = 0, Lebar = 0, Tinggi = 0 }.Bingkai(min));
        Assert.Null(new Pengaturan { X = -50000, Y = -50000, Lebar = 1200, Tinggi = 800 }.Bingkai(min));
        var layar = Screen.PrimaryScreen!.WorkingArea;
        Assert.NotNull(new Pengaturan { X = layar.X, Y = layar.Y, Lebar = 1200, Tinggi = 800 }.Bingkai(min));
    }
}
