using static PerpustakaanPelitaBangsa.Theme;
namespace PerpustakaanPelitaBangsa.Controls;

public enum BrutalVariant { Blue, Yellow, Mint, White, Ink, Pink, Lavender }

/// <summary>
/// Tombol Figma: min tinggi 48, padding 18×12, radius 16, bayangan 4×4.
/// Ditekan: geser 3 px, bayangan 1×1. Bisa diklik dengan Enter/Spasi saat fokus.
/// </summary>
public class BrutalButton : Control, IButtonControl
{
    private bool _pressed;
    private BrutalVariant _variant = BrutalVariant.Blue;

    public BrutalButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                 | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = Theme.Fonts.Body(14, bold: true);
        Height = S(48) + Theme.Metrics.Shadow;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
    }

    /// <summary>Tanpa ini UI Automation melaporkan kontrol custom sebagai Pane, bukan Button (AccessibleRole saja tidak cukup).</summary>
    protected override AccessibleObject CreateAccessibilityInstance() => new AksesTombol(this);

    private sealed class AksesTombol(BrutalButton owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.PushButton;
        public override string DefaultAction => "Tekan";
        public override void DoDefaultAction() => owner.PerformClick();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        AccessibleName = Text; // nama untuk screen reader; glyph dekoratif (↗ ✓) tidak ikut dibacakan
        Invalidate();
    }

    public BrutalVariant Variant { get => _variant; set { _variant = value; Invalidate(); } }
    /// <summary>Simbol di kanan teks, mis. "↗" atau "✓".</summary>
    public string? Glyph { get; set; }
    public int Radius { get; set; } = Theme.Metrics.RadiusNav;
    public int ButtonHeight { get; set; } = S(48);
    public DialogResult DialogResult { get; set; }
    /// <summary>Tanpa bayangan (tombol kecil di dalam input).</summary>
    public bool Flat { get; set; }

    public void NotifyDefault(bool value) { }
    public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

    private string Label => string.IsNullOrEmpty(Glyph) ? Text : $"{Text}  {Glyph}";

    public override Size GetPreferredSize(Size proposedSize)
    {
        var s = BrutalDraw.Measure(Label, Font);
        return new Size((int)Math.Ceiling(s.Width) + S(40) + Theme.Metrics.Shadow, ButtonHeight + Theme.Metrics.Shadow);
    }

    /// <summary>Atur lebar mengikuti teks.</summary>
    public BrutalButton FitText()
    {
        Size = GetPreferredSize(Size.Empty);
        return this;
    }

    /// <summary>
    /// Warna tombol nonaktif: isi dipudarkan ke latar, teks memakai Ink atau Page (mana yang lebih kontras),
    /// supaya tetap terbaca (≥ 4,5:1) walau jelas tidak aktif.
    /// </summary>
    internal static (Color fill, Color text) WarnaNonaktif(Color fill, Color latar, Palette p)
    {
        for (double t = 0.35; ; t -= 0.05) // pudarkan lebih jauh sampai teksnya terbaca
        {
            var pudar = UiKit.Campur(fill, latar, Math.Max(0, t));
            var teks = UiKit.Kontras(p.Ink, pudar) >= UiKit.Kontras(p.Page, pudar) ? p.Ink : p.Page;
            if (t <= 0 || UiKit.Kontras(teks, pudar) >= 4.5) return (pudar, teks);
        }
    }

    internal (Color fill, Color text) Colors()
    {
        var p = Theme.Current;
        return _variant switch
        {
            BrutalVariant.Blue => (p.Blue, p.OnBlue),
            BrutalVariant.Yellow => (p.Yellow, p.OnAccent),
            BrutalVariant.Mint => (p.Mint, p.OnAccent),
            BrutalVariant.Pink => (p.Pink, p.OnAccent),
            BrutalVariant.Lavender => (p.Lavender, p.OnAccent),
            BrutalVariant.Ink => (p.Ink, p.Page),
            _ => (p.Surface, p.Ink),
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        BrutalDraw.Prepare(g);
        int s = Theme.Metrics.Shadow;
        int off = _pressed ? Theme.Metrics.PressOffset : 0;
        int shadow = Flat ? 0 : _pressed ? Theme.Metrics.ShadowPressed : s;
        if (Flat) off = _pressed ? S(1) : 0;
        var (fill, text) = Colors();
        if (!Enabled)
        {
            (fill, text) = WarnaNonaktif(fill, UiKit.LatarEfektif(Parent), Theme.Current);
            shadow = 0;
        }
        var rect = new RectangleF(off, off, Width - s - S(1), Height - s - S(1));
        BrutalDraw.Card(g, rect, fill, Radius, shadow);
        BrutalDraw.Text(g, Label, Font, text, rect, StringAlignment.Center, StringAlignment.Center);
        if (Focused && ShowFocusCues)
        {
            var fr = RectangleF.Inflate(rect, -S(5), -S(5));
            using var pen = new Pen(text, S(2)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
            using var path = BrutalDraw.Rounded(fr, Math.Max(S(2), Radius - S(5)));
            g.DrawPath(pen, path);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Focus(); Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _pressed = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) { PerformClick(); e.Handled = true; }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (DialogResult != DialogResult.None && FindForm() is Form f) f.DialogResult = DialogResult;
    }
}
