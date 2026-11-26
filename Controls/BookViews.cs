using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Controls;

public enum LineStyle { Muted, Bold, Small, SmallBold, Link }

/// <summary>Kartu buku katalog (Figma 48:894): kotak sampul, stiker, judul, penulis, rak, ketersediaan, tombol kuning.</summary>
public class BookCard : BrutalPanel
{
    public event Action<Buku>? LihatBuku;

    public BookCard(Buku buku, int width, bool showButton = true)
    {
        Hoverable = true;
        Width = width;
        ContentPadding = new Padding(S(12));
        var p = Theme.Current;
        int inner = width - Padding.Horizontal;

        var coverBox = new BrutalPanel { Fill = p.SurfaceWarm, Radius = S(14), Shadow = 0, Width = inner, Height = S(156), ContentPadding = new Padding(0) };
        var cover = new CoverBox(buku, new Size(S(98), S(136)));
        cover.Location = new Point((inner - cover.Width) / 2, S(10));
        coverBox.Controls.Add(cover);

        var col = UiKit.Stack(gap: S(6));
        col.Location = new Point(Padding.Left, Padding.Top);
        col.Add(coverBox);
        col.Add(new StatusSticker(StatusSticker.DariBuku(buku)), S(12));
        col.Add(UiKit.Line(buku.Judul, Theme.Fonts.Display(19), p.Ink, inner));
        col.Add(UiKit.Line(buku.Penulis, Theme.Fonts.Body(12), p.Muted, inner), S(2));
        col.Add(UiKit.Line($"Rak {buku.LokasiRak}", Theme.Fonts.Body(11, bold: true), p.Ink, inner), S(4));
        col.Add(UiKit.Line($"{(buku.Tersedia ? 1 : 0)} dari 1 eksemplar tersedia", Theme.Fonts.Body(10), p.Muted, inner), S(2));
        if (showButton)
        {
            var b = new BrutalButton { Text = "Lihat buku", Glyph = "↗", Variant = BrutalVariant.Yellow, Width = inner, ButtonHeight = S(44) };
            b.Height = S(44) + Theme.Metrics.Shadow;
            b.Click += (_, _) => LihatBuku?.Invoke(buku);
            col.Add(b, S(12));
        }
        Controls.Add(col);
        Height = col.GetPreferredSize(Size.Empty).Height + Padding.Vertical;
        Cursor = Cursors.Hand;
        Click += (_, _) => LihatBuku?.Invoke(buku);
        // Isi kartu (sampul, judul, teks) menutupi hampir seluruh kartu dan menelan klik; teruskan ke kartu.
        void Teruskan(Control induk)
        {
            foreach (Control c in induk.Controls)
            {
                if (c is BrutalButton) continue; // tombol "Lihat buku" sudah punya handler sendiri
                c.Click += (_, _) => LihatBuku?.Invoke(buku);
                Teruskan(c);
            }
        }
        Teruskan(this);
    }
}

/// <summary>
/// Kartu buku horizontal (Beranda, Pinjamanku): sampul kiri, stiker + judul + baris info kanan, footer opsional di bawah.
/// </summary>
public class BookRow : BrutalPanel
{
    public BookRow(Buku buku, StatusKind? sticker, IEnumerable<(string Text, LineStyle Style)> lines, int width,
        Control? footer = null, Action? onLink = null, Size? coverSize = null)
    {
        Width = width;
        ContentPadding = new Padding(S(16));
        var p = Theme.Current;
        var cs = coverSize ?? new Size(S(76), S(108));
        var cover = new CoverBox(buku, cs) { Location = new Point(Padding.Left, Padding.Top) };
        Controls.Add(cover);

        int textX = cover.Right + S(16);
        int textW = width - textX - Padding.Right;
        var col = UiKit.Stack(gap: S(4));
        col.Location = new Point(textX, Padding.Top - S(4));
        if (sticker is StatusKind k) col.Add(new StatusSticker(k));
        col.Add(UiKit.Line(buku.Judul, Theme.Fonts.Display(19), p.Ink, textW), S(6));
        foreach (var (text, style) in lines)
        {
            Label l = style switch
            {
                LineStyle.Bold => UiKit.Line(text, Theme.Fonts.Body(14, bold: true), p.Ink, textW),
                LineStyle.Small => UiKit.Line(text, Theme.Fonts.Body(11), p.Muted, textW),
                LineStyle.SmallBold => UiKit.Line(text, Theme.Fonts.Body(11, bold: true), p.Ink, textW),
                LineStyle.Link => UiKit.Link(text, onLink ?? (() => { })),
                _ => UiKit.Line(text, Theme.Fonts.Body(12), p.Muted, textW),
            };
            col.Add(l, S(style == LineStyle.Bold ? 6 : 4));
        }
        Controls.Add(col);

        int bottom = Math.Max(cover.Bottom, col.Top + col.GetPreferredSize(Size.Empty).Height);
        if (footer != null)
        {
            footer.Location = new Point(Padding.Left, bottom + S(14));
            int fw = width - Padding.Horizontal;
            if (footer is InfoBanner ib) ib.WithWidth(fw); else footer.Width = fw;
            Controls.Add(footer);
            bottom = footer.Bottom;
        }
        Height = bottom + Padding.Bottom;
    }
}

