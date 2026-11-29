using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;
using PerpustakaanPelitaBangsa.Forms.Views;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms;

/// <summary>
/// Shell aplikasi: login, lalu sidebar melayang + workspace (header, layar, footer) sesuai Figma.
/// Menu tiap peran diambil dari Pengguna.AmbilMenu() (polimorfisme Siswa/Pustakawan).
/// </summary>
public sealed class MainForm : Form
{
    private readonly PerpustakaanService _service;
    private readonly System.Windows.Forms.Timer _resizeDebounce = new() { Interval = 120 };
    private AppSession? _session;
    private Sidebar? _sidebar;
    private Panel? _workspace;
    private FlowLayoutPanel? _page;
    private AppView? _view;
    private string _key = "";
    private object? _arg;
    private readonly Pengaturan _pengaturan = Pengaturan.Muat();

    private void SimpanPengaturan()
    {
        _pengaturan.Gelap = Theme.IsDark;
        _pengaturan.Maksimal = WindowState == FormWindowState.Maximized;
        var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; // ukuran normal, bukan ukuran saat maksimal/minimal
        (_pengaturan.X, _pengaturan.Y, _pengaturan.Lebar, _pengaturan.Tinggi) = (b.X, b.Y, b.Width, b.Height);
        _pengaturan.Simpan();
    }

    public MainForm()
    {
        Text = "Pelita Pustaka · SMA Pelita Bangsa";
        MinimumSize = new Size(Theme.Metrics.MinWindowWidth, Theme.Metrics.MinWindowHeight);
        Size = new Size(S(1366), S(860));
        StartPosition = FormStartPosition.CenterScreen;
        if (_pengaturan.Bingkai(MinimumSize) is Rectangle r) { StartPosition = FormStartPosition.Manual; Bounds = r; }
        WindowState = _pengaturan.Maksimal ? FormWindowState.Maximized : FormWindowState.Normal;
        if (_pengaturan.Gelap != Theme.IsDark) Theme.Toggle();
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        KeyPreview = true;
        FormClosing += (_, _) => SimpanPengaturan();

        _service = new PerpustakaanService();
        _resizeDebounce.Tick += (_, _) => { _resizeDebounce.Stop(); PasangLebar(); };
        Resize += (_, _) => { AturShell(); _resizeDebounce.Stop(); _resizeDebounce.Start(); };
        TampilkanLogin();
#if DEBUG
        Shown += (_, _) => AutoLoginDebug();
#endif
    }

#if DEBUG
    /// <summary>
    /// Hanya build Debug, untuk screenshot otomatis: PERPUSTAKAAN_AUTOLOGIN="user:password:role",
    /// PERPUSTAKAAN_VIEW="KATALOG" (opsional), PERPUSTAKAAN_DARK=1 (opsional). Tetap lewat Autentikasi database.
    /// </summary>
    private void AutoLoginDebug()
    {
        if (Environment.GetEnvironmentVariable("PERPUSTAKAAN_DARK") == "1" && !Theme.IsDark) Theme.Toggle();
        var cred = Environment.GetEnvironmentVariable("PERPUSTAKAAN_AUTOLOGIN")?.Split(':');
        if (cred is not { Length: 3 }) { if (Theme.IsDark) TampilkanLogin(); return; }
        var auth = DatabaseHelper.Autentikasi(cred[0], cred[1], cred[2]);
        if (!auth.Sukses || auth.Profil is null) return;
        Masuk(auth.Profil);
        if (Environment.GetEnvironmentVariable("PERPUSTAKAAN_VIEW") is string v && v.Length > 0)
        {
            var parts = v.Split('=');
            object? arg = parts.Length > 1 ? _service.DaftarBuku.FirstOrDefault(b => b.KodeBuku == parts[1]) : null;
            Navigate(parts[0], arg);
        }
        if (int.TryParse(Environment.GetEnvironmentVariable("PERPUSTAKAAN_SCROLL"), out int scroll) && _workspace != null)
        {
            var ws = _workspace;
            var t = new System.Windows.Forms.Timer { Interval = 700 };
            t.Tick += (_, _) => { t.Dispose(); ws.AutoScrollPosition = new Point(0, scroll); };
            t.Start();
        }
        if (Environment.GetEnvironmentVariable("PERPUSTAKAAN_PROBE") is string probe && probe.Length > 0)
        {
            var t = new System.Windows.Forms.Timer { Interval = 1500 };
            t.Tick += (_, _) => { t.Dispose(); ProbeRepaint(probe); Close(); };
            t.Start();
        }
    }

    /// <summary>Debug: hitung kontrol dan jumlah repaint saat scroll dan pindah halaman.</summary>
    private void ProbeRepaint(string file)
    {
        static IEnumerable<Control> Semua(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Semua(x)));
        var lines = new List<string>();
        int paints = 0;
        void Hook(Control root) { foreach (var c in Semua(root).Append(root)) c.Paint += (_, _) => paints++; }

