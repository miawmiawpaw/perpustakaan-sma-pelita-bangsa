using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>
/// Layar login (tidak ada di Figma; diturunkan dari komponennya): kartu dua sisi di atas latar krem.
/// Kiri hero biru, kanan form dengan tab peran Siswa/Petugas. Login tetap fail-closed lewat database.
/// </summary>
public sealed class LoginView : UserControl
{
    private readonly PerpustakaanService _service;
    private readonly BrutalPanel _card;
    private BrutalTextBox _user = null!, _pass = null!;
    private BrutalButton _tabSiswa = null!, _tabPetugas = null!;
    private Control? _error;
    private FlowLayoutPanel _form = null!;
    private string _role = "siswa";

    public event Action<ProfilPengguna>? LoginBerhasil;

    public LoginView(PerpustakaanService service, string peranAwal = "siswa")
    {
        _service = service;
        _role = peranAwal == "admin" ? "admin" : "siswa";
        BackColor = Theme.Current.Page;
        DoubleBuffered = true;
        _card = new BrutalPanel { Radius = S(28), Width = S(980), Height = S(580), ContentPadding = new Padding(0) };
        Controls.Add(_card);
        BangunHero();
        BangunForm();
        Resize += (_, _) => Tengah();
    }

    private void Tengah()
    {
        int w = Math.Min(S(980), ClientSize.Width - S(48));
        if (_card.Width != w) { _card.Width = w; BangunUlang(); }
        _card.Location = new Point(Math.Max(S(24), (ClientSize.Width - _card.Width) / 2), Math.Max(S(24), (ClientSize.Height - _card.Height) / 2));
    }

    private void BangunUlang()
    {
        string u = _user.Text, role = _role; // _user selalu terisi: BangunForm dipanggil di konstruktor
        foreach (Control c in _card.Controls.Cast<Control>().ToList()) c.Dispose();
        BangunHero();
        BangunForm();
        _user.Text = u;
        PilihPeran(role);
    }

    private int HeroWidth => (int)(_card.Width * 0.44);

    private static Bitmap? _stiker;
    /// <summary>Stiker hero (assets/login-stiker.png, latar transparan); null kalau berkasnya tidak ada.</summary>
    private static Bitmap? Stiker
    {
        get
        {
            if (_stiker != null) return _stiker;
            var path = Path.Combine(AppContext.BaseDirectory, "assets", "login-stiker.png");
            if (!File.Exists(path)) return null;
            using var ms = new MemoryStream(File.ReadAllBytes(path)); // salinan, supaya berkas tidak terkunci
            using var asli = new Bitmap(ms);
            return _stiker = new Bitmap(asli);
        }
    }

