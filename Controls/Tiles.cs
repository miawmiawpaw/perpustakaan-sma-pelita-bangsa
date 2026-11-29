using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Helpers;
using PerpustakaanPelitaBangsa.Models;
using MenuItem = PerpustakaanPelitaBangsa.Models.MenuItem;

namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>Kartu angka besar (Figma "02 Dipinjam").</summary>
public class StatTile : BrutalPanel
{
    public StatTile(string angka, string label, Color fill, Color? teks = null)
    {
        Fill = fill;
        var warna = teks ?? Theme.Current.OnAccent;
        Height = S(100) + Shadow;
        ContentPadding = new Padding(S(18), S(14), S(18), S(14));
        var stack = UiKit.Stack(gap: S(6));
        stack.Add(UiKit.Text(angka, Theme.Fonts.Display(34), warna));
        stack.Add(UiKit.Text(label, Theme.Fonts.Body(13, bold: true), warna));
        stack.Location = new Point(Padding.Left, Padding.Top - S(2));
        Controls.Add(stack);
    }

    public static string DuaDigit(int n) => n.ToString("00");
}

/// <summary>Item navigasi sidebar: aktif = biru + garis + bayangan; tidak aktif = polos.</summary>
public class NavItem : Control
{
    private bool _active, _hover;
    public MenuItem Item { get; }
    public event Action<string>? Selected;

    public NavItem(MenuItem item)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                 | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Item = item;
        Text = item.Label;
        Height = S(52) + Theme.Metrics.Shadow;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleName = item.Label;
        AccessibleRole = AccessibleRole.MenuItem;
    }

    public bool Active { get => _active; set { _active = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        BrutalDraw.Prepare(g);
        var p = Theme.Current;
        var rect = new RectangleF(0, 0, Width - Theme.Metrics.Shadow - S(1), Height - Theme.Metrics.Shadow - S(1));
        Color text = p.Ink;
        if (_active)
        {
            BrutalDraw.Card(g, rect, p.Blue, Theme.Metrics.RadiusNav, Theme.Metrics.Shadow);
            text = p.OnBlue;
        }
        else if (_hover || (Focused && ShowFocusCues)) // penanda fokus hanya saat navigasi keyboard
        {
            BrutalDraw.Card(g, rect, p.Tint, Theme.Metrics.RadiusNav, 0, border: false);
        }
        using var icon = Theme.Fonts.Icon(20);
        TextRenderer.DrawText(g, Item.Glyph, icon, new Rectangle(S(14), 0, S(26), (int)rect.Height), text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        using var f = Theme.Fonts.Body(14, bold: true);
        BrutalDraw.Text(g, Item.Label, f, text, new RectangleF(S(50), 0, rect.Width - S(56), rect.Height), v: StringAlignment.Center);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Selected?.Invoke(Item.Key); }
    protected override bool IsInputKey(Keys k) => k is Keys.Enter or Keys.Space || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) { Selected?.Invoke(Item.Key); e.Handled = true; }
    }
}

/// <summary>Sampul buku dengan garis 2 px dan sudut 4 px (foto atau sampul flat).</summary>
public class CoverBox : Control
{
    private readonly Bitmap _img;

