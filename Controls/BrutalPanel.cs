namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>
/// Kartu Figma: isi warna, garis 2 px, sudut membulat, bayangan keras 4×4.
/// Hoverable: saat disorot kartu naik 4 px, bayangan jadi 8×8, dan isi bisa berganti (HoverFill).
/// Ruang bayangan disisakan di kanan-bawah lewat Padding, jadi anak kontrol tidak tertutup.
/// </summary>
public class BrutalPanel : Panel
{
    private Color? _fill;
    private Padding _content = new(16);
    private bool _hover;
    private int _shadow = Theme.Metrics.Shadow;

    public BrutalPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Margin = new Padding(0);
        ApplyPadding();
    }

    public Color Fill { get => _fill ?? Theme.Current.Surface; set { _fill = value; Invalidate(); } }
    public Color? HoverFill { get; set; }
    public int Radius { get; set; } = Theme.Metrics.RadiusCard;
    public bool Border { get; set; } = true;
    public bool Hoverable { get; set; }

    public int Shadow
    {
        get => _shadow;
        set { _shadow = value; ApplyPadding(); Invalidate(); }
    }

    /// <summary>Jarak isi dari tepi kartu (tanpa ruang bayangan).</summary>
    public Padding ContentPadding
    {
        get => _content;
        set { _content = value; ApplyPadding(); }
    }

    private int Reserve => Hoverable ? Theme.Metrics.ShadowHover : _shadow;
    private int Lift => Hoverable && _hover ? Theme.Metrics.HoverLift : 0;
    private int TopReserve => Hoverable ? Theme.Metrics.HoverLift : 0;

    private void ApplyPadding()
    {
        Padding = new Padding(_content.Left, _content.Top + TopReserve - Lift,
            _content.Right + Reserve, _content.Bottom + Reserve + Lift);
    }

    /// <summary>Kotak kartu (tanpa bayangan) dalam koordinat kontrol.</summary>
    protected RectangleF CardRect =>
        new(0, TopReserve - Lift, Width - Reserve - Cut, Height - Reserve - TopReserve - Cut);

    // Tanpa bayangan, garis 2 px di tepi kanan/bawah terpotong kalau kotak hanya 1 px lebih kecil dari kontrol.
    private int Cut => Reserve == 0 ? 2 : 1;

    protected override void OnPaint(PaintEventArgs e)
    {
        BrutalDraw.Prepare(e.Graphics);
        int shadow = Hoverable && _hover ? Theme.Metrics.ShadowHover : _shadow;
        var fill = _hover && HoverFill is Color hf ? hf : Fill;
        BrutalDraw.Card(e.Graphics, CardRect, fill, Radius, shadow, Border);
        base.OnPaint(e);
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        Hook(e.Control!);
    }

    private void Hook(Control c)
    {
        c.MouseEnter += (_, _) => CekHover();
        c.MouseLeave += (_, _) => CekHover();
        c.ControlAdded += (_, a) => Hook(a.Control!);
        foreach (Control child in c.Controls) Hook(child);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); CekHover(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); CekHover(); }

    private void CekHover()
    {
        if (!Hoverable || IsDisposed) return;
        bool now = ClientRectangle.Contains(PointToClient(Cursor.Position));
        if (now == _hover) return;
        var lama = FillSaatIni;
        _hover = now;
        SuspendLayout();
        ApplyPadding();
        ResumeLayout(true);
        if (FillSaatIni != lama) UiKit.GantiLatar(this, lama, FillSaatIni);
        Invalidate(true);
    }

    /// <summary>Warna isi yang sedang tampil (memperhitungkan hover).</summary>
    public Color FillSaatIni => _hover && HoverFill is Color hf ? hf : Fill;
}
