namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>
/// Pabrik label/tautan bergaya Figma. UseCompatibleTextRendering wajib supaya font
/// dari PrivateFontCollection (Space Grotesk/Inter) ikut terpakai.
/// </summary>
public static class UiKit
{
    public static Label Text(string text, Font font, Color? color = null, int maxWidth = 0)
    {
        var l = new Label
        {
            Text = text,
            Font = font,
            ForeColor = color ?? Theme.Current.Ink,
            BackColor = Color.Transparent,
            UseCompatibleTextRendering = true,
            AutoSize = true,
            AutoEllipsis = true,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        // Emoji butuh font fallback; GDI+ (compatible rendering) tidak punya, jadi pakai GDI untuk label beremoji.
        if (text.Any(char.IsSurrogate)) l.UseCompatibleTextRendering = false;
        if (maxWidth > 0) l.MaximumSize = new Size(maxWidth, 0);
        return l;
    }

    /// <summary>Label dengan lebar tetap; satu baris dan dipotong elipsis bila terlalu panjang.</summary>
    public static Label Line(string text, Font font, Color? color, int width)
    {
        var l = Text(text, font, color);
        l.AutoSize = false;
        l.Width = width;
        l.Height = (int)Math.Ceiling(font.GetHeight() * 1.25f);
        return l;
    }

    /// <summary>Tautan teks. LinkLabel (bukan Label) supaya bisa dicapai dengan Tab dan diaktifkan dengan Enter.</summary>
    public static LinkLabel Link(string text, Action onClick, Font? font = null, Color? color = null)
    {
        var warna = color ?? Theme.Current.Link;
        var l = new LinkLabel
        {
            Text = text,
            Font = font ?? Theme.Fonts.Body(12, bold: true),
            LinkColor = warna,
            ActiveLinkColor = warna,
            VisitedLinkColor = warna,
            LinkBehavior = LinkBehavior.HoverUnderline,
            BackColor = Color.Transparent,
            UseCompatibleTextRendering = !text.Any(char.IsSurrogate),
            AutoSize = true,
            Margin = new Padding(0),
            Padding = new Padding(0),
            TabStop = true,
            AccessibleRole = AccessibleRole.Link,
        };
        l.LinkClicked += (_, _) => onClick();
        return l;
    }

    public static FlowLayoutPanel Stack(FlowDirection dir = FlowDirection.TopDown, int gap = 0)
    {
        return new FlowLayoutPanel
        {
            FlowDirection = dir,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0),
            Tag = gap,
        };
    }

    /// <summary>Menambahkan kontrol ke stack dengan jarak <paramref name="gap"/> sebelum item kedua dst.</summary>
    public static T Add<T>(this FlowLayoutPanel stack, T c, int? gap = null) where T : Control
    {
        int g = gap ?? (stack.Tag is int t ? t : 0);
        if (stack.Controls.Count > 0)
            c.Margin = stack.FlowDirection is FlowDirection.TopDown or FlowDirection.BottomUp
                ? new Padding(0, g, 0, 0)
                : new Padding(g, 0, 0, 0);
        stack.Controls.Add(c);
        return c;
    }

    /// <summary>
    /// Mengganti latar transparan dengan warna latar sebenarnya (isi kartu terdekat, atau warna halaman).
    /// Latar transparan di WinForms memaksa induknya menggambar ulang sekali per anak, dan itu yang
    /// membuat layar kelap-kelip saat scroll dan pindah halaman. Semua kontrol di aplikasi ini berdiri di atas
    /// warna polos, jadi sudut bulat dan bayangan tetap benar. Pengecualian: toast, yang melayang di atas konten.
    /// </summary>
    public static void Solidkan(Control root)
    {
        foreach (Control c in root.Controls) SolidkanSatu(c);
    }

    private static void SolidkanSatu(Control c)
    {
        if (c.Tag as string == "toast") return;
        if (c.BackColor == Color.Transparent) c.BackColor = LatarEfektif(c.Parent);
        foreach (Control anak in c.Controls) SolidkanSatu(anak);
    }

    /// <summary>Warna yang benar-benar tampil di belakang kontrol: isi kartu terdekat atau latar induk yang tidak transparan.</summary>
    public static Color LatarEfektif(Control? p)
    {
        for (; p != null; p = p.Parent)
        {
            if (p is BrutalPanel bp) return bp.FillSaatIni;
            if (p.BackColor.A == 255) return p.BackColor;
        }
        return Theme.Current.Page;
    }

    /// <summary>Dipakai saat kartu berganti warna (hover): latar anak yang ikut warna lama diganti warna baru.</summary>
    public static void GantiLatar(Control kartu, Color lama, Color baru)
    {
        foreach (Control c in kartu.Controls)
        {
            if (c.BackColor == lama) c.BackColor = baru;
            if (c is BrutalPanel) continue; // isi kartu bersarang punya warna sendiri
            GantiLatar(c, lama, baru);
        }
    }

    /// <summary>Rasio kontras WCAG antara dua warna (1–21).</summary>
    public static double Kontras(Color a, Color b)
    {
        static double L(Color c)
        {
            static double K(int v) { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
            return 0.2126 * K(c.R) + 0.7152 * K(c.G) + 0.0722 * K(c.B);
        }
        double la = L(a), lb = L(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Campuran <paramref name="a"/> sebanyak <paramref name="t"/> di atas <paramref name="b"/> (warna solid).</summary>
    public static Color Campur(Color a, Color b, double t) => Color.FromArgb(
        (int)Math.Round(a.R * t + b.R * (1 - t)), (int)Math.Round(a.G * t + b.G * (1 - t)), (int)Math.Round(a.B * t + b.B * (1 - t)));

    public static string FormatTanggal(DateTime d) =>
        d.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));

    public static string FormatTanggalPendek(DateTime d) =>
        d.ToString("d MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));

    public static string Inisial(string nama)
    {
        var parts = nama.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
            _ => $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}",
        };
    }
}
