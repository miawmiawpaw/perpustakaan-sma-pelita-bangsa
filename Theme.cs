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
        public const int Border = 2, Shadow = 4, ShadowHover = 8, ShadowPressed = 1, PressOffset = 3, HoverLift = 4;
        public const int RadiusSidebar = 24, RadiusCard = 20, RadiusNav = 16, RadiusInput = 14, RadiusSmall = 12;
        public const int SidebarWidth = 228, Gap = 28, Padding = 18;
        public const int MinWindowWidth = 1024, MinWindowHeight = 640;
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
            new(DisplayFamily, px, DisplayFamily.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        public static Font Body(float px, bool bold = false) =>
            new(BodyFamily, px, bold && BodyFamily.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        public static Font Icon(float px) => new("Segoe Fluent Icons", px, GraphicsUnit.Pixel);
    }

    // ---- Token lama: dipakai UI lama sampai Task 8 menghapusnya ----

    [Obsolete("Gunakan Theme.Current")]
    public static class Colors
    {
        public static readonly Color Primary900 = Hex("#0F2A5C");
        public static readonly Color Primary700 = Hex("#1E3A8A");
        public static readonly Color Primary800 = Hex("#1E40AF");
        public static readonly Color Primary600 = Hex("#1D4ED8");
        public static readonly Color Primary100 = Hex("#E0E7FF");
        public static readonly Color Primary50 = Hex("#EFF6FF");
        public static readonly Color Neutral0 = Color.White;
        public static readonly Color Neutral50 = Hex("#F8FAFC");
        public static readonly Color Neutral100 = Hex("#F1F5F9");
        public static readonly Color Neutral200 = Hex("#E2E8F0");
        public static readonly Color BorderStrong = Hex("#7C8BA1");
        public static readonly Color Neutral500 = Hex("#64748B");
        public static readonly Color Neutral600 = Hex("#475569");
        public static readonly Color Neutral900 = Hex("#0F172A");
        public static readonly Color SuccessText = Hex("#047857");
        public static readonly Color SuccessFill = Hex("#D1FAE5");
        public static readonly Color WarningText = Hex("#B45309");
        public static readonly Color WarningFill = Hex("#FEF3C7");
        public static readonly Color DangerText = Hex("#B91C1C");
        public static readonly Color DangerFill = Hex("#FEE2E2");
    }

    [Obsolete("Gunakan Theme.Metrics")]
    public static class Spacing
    {
        public const int S1 = 4, S2 = 8, S3 = 12, S4 = 16, S5 = 24, S6 = 32, S7 = 48;
    }

    [Obsolete("Gunakan Theme.Metrics")]
    public static class Radius
    {
        public const int Small = 4, Medium = 8, Large = 12, XLarge = 16;
    }

    [Obsolete("Gunakan Theme.Metrics")]
    public static class Sizes
    {
        public const int Sidebar = 240, Header = 72, Input = 36, LoginInput = 40;
        public const int Button = 36, LoginButton = 44, TableRow = 44, TableHeader = 40;
        public const int MinWindowWidth = 1024, MinWindowHeight = 640;
    }

    [Obsolete("Gunakan Theme.Fonts")]
    public static class LegacyFonts
    {
        public static Font Caption => new("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font Body => new("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel);
        public static Font Label => new("Segoe UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font H3 => new("Segoe UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font H2 => new("Segoe UI", 24f, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font H1 => new("Segoe UI", 32f, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font Icon => new("Segoe Fluent Icons", 20f, GraphicsUnit.Pixel);
    }
}
