using static PerpustakaanPelitaBangsa.Theme;
namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>
/// Grafik batang sirkulasi bergaya Figma: batang bergaris 2 px dengan bayangan keras.
/// Data diisi lewat SetData (label + nilai), bukan angka tetap.
/// </summary>
public class DasborBarChart : Control
{
    private string[] _labels = Array.Empty<string>();
    private int[] _values = Array.Empty<int>();

    public DasborBarChart()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    public void SetData(IReadOnlyList<string> labels, IReadOnlyList<int> values)
    {
        _labels = labels.ToArray();
        _values = values.ToArray();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        BrutalDraw.Prepare(g);
        var p = Theme.Current;
        int n = _labels.Length;
        if (n == 0)
        {
            using var f0 = Theme.Fonts.Body(13);
            BrutalDraw.Text(g, "Belum ada data.", f0, p.Muted, ClientRectangle, StringAlignment.Center, StringAlignment.Center);
            return;
        }

        float bottom = Height - S(28), top = S(24);
        int max = Math.Max(1, _values.Max());
        float slot = (Width - S(16f)) / n;
        float barW = Math.Min(S(48f), slot * 0.55f);
        using var fVal = Theme.Fonts.Body(12, bold: true);
        using var fLbl = Theme.Fonts.Body(11);
        using (var pen = new Pen(p.Divider, 1)) g.DrawLine(pen, S(8), bottom, Width - S(8), bottom);

        for (int i = 0; i < n; i++)
        {
            float x = S(8f) + i * slot + (slot - barW) / 2;
            float h = Math.Max(S(4f), (bottom - top) * _values[i] / max);
            var bar = new RectangleF(x, bottom - h, barW, h - S(1));
            var fill = i == n - 1 ? p.Blue : i % 2 == 0 ? p.Mint : p.Lavender;
            BrutalDraw.Card(g, bar, fill, S(6), S(3));
            BrutalDraw.Text(g, _values[i].ToString(), fVal, p.Ink, new RectangleF(x - S(10), bar.Y - S(20), barW + S(20), S(18)), StringAlignment.Center);
            BrutalDraw.Text(g, _labels[i], fLbl, p.Muted, new RectangleF(x - S(16), bottom + S(6), barW + S(32), S(18)), StringAlignment.Center);
        }
    }
}