    private void BangunHero()
    {
        var p = Theme.Current;
        var hero = new BrutalPanel
        {
            Fill = p.Blue, Radius = S(22), Shadow = 0,
            Location = new Point(S(14), S(14)), Size = new Size(HeroWidth, _card.Height - S(28) - Theme.Metrics.Shadow),
            ContentPadding = new Padding(S(28)),
        };
        var col = UiKit.Stack(gap: S(14));
        var brand = UiKit.Stack(FlowDirection.LeftToRight, 10);
        var mark = new BrutalPanel { Fill = p.Yellow, Radius = S(12), Shadow = 0, Size = new Size(S(44), S(48)), ContentPadding = new Padding(Theme.Metrics.Border) };
        string ikon = ""; var warna = p.OnAccent;
        // digambar langsung, bukan Label: Label bersolid menutup garis tepi kotak
        mark.Paint += (_, e) => TextRenderer.DrawText(e.Graphics, ikon, Theme.Fonts.Icon(24), new Rectangle(0, 0, mark.Width, mark.Height), warna, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        brand.Add(mark);
        brand.Add(UiKit.Text("pelita\npustaka.", Theme.Fonts.Display(22), p.OnBlue));
        col.Add(brand);
        col.Add(UiKit.Text("CERITA BARU NUNGGUIN KAMU ✦", Theme.Fonts.Body(11, bold: true), p.OnBlue), S(34)); // kuning di atas biru hanya 4,0:1
        col.Add(UiKit.Text("Halo! Siap cari\nbacaan hari ini?", Theme.Fonts.Display(34), p.OnBlue, hero.Width - S(60)));
        col.Add(UiKit.Text("Masuk pakai akun sekolah. Cari buku sendiri,\nlalu petugas yang catat peminjamannya.", Theme.Fonts.Body(13), p.OnBlue, hero.Width - S(60)));
        col.Location = new Point(S(28), S(28));
        hero.Controls.Add(col);

        var stiker = Stiker;
        if (stiker != null)
        {
            // di kanan-bawah hero, selebar ruang yang tersisa di bawah teks (rasio gambar dijaga)
            int ruangT = hero.Height - col.Bottom - S(16) - S(28), ruangL = hero.Width - 2 * S(20);
            int sw = Math.Min(ruangL, (int)(ruangT * stiker.Width / (double)stiker.Height)), sh = sw * stiker.Height / stiker.Width;
            if (sw >= S(120))
            {
                var gambar = new Panel { Size = new Size(sw, sh), BackColor = p.Blue, Location = new Point(hero.Width - S(20) - sw, hero.Height - S(28) - sh), AccessibleName = "Ilustrasi stiker pencarian buku", TabStop = false };
                gambar.Paint += (_, e) => { e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; e.Graphics.DrawImage(stiker, 0, 0, gambar.Width, gambar.Height); };
                hero.Controls.Add(gambar);
            }
        }
        _card.Controls.Add(hero);
    }

    private void BangunForm()
    {
        var p = Theme.Current;
        int x = S(14) + HeroWidth + S(40);
        int w = _card.Width - x - S(44) - Theme.Metrics.Shadow;
        _form = UiKit.Stack(gap: S(10));
        _form.Location = new Point(x, S(52));
        _form.Add(UiKit.Text("Masuk dulu, yuk.", Theme.Fonts.Display(30), p.Ink));
        _form.Add(UiKit.Text("Pilih peran, lalu isi username dan password.", Theme.Fonts.Body(13), p.Muted), S(4));

        var tabs = UiKit.Stack(FlowDirection.LeftToRight, 12);
        _tabSiswa = new BrutalButton { Text = "Siswa", ButtonHeight = S(40), Radius = S(20) }.FitText();
        _tabPetugas = new BrutalButton { Text = "Petugas", ButtonHeight = S(40), Radius = S(20) }.FitText();
        _tabSiswa.Click += (_, _) => PilihPeran("siswa");
        _tabPetugas.Click += (_, _) => PilihPeran("admin");
        tabs.Add(_tabSiswa);
        tabs.Add(_tabPetugas);
        _form.Add(tabs, S(22));

        _form.Add(UiKit.Text("Username", Theme.Fonts.Body(12, bold: true), p.Ink), S(22));
        _user = new BrutalTextBox("NIS atau username", "") { Width = w };
        _user.Inner.AccessibleName = "Username atau NIS";
        _form.Add(_user, S(6));
        _form.Add(UiKit.Text("Password", Theme.Fonts.Body(12, bold: true), p.Ink), S(14));
        _pass = new BrutalTextBox("Password", "") { Width = w, UseSystemPasswordChar = true };
        _form.Add(_pass, S(6));
        _user.Submitted += (_, _) => _pass.Inner.Focus();
        _pass.Submitted += (_, _) => Masuk();

        var btn = new BrutalButton { Text = "Masuk", Glyph = "↗", Width = w + Theme.Metrics.Shadow };
        btn.Height = btn.ButtonHeight + Theme.Metrics.Shadow;
        btn.Click += (_, _) => Masuk();
        _form.Add(btn, S(22));

#if MANDIRI
        string status = "Mode mandiri: tanpa SQL Server, data disimpan di berkas lokal.";
#else
        string status = _service.DatabaseAktif ? "Database SQL Server terhubung." : "Database belum terhubung, login belum bisa dipakai.";
#endif
        _form.Add(UiKit.Text(status, Theme.Fonts.Body(11), p.Muted, w), S(14));
#if MANDIRI
        if (_service.AkunDemoAktif)
            _form.Add(new InfoBanner("Akun demo (admin/admin, siswa/siswa) masih aktif. Cocok untuk demo, jangan dipakai untuk data sungguhan.",
                p.Yellow, "!", flat: true).WithWidth(w), S(8));
#endif
        _card.Controls.Add(_form);
        PilihPeran(_role);
        UiKit.Solidkan(this);
    }

    private void PilihPeran(string role)
    {
        _role = role;
        _tabSiswa.Variant = role == "siswa" ? BrutalVariant.Ink : BrutalVariant.White;
        _tabPetugas.Variant = role == "admin" ? BrutalVariant.Ink : BrutalVariant.White;
    }

    private void TampilkanError(string pesan)
    {
        if (_error != null) { _form.Controls.Remove(_error); _error.Dispose(); }
        _error = new InfoBanner(pesan, Theme.Current.Pink, "!", flat: true).WithWidth(_user.Width);
        _form.Add(_error, S(14));
    }

    private void Masuk()
    {
        string u = _user.Text.Trim(), pw = _pass.Text;
        if (u.Length == 0 || pw.Length == 0)
        {
            TampilkanError("Username dan password wajib diisi.");
            return;
        }
        var auth = DatabaseHelper.Autentikasi(u, pw, _role);
        if (!auth.Sukses || auth.Profil is null)
        {
            TampilkanError(auth.Pesan);
            _pass.Text = "";
            _pass.Inner.Focus();
            return;
        }
        LoginBerhasil?.Invoke(auth.Profil);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Tengah();
        _user.Inner.Focus();
    }
}
