using static PerpustakaanPelitaBangsa.Theme;
namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>
/// Input Figma: kotak putih bergaris 2 px dan berbayangan, ikon di kiri, chip aksi opsional di kanan
/// (mis. "Cari buku ↵"). Enter atau klik chip memicu Submitted.
/// </summary>
public class BrutalTextBox : BrutalPanel
{
    private readonly TextBox _box;
    private readonly Label? _icon;
    private readonly BrutalButton? _action;

    public event EventHandler? Submitted;

    public BrutalTextBox(string placeholder, string? leadingGlyph = "", string? actionText = null, int height = 52)
    {
        Radius = Theme.Metrics.RadiusNav;
        Fill = Theme.Current.Surface;
        Height = height + Shadow;
        ContentPadding = new Padding(S(16), 0, S(10), 0);

        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            PlaceholderText = placeholder,
            AccessibleName = placeholder, // pemanggil dengan label terlihat menimpanya lewat Inner.AccessibleName
            Font = Theme.Fonts.Body(14),
            BackColor = Theme.Current.Surface,
            ForeColor = Theme.Current.Ink,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };
        _box.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Submitted?.Invoke(this, EventArgs.Empty); }
        };
        _box.TextChanged += (_, _) => OnTextChanged(EventArgs.Empty);
        Controls.Add(_box);

        if (leadingGlyph != null)
        {
            _icon = UiKit.Text(leadingGlyph, Theme.Fonts.Icon(18), Theme.Current.Ink);
            _icon.UseCompatibleTextRendering = false;
            Controls.Add(_icon);
        }

        if (actionText != null)
        {
            _action = new BrutalButton
            {
                Text = actionText,
                Variant = BrutalVariant.Yellow,
                ButtonHeight = S(32),
                Radius = S(16),
                Font = Theme.Fonts.Body(12, bold: true),
            };
            _action.Flat = true;
            _action.FitText();
            _action.Click += (_, _) => Submitted?.Invoke(this, EventArgs.Empty);
            Controls.Add(_action);
        }
    }

    /// <summary>Sama seperti menekan Enter.</summary>
    public void Submit() => Submitted?.Invoke(this, EventArgs.Empty);

    public TextBox Inner => _box;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text { get => _box.Text; set => _box.Text = value ?? ""; }
    public bool UseSystemPasswordChar { get => _box.UseSystemPasswordChar; set => _box.UseSystemPasswordChar = value; }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_box is null) return; // dipanggil base ctor sebelum field terisi
        var r = CardRect;
        int left = Padding.Left;
        if (_icon != null)
        {
            _icon.Location = new Point(left, (int)(r.Y + (r.Height - _icon.Height) / 2));
            left = _icon.Right + S(10);
        }
        int right = (int)r.Right - S(10);
        if (_action != null)
        {
            _action.Location = new Point(right - _action.Width, (int)(r.Y + (r.Height - _action.Height) / 2) + S(1));
            right = _action.Left - S(10);
        }
        _box.SetBounds(left, (int)(r.Y + (r.Height - _box.Height) / 2), Math.Max(20, right - left), _box.Height);
    }

    protected override void OnClick(EventArgs e) { base.OnClick(e); _box.Focus(); }
}