        var all = Semua(this).ToList();
        lines.Add($"kontrol total={all.Count} transparan={all.Count(c => c.BackColor == Color.Transparent)} " +
                  $"label={all.Count(c => c is Label)} flowpanel={all.Count(c => c is FlowLayoutPanel)}");

        Hook(this);
        var ws = _workspace!;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 1; i <= 10; i++)
        {
            ws.AutoScrollPosition = new Point(0, i * 60);
            Refresh();
        }
        lines.Add($"scroll 10 langkah: repaint={paints} ({paints / 10} per langkah) waktu={sw.ElapsedMilliseconds} ms");

        paints = 0;
        sw.Restart();
        Navigate(_key == "KATALOG" ? "BERANDA" : "KATALOG");
        Hook(this);
        Refresh();
        long navMs = sw.ElapsedMilliseconds;
        Application.DoEvents();
        System.Threading.Thread.Sleep(400);
        Application.DoEvents();
        var all2 = Semua(this).ToList();
        lines.Add($"pindah halaman: waktu bangun+gambar={navMs} ms, repaint setelah hook={paints}, kontrol baru={all2.Count}");
        File.WriteAllLines(file, lines);
    }
#endif

    // ---------- Login / logout ----------

    private void TampilkanLogin()
    {
        SuspendLayout();
        BersihkanForm();
        BackColor = Theme.Current.Page;
        var login = new LoginView(_service, _pengaturan.Peran) { Dock = DockStyle.Fill };
        login.LoginBerhasil += Masuk;
        Controls.Add(login);
        ResumeLayout(true);
    }

    private void Masuk(ProfilPengguna profil)
    {
        _pengaturan.Peran = profil.Role; // tab peran yang sama terpilih di login berikutnya
        Pengguna user = profil.IsSiswa
            ? new Siswa(profil.Username, profil.NamaLengkap, profil.Nis, profil.Kelas, _service.DaftarBuku, _service.DaftarTransaksi)
            : new Pustakawan(profil.Username, profil.NamaLengkap, _service.DaftarBuku, _service.DaftarTransaksi);
        _session = new AppSession(_service, user, profil, Navigate, Keluar, this);
        BangunShell();
        Navigate(user.AmbilMenu()[0].Key);
    }

    private void Keluar()
    {
        _session = null;
        _key = "";
        _arg = null;
        TampilkanLogin();
    }

    private void BersihkanForm()
    {
        foreach (Control c in Controls.Cast<Control>().ToList()) { Controls.Remove(c); c.Dispose(); }
        _sidebar = null;
        _workspace = null;
        _page = null;
        _view = null;
    }

    // ---------- Shell ----------

    private void BangunShell(bool sembunyi = false)
    {
        if (_session == null) return;
        SuspendLayout();
        BersihkanForm();
        BackColor = Theme.Current.Page;

        _sidebar = new Sidebar(_session.User, _session.Profil);
        _sidebar.NavigateRequested += key => Navigate(key);
        _sidebar.LogoutRequested += Keluar;

        _workspace = new WorkspacePanel { AutoScroll = true, BackColor = Theme.Current.Page };
        _page = UiKit.Stack(gap: S(28));
        _page.Location = new Point(0, Theme.Metrics.Gap);
        _page.Padding = new Padding(0, 0, 0, Theme.Metrics.Gap);
        _workspace.Controls.Add(_page);

        Controls.Add(_workspace);
        Controls.Add(_sidebar);
        // Urutan Tab: menu dulu, lalu konten. Juga mencegah fokus awal (saat jendela aktif) jatuh ke input
        // di konten, yang membuat workspace menggulir ke bawah.
        _sidebar.TabIndex = 0;
        _workspace.TabIndex = 1;
        if (sembunyi) _sidebar.Visible = _workspace.Visible = false; // dimunculkan sekaligus setelah semuanya siap
        AturShell();
        ResumeLayout(true);
    }

    private int LebarKonten =>
        _workspace == null ? 900 : Math.Max(600, _workspace.ClientSize.Width - Theme.Metrics.Gap - SystemInformation.VerticalScrollBarWidth);

    private void AturShell()
    {
        if (_sidebar == null || _workspace == null) return;
        int gap = Theme.Metrics.Gap;
        _sidebar.Location = new Point(gap, gap);
        _sidebar.Height = ClientSize.Height - gap * 2 + Theme.Metrics.Shadow;
        int left = gap + Theme.Metrics.SidebarWidth + gap;
        _workspace.SetBounds(left, 0, Math.Max(200, ClientSize.Width - left), ClientSize.Height);
    }

    /// <summary>Header dan footer dibangun ulang untuk lebar baru; layar ikut membangun ulang bila perlu.</summary>
    private void PasangLebar()
    {
        if (_page == null || _view == null || _session == null) return;
        _page.SuspendLayout();
        foreach (Control c in _page.Controls.Cast<Control>().Where(c => c != _view).ToList()) { _page.Controls.Remove(c); c.Dispose(); }
        int w = LebarKonten;
        var header = new HeaderBar(_session.IsPetugas ? "RUANG PETUGAS" : "RUANG SISWA", _session.User.NamaLengkap, _view.Judul, _view.Subjudul, w);
        header.ToggleThemeRequested += GantiMode;
        _page.Controls.Add(header);
        _page.Controls.SetChildIndex(header, 0);
        _view.Margin = new Padding(0, S(28), 0, 0);
        var footer = Footer(w);
        footer.Margin = new Padding(0, S(36), 0, 0);
        _page.Controls.Add(footer);
        _page.ResumeLayout(true);
        UiKit.Solidkan(this);
        _view.SetTargetWidth(w);
    }

    private static Control Footer(int width)
    {
        var p = Theme.Current;
        var row = new Panel { Width = width, Height = S(24), BackColor = Color.Transparent };
        row.Controls.Add(UiKit.Text("Pelita Pustaka · SMA Pelita Bangsa", Theme.Fonts.Body(11), p.Muted));
        var help = UiKit.Text("Butuh bantuan? Tanya petugas di meja sirkulasi.", Theme.Fonts.Body(11), p.Muted);
        help.Location = new Point(width - help.PreferredWidth - S(4), 0);
        row.Controls.Add(help);
        return row;
    }

    // ---------- Navigasi ----------

    private AppView BuatView(string key) => key switch
    {
        "BERANDA" => new BerandaView(),
        "KATALOG" => new KatalogView
        {
            TambahBuku = _session!.IsPetugas ? () => AksiBuku.Tambah(_session, this, () => Navigate("KATALOG")) : null,
        },
        "DETAIL" => new DetailBukuView
        {
            AksiPetugas = _session!.IsPetugas ? b => AksiBuku.Tombol(_session, this, b) : null,
        },
        "SIRKULASI" => new SirkulasiView(),
        "SISWA" => new SiswaView(),
        "LAPORAN" => new LaporanView(),
        "PINJAMANKU" => new PinjamankuView(),
        "PROFIL" => new ProfilView(),
        _ => new PlaceholderView(_session!.User.AmbilMenu().FirstOrDefault(m => m.Key == key)?.Label ?? "Detail buku"),
    };

    /// <summary>Layar sebelum Detail dibuka, beserta posisi scroll-nya, untuk tombol Kembali / Esc.</summary>
    private (string Key, object? Arg, Point Scroll)? _asal;

    private void Navigate(string key, object? arg = null)
    {
        if (_session == null || _page == null || _workspace == null) return;
        var scroll = Point.Empty;
        if (key == AppSession.KunciKembali)
        {
            (key, arg, scroll) = _asal ?? ("KATALOG", null, Point.Empty);
            _asal = null;
        }
        else if (key == "DETAIL" && _key != "DETAIL")
        {
            // Arg Katalog (kata dari Beranda) tidak dibawa: filter Katalog sudah tersimpan di sesi, dan arg akan mereset-nya.
            _asal = (_key, _key == "KATALOG" ? null : _arg, new Point(-_workspace.AutoScrollPosition.X, -_workspace.AutoScrollPosition.Y));
        }
        _key = key;
        Profil.Layar = key;
        _arg = arg;
        _sidebar?.SetActive(key == "DETAIL" ? _asal?.Key ?? "KATALOG" : key);

        // Tahan gambar workspace selama halaman dibangun, lalu tampilkan sekaligus (tidak tersusun bagian demi bagian).
        using (new TahanGambar(_workspace))
        {
            _page.SuspendLayout();
            foreach (Control c in _page.Controls.Cast<Control>().ToList()) { _page.Controls.Remove(c); c.Dispose(); }
            _view = BuatView(key);
            _view.TargetWidth = LebarKonten;
            _view.Tampilkan(_session, arg);
            _page.Controls.Add(_view);
            _page.ResumeLayout(true);
            PasangLebar();
        }
        _workspace.AutoScrollPosition = scroll;
        // Lepas fokus awal supaya placeholder pencarian tetap terlihat. Kontrol yang mendapat fokus otomatis
        // membuat panel menggulir ke arahnya, jadi posisi scroll dipasang lagi setelahnya.
        var ws = _workspace;
        void PasangScroll() { ActiveControl = null; ws.AutoScrollPosition = scroll; }
        if (IsHandleCreated) BeginInvoke(PasangScroll); else PasangScroll();
    }

    /// <summary>Esc atau Alt+← di Detail = kembali ke layar asal.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_key == "DETAIL" && keyData is Keys.Escape or (Keys.Alt | Keys.Left))
        {
            Navigate(AppSession.KunciKembali);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void GantiMode()
    {
        // Bangun dalam keadaan tersembunyi lalu tampilkan sekaligus, supaya tidak terlihat bagian terang dan gelap bercampur.
        Theme.Toggle();
        BangunShell(sembunyi: true);
        Navigate(_key, _arg);
        if (_sidebar != null && _workspace != null) _sidebar.Visible = _workspace.Visible = true;
        Invalidate(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _resizeDebounce.Dispose(); Profil.Tulis(); }
        base.Dispose(disposing);
    }
}
