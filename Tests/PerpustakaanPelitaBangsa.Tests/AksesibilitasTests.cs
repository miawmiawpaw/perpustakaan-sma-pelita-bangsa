using PerpustakaanPelitaBangsa.Controls;

namespace PerpustakaanPelitaBangsa.Tests;

/// <summary>Audit A-03, A-04, A-06.</summary>
[Collection("ThemeStatic")]
public class AksesibilitasTests
{
    public static TheoryData<string> Palet => new() { "light", "dark" };

    [Theory, MemberData(nameof(Palet))]
    public void TombolNonaktif_TeksTetapTerbaca(string mode)
    {
        var p = mode == "light" ? Theme.Light : Theme.Dark;
        foreach (var fill in new[] { p.Blue, p.Yellow, p.Mint, p.Pink, p.Lavender, p.Ink, p.Surface })
            foreach (var latar in new[] { p.Surface, p.Page, p.Tint })
            {
                var (f, t) = BrutalButton.WarnaNonaktif(fill, latar, p);
                double k = UiKit.Kontras(t, f);
                Assert.True(k >= 4.5, $"{mode}: isi {fill.Name} di atas {latar.Name} → kontras {k:N2}");
            }
    }

    [Fact]
    public void Kontras_NilaiAcuanWcag()
    {
        Assert.Equal(21, UiKit.Kontras(Color.Black, Color.White), 1);
        Assert.Equal(1, UiKit.Kontras(Color.Red, Color.Red), 3);
    }

    [Fact]
    public void Tombol_DiumumkanSebagaiTombolDenganNama()
    {
        using var b = new BrutalButton { Text = "Catat peminjaman", Glyph = "✓" };
        Assert.Equal(AccessibleRole.PushButton, b.AccessibleRole);
        Assert.Equal("Catat peminjaman", b.AccessibleName);
        // Yang dibaca screen reader (MSAA): peran tombol, dan aksi default menekan tombol.
        Assert.Equal(AccessibleRole.PushButton, b.AccessibilityObject.Role);
        int ditekan = 0;
        b.Click += (_, _) => ditekan++;
        b.AccessibilityObject.DoDefaultAction();
        Assert.Equal(1, ditekan);
    }

    [Fact]
    public void KotakInput_PunyaNamaAksesibel()
    {
        using var tb = new BrutalTextBox("Cari buku");
        Assert.Equal("Cari buku", tb.Inner.AccessibleName);
    }
}
