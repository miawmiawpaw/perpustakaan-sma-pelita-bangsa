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

    public static Label Link(string text, Action onClick, Font? font = null)
    {
        var l = Text(text, font ?? Theme.Fonts.Body(12, bold: true), Theme.Current.Link);
        l.Cursor = Cursors.Hand;
        l.Click += (_, _) => onClick();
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
