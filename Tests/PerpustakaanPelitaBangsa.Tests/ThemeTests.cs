namespace PerpustakaanPelitaBangsa.Tests;

[Collection("ThemeStatic")]
public class ThemeTests
{
    [Fact]
    public void Light_TokenFigma()
    {
        Assert.Equal(ColorTranslator.FromHtml("#FFFAEB"), Theme.Light.Page);
        Assert.Equal(ColorTranslator.FromHtml("#3B5BFF"), Theme.Light.Blue);
        Assert.Equal(ColorTranslator.FromHtml("#111111"), Theme.Light.Ink);
        Assert.Equal(ColorTranslator.FromHtml("#FFE45E"), Theme.Light.Yellow);
        Assert.Equal(ColorTranslator.FromHtml("#595953"), Theme.Light.Muted);
    }

    [Fact]
    public void Dark_TokenFigma()
    {
        Assert.Equal(ColorTranslator.FromHtml("#1E293B"), Theme.Dark.Surface);
        Assert.Equal(ColorTranslator.FromHtml("#FFFBF0"), Theme.Dark.Ink);
        Assert.Equal(ColorTranslator.FromHtml("#111111"), Theme.Dark.Border);
        Assert.Equal(ColorTranslator.FromHtml("#111111"), Theme.Dark.OnAccent);
    }

    [Fact]
    public void Toggle_GantiPaletDanEvent()
    {
        int n = 0;
        void Hit() => n++;
        Theme.Changed += Hit;
        try
        {
            var awal = Theme.Current;
            Theme.Toggle();
            Assert.NotEqual(awal, Theme.Current);
            Assert.Equal(1, n);
            Theme.Toggle();
            Assert.Equal(awal, Theme.Current);
        }
        finally { Theme.Changed -= Hit; }
    }

    [Fact]
    public void Font_FallbackTidakNull()
    {
        Theme.Scale = 1f;
        using var f = Theme.Fonts.Display(22);
        Assert.Equal(22f, f.Size);
        Assert.Equal(GraphicsUnit.Pixel, f.Unit);
        using var b = Theme.Fonts.Body(14, bold: true);
        Assert.True(b.Bold);
    }
}