/// <summary>
/// Tabel Figma: header lavender membulat, baris dengan pembatas 1 px. Sel berupa kontrol (teks/stiker).
/// </summary>
public class BrutalTable : BrutalPanel
{
    private (string Header, float Weight)[] _cols = Array.Empty<(string, float)>();
    private readonly List<Control[]> _rows = new();
    private static int HeaderH => S(40);
    private static int RowH => S(60);

    internal IReadOnlyList<Control[]> Rows => _rows;

    public string? Footer { get; set; }

    public BrutalTable()
    {
        ContentPadding = new Padding(S(16));
    }

    public void SetColumns(params (string Header, float Weight)[] kolom)
    {
        _cols = kolom;
        Bangun();
    }

    public void SetRows(IEnumerable<Control[]> rows)
    {
        _rows.Clear();
        _rows.AddRange(rows);
        Bangun();
    }

    /// <summary>Sel teks dua baris (judul tebal + subjudul kecil).</summary>
    public static Control Cell(string judul, string? sub = null, bool bold = true)
    {
        var col = UiKit.Stack(gap: S(2));
        col.Add(UiKit.Text(judul, Theme.Fonts.Body(13, bold), Theme.Current.Ink));
        if (!string.IsNullOrEmpty(sub)) col.Add(UiKit.Text(sub, Theme.Fonts.Body(11), Theme.Current.Muted));
        return col;
    }

    private void Bangun()
    {
        SuspendLayout();
        foreach (Control c in Controls.Cast<Control>().ToList()) { Controls.Remove(c); c.Dispose(); }
        foreach (var (h, _) in _cols)
        {
            var l = UiKit.Text(h.ToUpperInvariant(), Theme.Fonts.Body(11, bold: true), Theme.Current.OnAccent);
            l.BackColor = Theme.Current.Lavender; // di atas pita header yang digambar OnPaint, bukan di atas isi kartu
            Controls.Add(l);
        }
        foreach (var row in _rows) foreach (var cell in row) Controls.Add(cell);
        if (_rows.Count == 0)
            Controls.Add(UiKit.Text("Belum ada catatan.", Theme.Fonts.Body(13), Theme.Current.Muted));
        if (Footer != null)
            Controls.Add(UiKit.Text(Footer, Theme.Fonts.Body(11), Theme.Current.Muted));
        int rows = Math.Max(1, _rows.Count);
        Height = Padding.Top + HeaderH + rows * RowH + S(Footer != null ? 34 : 4) + Padding.Bottom;
        ResumeLayout(true);
    }

    private int[] Kolom()
    {
        float total = _cols.Sum(c => c.Weight);
        int w = (int)CardRect.Width - Padding.Left - (Padding.Right - (Hoverable ? Theme.Metrics.ShadowHover : Shadow)) - S(24);
        return _cols.Select(c => (int)(w * c.Weight / Math.Max(1, total))).ToArray();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_cols.Length == 0) return;
        var widths = Kolom();
        int x0 = Padding.Left + S(12), y = Padding.Top;
        int i = 0, x = x0;
        for (int c = 0; c < _cols.Length; c++, i++)
        {
            var l = Controls[i];
            l.Location = new Point(x, y + (HeaderH - l.Height) / 2);
            x += widths[c];
        }
        y += HeaderH;
        foreach (var row in _rows)
        {
            x = x0;
            for (int c = 0; c < row.Length && c < widths.Length; c++)
            {
                var cell = row[c];
                Batasi(cell, widths[c] - S(12));
                cell.Location = new Point(x, y + (RowH - cell.Height) / 2);
                x += widths[c];
            }
            y += RowH;
        }
        if (_rows.Count == 0) Controls[i].Location = new Point(x0, y + S(18));
        if (Footer != null) Controls[Controls.Count - 1].Location = new Point(Padding.Left, y + (_rows.Count == 0 ? RowH : 0) + S(12));
    }

    /// <summary>Label di dalam sel dibatasi lebar kolom: satu baris, elipsis bila terlalu panjang.</summary>
    private static void Batasi(Control cell, int lebar)
    {
        lebar = Math.Max(S(24), lebar);
        if (cell is Label l)
        {
            int pref = l.AutoSize ? l.PreferredWidth : l.Width;
            l.AutoSize = false;
            l.AutoEllipsis = true;
            l.Size = new Size(Math.Min(pref, lebar), (int)Math.Ceiling(l.Font.GetHeight() * 1.25f));
            return;
        }
        if (cell is FlowLayoutPanel f)
        {
            f.MaximumSize = new Size(lebar, 0);
            foreach (Control c in f.Controls) Batasi(c, lebar);
            // Ukur ulang di sini: AutoSize sel dihitung di base.OnLayout sebelum labelnya dibatasi,
            // dan setelah layar dibangun ulang tidak ada layout lain yang membetulkannya (tinggi sel jadi 0).
            f.Size = f.GetPreferredSize(Size.Empty);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_cols.Length == 0) return;
        var g = e.Graphics;
        var p = Theme.Current;
        float left = Padding.Left, right = CardRect.Right - S(16);
        BrutalDraw.Card(g, new RectangleF(left, Padding.Top, right - left, HeaderH - S(4)), p.Lavender, 12, 0, border: false);
        using var pen = new Pen(p.Divider, 1);
        float y = Padding.Top + HeaderH;
        for (int r = 0; r < _rows.Count; r++)
        {
            y += RowH;
            if (r < _rows.Count - 1 || Footer != null) g.DrawLine(pen, left, y, right, y);
        }
    }
}
