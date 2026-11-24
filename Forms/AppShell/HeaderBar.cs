using static PerpustakaanPelitaBangsa.Theme;
using System.Globalization;
using PerpustakaanPelitaBangsa.Controls;

namespace PerpustakaanPelitaBangsa.Forms.AppShell;

/// <summary>
/// Header workspace Figma: breadcrumb "PERPUSTAKAAN / RUANG …", tanggal, tombol mode (matahari/bulan),
/// avatar inisial, lalu judul besar dan subjudul layar.
/// </summary>
public sealed class HeaderBar : Panel
{
    public event Action? ToggleThemeRequested;

    public HeaderBar(string ruang, string nama, string judul, string subjudul, int width)
    {
        var p = Theme.Current;
        BackColor = Color.Transparent;
        Width = width;
        Margin = new Padding(0);

        var crumb = UiKit.Text($"PERPUSTAKAAN / {ruang}", Theme.Fonts.Body(11, bold: true), p.Ink);
        crumb.Location = new Point(0, S(14));
        Controls.Add(crumb);

        var avatar = new Avatar(UiKit.Inisial(nama)) { Location = new Point(width - S(44), 0) };
        avatar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(avatar);

        var toggle = new BrutalButton
        {
            Text = Theme.IsDark ? "" : "",
            Font = Theme.Fonts.Icon(18),
            Variant = Theme.IsDark ? BrutalVariant.Lavender : BrutalVariant.White,
            Radius = S(12),
            ButtonHeight = S(40),
            Flat = true,
            Size = new Size(S(44), S(44)),
            AccessibleName = Theme.IsDark ? "Ganti ke mode terang" : "Ganti ke mode gelap",
        };
        toggle.Location = new Point(avatar.Left - S(16) - S(40), 0);
        toggle.Click += (_, _) => ToggleThemeRequested?.Invoke();
        Controls.Add(toggle);

        var date = UiKit.Text(DateTime.Today.ToString("dddd, d MMMM yyyy", CultureInfo.GetCultureInfo("id-ID")),
            Theme.Fonts.Body(12), p.Muted);
        date.Location = new Point(toggle.Left - S(14) - date.PreferredWidth, S(14));
        Controls.Add(date);

        var title = UiKit.Text(judul, Theme.Fonts.Display(40), p.Ink, width);
        title.Location = new Point(-S(2), S(64));
        Controls.Add(title);
        int y = title.Bottom + S(4);
        if (!string.IsNullOrEmpty(subjudul))
        {
            var sub = UiKit.Text(subjudul, Theme.Fonts.Body(14), p.Muted, width);
            sub.Location = new Point(0, y + S(4));
            Controls.Add(sub);
            y = sub.Bottom;
        }
        Height = y + S(4);
    }

    private sealed class Avatar : Control
    {
        public Avatar(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = text;
            Size = new Size(S(42), S(42));
            AccessibleName = $"Akun {text}";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            BrutalDraw.Prepare(g);
            var r = new RectangleF(S(1), S(1), Width - S(3), Height - S(3));
            using (var b = new SolidBrush(Theme.Current.Pink)) g.FillEllipse(b, r);
            using (var pen = new Pen(Theme.Current.Border, S(2))) g.DrawEllipse(pen, r);
            using var f = Theme.Fonts.Body(13, bold: true);
            BrutalDraw.Text(g, Text, f, Theme.Current.OnAccent, r, StringAlignment.Center, StringAlignment.Center);
        }
    }
}
