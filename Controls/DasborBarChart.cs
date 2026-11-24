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

        float bottom = Height - 28, top = 24;
        int max = Math.Max(1, _values.Max());
        float slot = (Width - 16f) / n;
        float barW = Math.Min(48, slot * 0.55f);
        using var fVal = Theme.Fonts.Body(12, bold: true);
        using var fLbl = Theme.Fonts.Body(11);
        using (var pen = new Pen(p.Divider, 1)) g.DrawLine(pen, 8, bottom, Width - 8, bottom);

        for (int i = 0; i < n; i++)
        {
            float x = 8 + i * slot + (slot - barW) / 2;
            float h = Math.Max(4, (bottom - top) * _values[i] / max);
            var bar = new RectangleF(x, bottom - h, barW, h - 1);
            var fill = i == n - 1 ? p.Blue : i % 2 == 0 ? p.Mint : p.Lavender;
            BrutalDraw.Card(g, bar, fill, 6, 3);
            BrutalDraw.Text(g, _values[i].ToString(), fVal, p.Ink, new RectangleF(x - 10, bar.Y - 20, barW + 20, 18), StringAlignment.Center);
            BrutalDraw.Text(g, _labels[i], fLbl, p.Muted, new RectangleF(x - 16, bottom + 6, barW + 32, 18), StringAlignment.Center);
        }
    }
}
