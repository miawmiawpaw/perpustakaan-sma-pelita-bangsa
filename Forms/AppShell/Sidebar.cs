using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Forms.AppShell;

/// <summary>
/// Sidebar melayang Figma (48:1135): brand, nama sekolah, navigasi per peran (polimorfisme AmbilMenu),
/// kartu "Buku baru, perspektif baru.", dan blok akun di bawah. Kartu catatan disembunyikan bila tinggi tidak cukup.
/// </summary>
public sealed class Sidebar : BrutalPanel
{
    private readonly List<NavItem> _nav = new();
    private readonly Control _brand, _school, _note, _account;
    private readonly FlowLayoutPanel _navStack;

    public event Action<string>? NavigateRequested;
    public event Action? LogoutRequested;

    public Sidebar(Pengguna user, ProfilPengguna profil)
    {
        var p = Theme.Current;
        Radius = Theme.Metrics.RadiusSidebar;
        Width = Theme.Metrics.SidebarWidth + Shadow;
        ContentPadding = new Padding(Theme.Metrics.Padding);
        int inner = Theme.Metrics.SidebarWidth - Theme.Metrics.Padding * 2;

        // Brand
        var brand = UiKit.Stack(FlowDirection.LeftToRight, 10);
        var mark = new BrutalPanel { Fill = p.Yellow, Radius = S(12), Shadow = 0, Size = new Size(S(44), S(48)), ContentPadding = new Padding(Theme.Metrics.Border) };
        string ikon = ""; var warna = p.OnAccent;
        // digambar langsung, bukan Label: Label bersolid menutup garis tepi kotak
        mark.Paint += (_, e) => TextRenderer.DrawText(e.Graphics, ikon, Theme.Fonts.Icon(24), new Rectangle(0, 0, mark.Width, mark.Height), warna, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        brand.Add(mark);
        brand.Add(UiKit.Text("pelita\npustaka.", Theme.Fonts.Display(22), p.Ink));
        _brand = brand;

        _school = UiKit.Text("SMA PELITA BANGSA", Theme.Fonts.Body(11, bold: true), p.Muted);

        // Navigasi dari polimorfisme Pengguna.AmbilMenu()
        _navStack = UiKit.Stack(gap: S(12));
        foreach (var item in user.AmbilMenu())
        {
            var n = new NavItem(item) { Width = inner + Theme.Metrics.Shadow };
            n.Selected += key => NavigateRequested?.Invoke(key);
            _nav.Add(n);
            _navStack.Add(n, S(8));
        }

        // Kartu catatan perpustakaan
        var note = new BrutalPanel { Fill = p.Lavender, Radius = S(20), Shadow = 0, Width = inner, ContentPadding = new Padding(S(16)) };
        var noteCol = UiKit.Stack(gap: S(10));
        noteCol.Add(UiKit.Text("✦", Theme.Fonts.Body(26), p.OnAccent));
        noteCol.Add(UiKit.Text("Buku baru,\nperspektif baru.", Theme.Fonts.Display(19), p.OnAccent));
        noteCol.Add(UiKit.Text("Buka Senin–Jumat\n07.00–15.30 WIB", Theme.Fonts.Body(12), p.OnAccent));
        noteCol.Location = new Point(S(16), S(14));
        note.Controls.Add(noteCol);
        note.Height = noteCol.GetPreferredSize(Size.Empty).Height + S(32);
        _note = note;

        // Blok akun
        var acc = UiKit.Stack(gap: S(10));
        acc.Add(UiKit.Text($"MASUK SEBAGAI {user.LabelPeran}", Theme.Fonts.Body(11), p.Muted));
        acc.Add(UiKit.Line(user.NamaLengkap, Theme.Fonts.Body(14, bold: true), p.Ink, inner));
        string detail = user is Siswa s ? $"{s.Kelas} · NIS {s.Nis}" : "Pustakawan";
        acc.Add(UiKit.Line(detail, Theme.Fonts.Body(12), p.Muted, inner));
        var logout = UiKit.Link("Keluar akun ↗", () => LogoutRequested?.Invoke(), Theme.Fonts.Body(12), p.Muted);
        logout.AccessibleName = "Keluar akun";
        acc.Add(logout);
        _account = acc;

        Controls.AddRange(new[] { _brand, _school, _navStack, _note, _account });
    }

    public void SetActive(string key)
    {
        foreach (var n in _nav) n.Active = n.Item.Key == key;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_account == null) return;
        int x = Padding.Left, y = Padding.Top;
        _brand.Location = new Point(x, y);
        y = _brand.Bottom + S(20);
        _school.Location = new Point(x, y);
        y = _school.Bottom + S(20);
        _navStack.Location = new Point(x - S(2), y - S(8));
        y = _navStack.Bottom + S(20);

        int accH = _account.GetPreferredSize(Size.Empty).Height;
        int accY = (int)CardRect.Bottom - Theme.Metrics.Padding - accH;
        _account.Location = new Point(x, Math.Max(y, accY));
        _note.Location = new Point(x, y);
        _note.Visible = _note.Bottom + S(24) <= _account.Top;
    }
}
