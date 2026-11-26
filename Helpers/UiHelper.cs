using System.Drawing.Drawing2D;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Helpers;

/// <summary>
/// Sampul buku: foto dari FotoPath bila ada, selain itu sampul flat bergaya Figma.
/// </summary>
public static class UiHelper
{
    /// <summary>Warna sampul flat (Figma) + apakah teks di atasnya gelap.</summary>
    public static (Color Fill, bool DarkText) FigmaCoverColor(string? judul)
    {
        string s = (judul ?? "").ToLowerInvariant();
        if (s.Contains("bumi")) return (ColorTranslator.FromHtml("#223C6F"), false);
        if (s.Contains("laskar")) return (ColorTranslator.FromHtml("#F4994A"), true);
        if (s.Contains("laut")) return (ColorTranslator.FromHtml("#8ED3DC"), true);
        if (s.Contains("filosofi")) return (ColorTranslator.FromHtml("#E1533C"), false);
        if (s.Contains("menara")) return (ColorTranslator.FromHtml("#F2D58A"), true);
        if (s.Contains("hujan")) return (ColorTranslator.FromHtml("#5B7DB1"), false);
        if (s.Contains("pulang")) return (ColorTranslator.FromHtml("#7A3E48"), false);
        if (s.Contains("algoritma") || s.Contains("java")) return (ColorTranslator.FromHtml("#3B5BFF"), false);
        if (s.Contains("fisika")) return (ColorTranslator.FromHtml("#5EEAD4"), true);
        if (s.Contains("sejarah")) return (ColorTranslator.FromHtml("#EFE3C8"), true);
        Color[] palet = { ColorTranslator.FromHtml("#C4B5FD"), ColorTranslator.FromHtml("#FF6B9D"),
                          ColorTranslator.FromHtml("#FFE45E"), ColorTranslator.FromHtml("#223C6F") };
        int i = Math.Abs((judul ?? "").Aggregate(17, (h, c) => h * 31 + c)) % palet.Length;
        return (palet[i], i != 3);
    }

    /// <summary>Sampul flat: warna solid, penulis kecil + judul tebal di kiri atas, gelombang di bawah.</summary>
    public static Bitmap CreateFlatCover(Buku? b, int w, int h)
    {
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var (fill, dark) = FigmaCoverColor(b?.Judul);
        var ink = ColorTranslator.FromHtml("#111111");
        var text = dark ? ink : Color.White;
        g.Clear(fill);

        using (var spine = new SolidBrush(Color.FromArgb(38, ink)))
            g.FillRectangle(spine, Math.Max(2, w / 30), 0, Math.Max(3, w / 20), h);

        float pad = Math.Max(5, w * 0.1f);
        using (var fAuthor = new Font("Segoe UI", Math.Max(5, w * 0.065f), FontStyle.Bold, GraphicsUnit.Pixel))
        using (var br = new SolidBrush(text))
            g.DrawString((b?.Penulis ?? "").ToUpperInvariant(), fAuthor, br, new RectangleF(pad, pad, w - pad * 2, fAuthor.Height + 2));

        string judul = b?.Judul ?? "Judul";
        int kataTerpanjang = judul.Split(' ').Max(k => k.Length);
        float px = Math.Min(w * 0.17f, (w - pad * 2) / Math.Max(1, kataTerpanjang * 0.72f)) / Theme.Scale;
        using (var fTitle = Theme.Fonts.Display(Math.Max(6, px)))
        using (var br = new SolidBrush(text))
        using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord })
        {
            float top = pad + Math.Max(5, w * 0.065f) + 4;
            g.DrawString(judul, fTitle, br, new RectangleF(pad, top, w - pad * 2, h * 0.5f), sf);
        }

        using (var pen = new Pen(text, Math.Max(1.5f, w / 45f)))
        {
            float y = h * 0.82f;
            using var wave = new GraphicsPath();
            wave.AddBezier(0, y, w * 0.3f, y - h * 0.12f, w * 0.55f, y + h * 0.1f, w, y - h * 0.05f);
            g.DrawPath(pen, wave);
        }
        return bmp;
    }

    /// <summary>
    /// Sampul untuk ditampilkan: foto dari FotoPath bila ada dan valid (dipotong pas, center-crop),
    /// selain itu sampul flat. Tidak pernah melempar exception.
    /// </summary>
    public static Bitmap LoadCover(Buku b, Size size)
    {
        int w = Math.Max(1, size.Width), h = Math.Max(1, size.Height);
        string? path = ResolveCoverPath(b.FotoPath);
        if (path != null)
        {
            try
            {
                using var src = Image.FromFile(path);
                var bmp = new Bitmap(w, h);
                using var g = Graphics.FromImage(bmp);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Max((float)w / src.Width, (float)h / src.Height);
                float sw = w / scale, sh = h / scale;
                var srcRect = new RectangleF((src.Width - sw) / 2, (src.Height - sh) / 2, sw, sh);
                g.DrawImage(src, new RectangleF(0, 0, w, h), srcRect, GraphicsUnit.Pixel);
                return bmp;
            }
            catch
            {
                // file rusak / bukan gambar → sampul flat
            }
        }
        return CreateFlatCover(b, w, h);
    }

    private static string? ResolveCoverPath(string? fotoPath)
    {
        if (string.IsNullOrWhiteSpace(fotoPath)) return null;
        try
        {
            if (Path.IsPathRooted(fotoPath)) return File.Exists(fotoPath) ? fotoPath : null;
            foreach (var root in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
            {
                string full = Path.Combine(root, fotoPath);
                if (File.Exists(full)) return full;
            }
        }
        catch { }
        return null;
    }
}
