using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;

namespace PerpustakaanPelitaBangsa.Forms;

/// <summary>Basis dialog bergaya Figma: latar krem, judul besar, isi bertumpuk, tombol di bawah.</summary>
public abstract class BrutalDialog : Form
{
    protected readonly FlowLayoutPanel Isi;
    protected readonly int LebarIsi;
    private Control? _error;

    protected BrutalDialog(string judul, string subjudul, int lebar = 560)
    {
        var p = Theme.Current;
        Text = judul;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = p.Page;
        AutoScroll = true;
        LebarIsi = S(lebar);
        ClientSize = new Size(LebarIsi + S(56), S(600));

        Isi = UiKit.Stack(gap: S(12));
        Isi.Location = new Point(S(28), S(24));
        Isi.Add(UiKit.Text(judul, Theme.Fonts.Display(28), p.Ink, LebarIsi));
        if (subjudul.Length > 0) Isi.Add(UiKit.Text(subjudul, Theme.Fonts.Body(13), p.Muted, LebarIsi), S(2));
        Controls.Add(Isi);
    }

    protected Label Label(string text) => UiKit.Text(text, Theme.Fonts.Body(12, bold: true), Theme.Current.Ink);

    protected void TampilkanError(string pesan)
    {
        HapusError();
        _error = new InfoBanner(pesan, Theme.Current.Pink, "!", flat: true).WithWidth(LebarIsi);
        Isi.Add(_error, S(12));
        Isi.Controls.SetChildIndex(_error, Isi.Controls.Count - 2);
        PasUkuran();
    }

    protected void HapusError()
    {
        if (_error == null) return;
        Isi.Controls.Remove(_error);
        _error.Dispose();
        _error = null;
    }

    /// <summary>Tombol simpan + batal di baris terakhir.</summary>
    protected BrutalButton Tombol(string simpan, BrutalVariant variant = BrutalVariant.Blue, string glyph = "✓")
    {
        var row = UiKit.Stack(FlowDirection.LeftToRight, S(14));
        var ok = new BrutalButton { Text = simpan, Glyph = glyph, Variant = variant }.FitText();
        var batal = new BrutalButton { Text = "Batal", Variant = BrutalVariant.White, DialogResult = DialogResult.Cancel }.FitText();
        batal.Click += (_, _) => Close();
        row.Add(ok);
        row.Add(batal);
        Isi.Add(row, S(22));
        CancelButton = batal;
        return ok;
    }

    protected void PasUkuran()
    {
        int h = Isi.GetPreferredSize(Size.Empty).Height + S(56);
        var area = Screen.FromControl(this).WorkingArea;
        ClientSize = new Size(LebarIsi + S(56), Math.Min(h, area.Height - S(80)));
        UiKit.Solidkan(this);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        PasUkuran();
    }
}
