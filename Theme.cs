using System.Drawing;
using System.Drawing.Text;

namespace PerpustakaanPelitaBangsa;

/// <summary>
/// Palet warna satu mode tampilan (terang/gelap), diambil dari Figma "desain baru".
/// Ink = teks utama di atas Page/Surface; OnAccent = teks di atas kartu warna cerah.
/// </summary>
public sealed record Palette(
    Color Page, Color Surface, Color SurfaceWarm, Color Tint,
    Color Ink, Color Muted, Color Divider,
    Color Blue, Color Mint, Color Yellow, Color Pink, Color Lavender,
    Color OnBlue, Color OnAccent, Color Link, Color Shadow, Color Border);

public static class Theme
{
    private static Color Hex(string h) => ColorTranslator.FromHtml(h);

    public static readonly Palette Light = new(
        Page: Hex("#FFFAEB"), Surface: Hex("#FFFFFF"), SurfaceWarm: Hex("#FFFAEB"), Tint: Hex("#E8EAFF"),
        Ink: Hex("#111111"), Muted: Hex("#595953"), Divider: Hex("#D9D9D9"),
        Blue: Hex("#3B5BFF"), Mint: Hex("#5EEAD4"), Yellow: Hex("#FFE45E"), Pink: Hex("#FF6B9D"), Lavender: Hex("#C4B5FD"),
        OnBlue: Hex("#FFFFFF"), OnAccent: Hex("#111111"), Link: Hex("#3B5BFF"), Shadow: Hex("#111111"), Border: Hex("#111111"));

    public static readonly Palette Dark = new(
        Page: Hex("#0F172A"), Surface: Hex("#1E293B"), SurfaceWarm: Hex("#1E293B"), Tint: Hex("#27324A"),
        Ink: Hex("#FFFBF0"), Muted: Hex("#CBD5E1"), Divider: Hex("#334155"),
        Blue: Hex("#3B5BFF"), Mint: Hex("#5EEAD4"), Yellow: Hex("#FFE45E"), Pink: Hex("#FF6B9D"), Lavender: Hex("#C4B5FD"),
        OnBlue: Hex("#FFFFFF"), OnAccent: Hex("#111111"), Link: Hex("#5EEAD4"), Shadow: Hex("#111111"), Border: Hex("#111111"));

    /// <summary>
    /// Faktor skala DPI (1.0 = 96 DPI, 1.25 = 125%). Semua ukuran piksel Figma dilewatkan S() supaya
    /// tampilan sama besar dengan desain di layar berskala. Dibaca saat pertama dipakai (setelah SetHighDpiMode).
    /// </summary>
    public static float Scale { get; set; } = DeteksiSkala();

    private static float DeteksiSkala()
    {
        try
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return Math.Max(1f, g.DpiX / 96f);
        }
        catch { return 1f; }
    }

    public static int S(int px) => (int)Math.Round(px * Scale);
    public static float S(float px) => px * Scale;

    public static Palette Current { get; private set; } = Light;
    public static bool IsDark => ReferenceEquals(Current, Dark);

    /// <summary>Dipicu setiap kali mode berganti; kontrol memanggil Invalidate/refresh.</summary>
    public static event Action? Changed;

    public static void Toggle()
    {
        Current = IsDark ? Light : Dark;
        Changed?.Invoke();
    }

    public static class Metrics
    {
        public static int Border => S(2);
        public static int Shadow => S(4);
        public static int ShadowHover => S(8);
        public static int ShadowPressed => S(1);
        public static int PressOffset => S(3);
        public static int HoverLift => S(4);
        public static int RadiusSidebar => S(24);
        public static int RadiusCard => S(20);
        public static int RadiusNav => S(16);
        public static int RadiusInput => S(14);
        public static int RadiusSmall => S(12);
        public static int SidebarWidth => S(228);
        public static int Gap => S(28);
        public static int Padding => S(18);
        public static int MinWindowWidth => S(1024);
        public static int MinWindowHeight => S(640);
    }

    /// <summary>
    /// Font Figma: Space Grotesk (display) dan Inter (teks), dimuat dari assets/fonts.
    /// Kalau file tidak ada, jatuh ke Segoe UI.
    /// </summary>
    public static class Fonts
    {
        private static readonly PrivateFontCollection Collection = new();
        private static readonly FontFamily DisplayFamily;
        private static readonly FontFamily BodyFamily;

        static Fonts()
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "assets", "fonts");
            foreach (var file in new[] { "SpaceGrotesk-Bold.ttf", "Inter-Regular.ttf", "Inter-Bold.ttf" })
            {
                string path = Path.Combine(dir, file);
                if (File.Exists(path))
                {
                    try { Collection.AddFontFile(path); } catch { /* fallback */ }
                }
            }
            DisplayFamily = Find("Space Grotesk") ?? new FontFamily("Segoe UI");
            BodyFamily = Find("Inter") ?? new FontFamily("Segoe UI");
        }

        private static FontFamily? Find(string name) =>
            Collection.Families.FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        public static bool UsingBundledFonts => Collection.Families.Length > 0;

        public static Font Display(float px) =>
            new(DisplayFamily, px * Scale, DisplayFamily.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        public static Font Body(float px, bool bold = false) =>
            new(BodyFamily, px * Scale, bold && BodyFamily.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        public static Font Icon(float px) => new("Segoe Fluent Icons", px * Scale, GraphicsUnit.Pixel);
    }

}
