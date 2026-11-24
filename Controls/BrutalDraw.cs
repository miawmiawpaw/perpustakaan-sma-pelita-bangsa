using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>
/// Primitif gambar neo-brutalism: kotak membulat, garis 2 px, bayangan keras tanpa blur.
/// </summary>
public static class BrutalDraw
{
    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Max(0.1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Prepare(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    /// <summary>
    /// Menggambar kartu di <paramref name="card"/> dengan bayangan keras sebesar <paramref name="shadow"/> ke kanan-bawah.
    /// border=false untuk banner datar di dalam kartu.
    /// </summary>
    public static void Card(Graphics g, RectangleF card, Color fill, float radius, int shadow, bool border = true)
    {
        var p = Theme.Current;
        if (shadow > 0)
        {
            using var sp = Rounded(new RectangleF(card.X + shadow, card.Y + shadow, card.Width, card.Height), radius);
            using var sb = new SolidBrush(p.Shadow);
            g.FillPath(sb, sp);
        }
        using var path = Rounded(card, radius);
        using (var fb = new SolidBrush(fill)) g.FillPath(fb, path);
        if (border)
        {
            using var pen = new Pen(p.Border, Theme.Metrics.Border) { Alignment = PenAlignment.Inset };
            g.DrawPath(pen, path);
        }
    }

    /// <summary>Teks satu/multi baris dengan elipsis bila tidak muat.</summary>
    public static void Text(Graphics g, string text, Font font, Color color, RectangleF rect,
        StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Near, bool wrap = false)
    {
        using var sf = new StringFormat
        {
            Alignment = h,
            LineAlignment = v,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = wrap ? 0 : StringFormatFlags.NoWrap,
        };
        using var b = new SolidBrush(color);
        g.DrawString(text, font, b, rect, sf);
    }

    public static SizeF Measure(string text, Font font)
    {
        using var bmp = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bmp);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        return g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic);
    }
}