    public CoverBox(Buku buku, Size size)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = size;
        _img = UiHelper.LoadCover(buku, size);
        Margin = new Padding(0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        BrutalDraw.Prepare(g);
        var r = new RectangleF(S(1), S(1), Width - S(2), Height - S(2));
        using var path = BrutalDraw.Rounded(r, S(4));
        g.SetClip(path);
        g.DrawImage(_img, r);
        g.ResetClip();
        using var pen = new Pen(Theme.Current.Border, Theme.Metrics.Border);
        g.DrawPath(pen, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _img.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Banner info satu baris (kuning/mint/pink). Flat = tanpa garis/bayangan, untuk di dalam kartu.</summary>
public class InfoBanner : BrutalPanel
{
    public InfoBanner(string text, Color fill, string? glyph = "✦", string? title = null, bool flat = false)
    {
        Fill = fill;
        Radius = flat ? S(12) : Theme.Metrics.RadiusNav;
        if (flat) { Border = false; Shadow = 0; }
        ContentPadding = flat ? new Padding(S(12), S(8), S(12), S(8)) : new Padding(S(18), S(14), S(18), S(14));
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var row = UiKit.Stack(FlowDirection.LeftToRight, 12);
        if (glyph != null) row.Add(_glyph = UiKit.Text(glyph, Theme.Fonts.Body(flat ? 13 : 18, bold: true), Theme.Current.OnAccent));
        var col = UiKit.Stack(gap: S(4));
        if (title != null) col.Add(UiKit.Text(title, Theme.Fonts.Body(14, bold: true), Theme.Current.OnAccent));
        col.Add(UiKit.Text(text, Theme.Fonts.Body(flat ? 12 : 13, bold: flat), Theme.Current.OnAccent));
        row.Add(col);
        row.Location = new Point(Padding.Left, Padding.Top);
        Controls.Add(row);
        Body = col;
        _row = row;
    }

    /// <summary>Kolom teks, supaya pemanggil bisa menambah tautan di bawahnya.</summary>
    private readonly FlowLayoutPanel _row;
    private readonly Label? _glyph;

    public FlowLayoutPanel Body { get; }

    /// <summary>Lebar tetap: teks dibungkus mengikuti lebar (dikurangi ikon bila ada).</summary>
    public InfoBanner WithWidth(int width)
    {
        AutoSize = false;
        Width = width;
        int inner = width - Padding.Horizontal - (_glyph != null ? _glyph.PreferredWidth + 12 : 0);
        foreach (Control c in Body.Controls)
            if (c is Label l) l.MaximumSize = new Size(Math.Max(S(80), inner), 0);
        Height = _row.GetPreferredSize(Size.Empty).Height + Padding.Vertical;
        return this;
    }
}

/// <summary>Kartu kosong Figma ("Yah, bukunya nggak ketemu").</summary>
public class EmptyStateCard : BrutalPanel
{
    public EmptyStateCard(string judul, string helper, string? tombol = null, Action? aksi = null, string glyph = "")
    {
        Fill = Theme.Current.Lavender;
        ContentPadding = new Padding(S(24));
        Height = S(tombol != null ? 260 : 200) + Shadow;

        var col = UiKit.Stack(gap: S(12));
        var icon = UiKit.Text(glyph, Theme.Fonts.Icon(30), Theme.Current.OnAccent);
        icon.UseCompatibleTextRendering = false;
        col.Add(icon);
        col.Add(UiKit.Text(judul, Theme.Fonts.Display(22), Theme.Current.OnAccent, S(520)));
        col.Add(UiKit.Text(helper, Theme.Fonts.Body(13), Theme.Current.OnAccent, S(520)));
        if (tombol != null && aksi != null)
        {
            var b = new BrutalButton { Text = tombol, Variant = BrutalVariant.White }.FitText();
            b.Click += (_, _) => aksi();
            col.Add(b, S(16));
        }
        foreach (Control c in col.Controls) c.Anchor = AnchorStyles.Top;
        Controls.Add(col);
        Resize += (_, _) => col.Location = new Point(Math.Max(Padding.Left, (CardRect.Width.ToInt() - col.Width) / 2), Padding.Top);
    }
}

/// <summary>Toast Figma ("Yeay, berhasil dipinjam!") di pojok kanan atas host; hilang setelah 5 detik atau ✕.</summary>
public static class ToastCard
{
    public static void Show(Control host, string judul, string detail, Color fill)
    {
        foreach (var old in host.Controls.OfType<BrutalPanel>().Where(c => c.Tag as string == "toast").ToList())
        {
            host.Controls.Remove(old);
            old.Dispose();
        }

        int width = S(380);
        var card = new BrutalPanel { Fill = fill, Tag = "toast", Width = width, ContentPadding = new Padding(S(20), S(16), S(40), S(16)) };
        var col = UiKit.Stack(gap: S(8));
        col.Add(UiKit.Text(judul, Theme.Fonts.Display(19), Theme.Current.OnAccent, width - S(80)));
        col.Add(UiKit.Text(detail, Theme.Fonts.Body(12), Theme.Current.OnAccent, width - S(80)));
        col.Location = new Point(card.Padding.Left, card.Padding.Top);
        card.Controls.Add(col);
        var close = UiKit.Link("✕", () => { host.Controls.Remove(card); card.Dispose(); }, Theme.Fonts.Body(16, bold: true), Theme.Current.OnAccent);
        close.AccessibleName = "Tutup notifikasi";
        card.Controls.Add(close);
        card.Height = col.GetPreferredSize(new Size(width - S(80), 0)).Height + card.Padding.Vertical;
        close.Location = new Point(width - Theme.Metrics.Shadow - S(32), S(12));

        host.Controls.Add(card);
        UiKit.Solidkan(card);
        card.Location = new Point(host.ClientSize.Width - width - S(24), S(24));
        card.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        card.BringToFront();

        var timer = new System.Windows.Forms.Timer { Interval = 5000 };
        timer.Tick += (_, _) =>
        {
            timer.Dispose();
            if (!card.IsDisposed) { host.Controls.Remove(card); card.Dispose(); }
        };
        timer.Start();
    }
}

internal static class FloatExt
{
    public static int ToInt(this float f) => (int)Math.Round(f);
}
