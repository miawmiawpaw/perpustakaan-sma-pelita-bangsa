namespace PerpustakaanPelitaBangsa.Tests;

[Collection("ThemeStatic")]
public class ScaleTests
{
    [Fact]
    public void S_Skala125()
    {
        float awal = Theme.Scale;
        try
        {
            Theme.Scale = 1.25f;
            Assert.Equal(35, Theme.S(28));
            Assert.Equal(5, Theme.Metrics.Shadow);
            Assert.Equal(285, Theme.Metrics.SidebarWidth);
            using var f = Theme.Fonts.Body(16);
            Assert.Equal(20f, f.Size);
        }
        finally { Theme.Scale = awal; }
    }
}
