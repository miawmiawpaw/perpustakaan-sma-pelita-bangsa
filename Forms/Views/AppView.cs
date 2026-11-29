using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;

namespace PerpustakaanPelitaBangsa.Forms.Views;

public interface IAppView
{
    string Judul { get; }
    string Subjudul { get; }
    void Tampilkan(AppSession ctx, object? arg);
}

/// <summary>
/// Basis layar: membangun isinya untuk lebar tertentu, dan membangun ulang saat lebar workspace berubah.
/// </summary>
public abstract class AppView : UserControl, IAppView
{
    private int _builtWidth = -1;
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 150 };

    protected AppSession Ctx { get; private set; } = null!;
    protected object? Arg { get; private set; }

    protected AppView()
    {
        BackColor = Color.Transparent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = new Padding(0);
        DoubleBuffered = true;
        _debounce.Tick += (_, _) => { _debounce.Stop(); Rebuild(); };
    }

    public abstract string Judul { get; }
    public virtual string Subjudul => "";

    public void Tampilkan(AppSession ctx, object? arg)
    {
        Ctx = ctx;
        Arg = arg;
        Rebuild();
    }

    /// <summary>Lebar yang diminta shell (lebar workspace dikurangi margin).</summary>
    public int TargetWidth { get; set; } = S(900);

    public void SetTargetWidth(int width)
    {
        TargetWidth = width;
        if (Ctx != null && Math.Abs(width - _builtWidth) > S(24))
        {
            _debounce.Stop();
            _debounce.Start();
        }
    }

    public void Rebuild()
    {
        if (Ctx == null) return;
        using var tahan = new TahanGambar(this);
        SuspendLayout();
        foreach (Control c in Controls.Cast<Control>().ToList()) { Controls.Remove(c); c.Dispose(); }
        var col = UiKit.Stack(gap: S(28));
        Bangun(col, TargetWidth);
        Controls.Add(col);
        _builtWidth = TargetWidth;
        UiKit.Solidkan(this);
        ResumeLayout(true);
    }

    /// <summary>Isi layar ditambahkan ke <paramref name="col"/> (tumpukan vertikal, jarak 28 px).</summary>
    protected abstract void Bangun(FlowLayoutPanel col, int width);

    /// <summary>Judul bagian + tautan kanan opsional ("Lagi kamu baca" ... "Lihat semua ↗").</summary>
    protected static Control SectionHeader(string judul, int width, string? link = null, Action? onLink = null)
    {
        var row = new Panel { Width = width, Height = S(34), BackColor = Color.Transparent, Margin = new Padding(0) };
        var l = UiKit.Text(judul, Theme.Fonts.Display(22), Theme.Current.Ink);
        row.Controls.Add(l);
        if (link != null && onLink != null)
        {
            var a = UiKit.Link(link, onLink);
            row.Controls.Add(a);
            a.Location = new Point(width - a.PreferredWidth - S(4), S(10));
        }
        return row;
    }

    /// <summary>Baris kontrol berdampingan dengan lebar sama dan jarak <paramref name="gap"/>.</summary>
    protected static FlowLayoutPanel Row(int gap = 20) => UiKit.Stack(FlowDirection.LeftToRight, S(gap));

    protected static int Kolom(int width, int n, int gap = 20) => (width - S(gap) * (n - 1)) / n;

    protected override void Dispose(bool disposing)
    {
        if (disposing) _debounce.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Sementara untuk menu yang layarnya belum dibangun.</summary>
public sealed class PlaceholderView : AppView
{
    private readonly string _judul;
    public PlaceholderView(string judul) => _judul = judul;
    public override string Judul => _judul;
    public override string Subjudul => "Layar ini sedang disiapkan.";

    protected override void Bangun(FlowLayoutPanel col, int width) =>
        col.Add(new EmptyStateCard("Segera hadir", "Layar ini dibangun di langkah berikutnya.") { Width = width });
}
