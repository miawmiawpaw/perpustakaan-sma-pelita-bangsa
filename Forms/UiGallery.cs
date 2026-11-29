using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms;

/// <summary>Etalase komponen (bandingkan dengan Figma "Etalase status antarmuka" 48:3). Jalankan dengan --gallery.</summary>
public sealed class UiGallery : Form
{
    private readonly int _scroll;

    public UiGallery(int scroll = 0)
    {
        _scroll = scroll;
        Text = "Pelita Pustaka · UI Gallery";
        MinimumSize = new Size(Theme.Metrics.MinWindowWidth, Theme.Metrics.MinWindowHeight);
        Size = new Size(1280, 860);
        StartPosition = FormStartPosition.CenterScreen;
        Bangun();
        Shown += (_, _) => BeginInvoke(() => { if (Controls[0] is ScrollableControl sc) sc.AutoScrollPosition = new Point(0, _scroll); });
    }

    private void Bangun()
    {
        SuspendLayout();
        foreach (Control c in Controls.Cast<Control>().ToList()) c.Dispose();
        var p = Theme.Current;
        BackColor = p.Page;

        var outer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(28),
            BackColor = p.Page,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };
        Controls.Add(outer);
        FlowLayoutPanel flow = null!;

        void Section(string judul)
        {
            var l = UiKit.Text(judul, Theme.Fonts.Display(22), p.Ink);
            l.Margin = new Padding(0, 20, 0, 8);
            outer.Controls.Add(l);
            flow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = new Padding(0) };
            outer.Controls.Add(flow);
        }

        Section("Kecil-kecil, tetap jelas. ✦");
        var toggle = new BrutalButton { Text = Theme.IsDark ? "Mode terang" : "Mode gelap", Variant = BrutalVariant.Lavender }.FitText();
        toggle.Click += (_, _) => { Theme.Toggle(); Bangun(); };
        flow.Controls.Add(toggle);

        Section("Tombol");
        foreach (var v in Enum.GetValues<BrutalVariant>())
        {
            var b = new BrutalButton { Text = v.ToString(), Glyph = "↗", Variant = v, Margin = new Padding(0, 0, 16, 0) }.FitText();
            flow.Controls.Add(b);
        }
        flow.Controls.Add(new BrutalButton { Text = "Nonaktif", Enabled = false }.FitText());

        Section("Stiker status");
        foreach (var k in Enum.GetValues<StatusKind>())
            flow.Controls.Add(new StatusSticker(k) { Margin = new Padding(0, 0, 12, 0) });

        Section("Input");
        flow.Controls.Add(new BrutalTextBox("Cari buku, penulis, atau vibes yang kamu mau…", actionText: "Cari buku ↵") { Width = 640 });

        Section("Stat tile");
        flow.Controls.Add(new StatTile("02", "Dipinjam", p.Mint) { Width = 300, Margin = new Padding(0, 0, 16, 0) });
        flow.Controls.Add(new StatTile("01", "Terlambat", p.Pink) { Width = 300, Margin = new Padding(0, 0, 16, 0) });
        flow.Controls.Add(new StatTile("12", "Dikembalikan", p.Yellow) { Width = 300 });

        Section("Navigasi");
        var nav = UiKit.Stack(gap: 12);
        nav.Width = 228;
        foreach (var (m, i) in new Siswa("s", "Alya", "1", "X", new(), new()).AmbilMenu().Select((m, i) => (m, i)))
            nav.Add(new NavItem(m) { Width = 190, Active = i == 0 });
        flow.Controls.Add(nav);

        var demo = DemoData.Buat(DateTime.Today);
        Section("Kartu buku (hover: naik 4 px, bayangan 8×8)");
        foreach (var b in demo.Buku.Take(4))
            flow.Controls.Add(new BookCard(b, 236) { Margin = new Padding(0, 0, 20, 0), HoverFill = p.Yellow });

        Section("Kartu buku horizontal + banner");
        var telat = new InfoBanner("Telat 3 hari · yuk, balikin dulu", p.Yellow, null, flat: true);
        flow.Controls.Add(new BookRow(demo.Buku[0], StatusKind.Telat,
            new[] { ("Batas kembali", LineStyle.Muted), ("18 Oktober 2026", LineStyle.Bold) }, 460, telat) { Margin = new Padding(0, 0, 20, 0) });
        flow.Controls.Add(new BookRow(demo.Buku[6], StatusKind.Ready,
            new[] { ("Rinaldi Munir", LineStyle.Muted), ("Rak N-02 · C1 · 003", LineStyle.Small), ("Lihat buku ↗", LineStyle.Link) }, 360));

        Section("Banner, kosong, tabel, grafik");
        flow.Controls.Add(new InfoBanner("Nggak perlu muter-muter. Kode rak ada di tiap buku.", p.Yellow).WithWidth(700));
        flow.Controls.Add(new EmptyStateCard("Yah, bukunya nggak ketemu 😭 Coba kata kunci lain yuk!", "Hasil untuk \"naga di kantin\" · 0 buku",
            "Reset pencarian", () => ToastCard.Show(this, "Yeay, berhasil dipinjam! 🎉", "Bumi · Alya Putri · kembali 28 Oktober 2026", p.Mint)) { Width = 520, Margin = new Padding(0, 0, 20, 0) });
        var table = new BrutalTable { Width = 640, Footer = "4 transaksi terbaru." };
        table.SetColumns(("Buku / Transaksi", 3), ("Dipinjam", 1.5f), ("Status", 2));
        table.SetRows(demo.Transaksi.Take(4).Select(t => new Control[]
        {
            BrutalTable.Cell(t.JudulBuku, $"{t.NamaPeminjam} · {t.IdTransaksi}"),
            BrutalTable.Cell(t.TanggalPinjam, bold: false),
            new StatusSticker(StatusSticker.DariTransaksi(t, DateTime.Today)),
        }));
        flow.Controls.Add(table);
        var chart = new DasborBarChart { Size = new Size(520, 240) };
        chart.SetData(new[] { "Jun", "Jul", "Agu", "Sep", "Okt", "Nov" }, new[] { 4, 7, 5, 9, 6, 7 });
        flow.Controls.Add(chart);
        UiKit.Solidkan(this);
        ResumeLayout(true);
    }
}
