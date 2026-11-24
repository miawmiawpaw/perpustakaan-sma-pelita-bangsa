using static PerpustakaanPelitaBangsa.Theme;
using System.Drawing.Drawing2D;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Controls;

public enum StatusKind { Ready, Dipinjam, Telat, SudahKembali, Pinjam, Kembali }

/// <summary>
/// Stiker status Figma: pill, garis 2 px, miring -2°, warna + titik + teks (tidak bergantung warna saja).
/// </summary>
public class StatusSticker : Control
{
    private StatusKind _kind;

    public StatusSticker(StatusKind kind)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.Fonts.Body(11, bold: true);
        Margin = new Padding(0);
        Kind = kind;
    }

    public StatusKind Kind
    {
        get => _kind;
        set { _kind = value; Size = Ukuran(); Invalidate(); }
    }

    public static string Label(StatusKind k) => k switch
    {
        StatusKind.Ready => "Ready dipinjam",
        StatusKind.Dipinjam => "Lagi dipinjam",
        StatusKind.Telat => "Telat nih",
        StatusKind.SudahKembali => "Sudah kembali",
        StatusKind.Pinjam => "Pinjam",
        _ => "Kembali",
    };

    public static StatusKind DariBuku(Buku b) => b.Tersedia ? StatusKind.Ready : StatusKind.Dipinjam;

    public static StatusKind DariTransaksi(Transaksi t, DateTime hariIni) =>
        !Peminjaman.SedangDipinjam(t) ? StatusKind.SudahKembali
        : Peminjaman.HariTerlambat(t, hariIni) > 0 ? StatusKind.Telat
        : StatusKind.Dipinjam;

    private static (Color fill, Color? dot, string prefix) Gaya(StatusKind k)
    {
        var p = Theme.Current;
        return k switch
        {
            StatusKind.Ready => (p.Mint, Color.FromArgb(0x22, 0xC5, 0x5E), ""),
            StatusKind.Dipinjam => (p.Pink, Color.FromArgb(0xEF, 0x44, 0x44), ""),
            StatusKind.Telat => (p.Yellow, Color.FromArgb(0xFA, 0xCC, 0x15), ""),
            StatusKind.SudahKembali => (p.Mint, null, "✓ "),
            StatusKind.Pinjam => (p.Lavender, null, ""),
            _ => (p.Mint, null, ""),
        };
    }

    private bool Miring => _kind is not (StatusKind.Pinjam or StatusKind.Kembali);
    private string Teks => Gaya(_kind).prefix + Label(_kind);

    private Size Ukuran()
    {
        var s = BrutalDraw.Measure(Teks, Font);
        int dot = Gaya(_kind).dot is null ? 0 : S(14);
        return new Size((int)Math.Ceiling(s.Width) + S(28) + dot, (int)Math.Ceiling(Font.GetHeight()) + S(20));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        BrutalDraw.Prepare(g);
        var (fill, dot, _) = Gaya(_kind);
        var pill = new RectangleF(S(3), S(4), Width - S(8), Height - S(9));
        if (Miring)
        {
            g.TranslateTransform(Width / 2f, Height / 2f);
            g.RotateTransform(-2);
            g.TranslateTransform(-Width / 2f, -Height / 2f);
        }
        BrutalDraw.Card(g, pill, fill, pill.Height / 2, 0);
        float x = pill.X + S(10);
        if (dot is Color dc)
        {
            float d = S(9);
            var dr = new RectangleF(x, pill.Y + (pill.Height - d) / 2, d, d);
            using var b = new SolidBrush(dc);
            g.FillEllipse(b, dr);
            using var pen = new Pen(Theme.Current.Border, S(1.2f));
            g.DrawEllipse(pen, dr);
            x += S(14);
        }
        BrutalDraw.Text(g, Teks, Font, Theme.Current.OnAccent, new RectangleF(x, pill.Y, pill.Right - x, pill.Height),
            StringAlignment.Near, StringAlignment.Center);
        g.ResetTransform();
    }
}
