using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>
/// Detail buku (Figma 48:762). Siswa: tombol "Pinjam buku ini" hanya menampilkan pesan ke meja petugas.
/// Petugas: aksi tambahan (Pinjamkan, Ubah, Hapus) diisi lewat AksiPetugas.
/// </summary>
public sealed class DetailBukuView : AppView
{
    private Buku Buku => Arg as Buku ?? throw new InvalidOperationException("Detail buku butuh data buku.");

    public override string Judul => "Kenalan sama bukunya.";
    public override string Subjudul => Arg is Buku b ? $"Katalog / {b.Kategori} / {b.Judul}" : "";

    /// <summary>Petugas: membangun baris tombol aksi untuk buku ini (Task 8). Null = mode siswa.</summary>
    public Func<Buku, Control>? AksiPetugas { get; set; }

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var b = Buku;
        var hari = Ctx.HariIni;

        var kembali = UiKit.Link("← Kembali", Ctx.Kembali);
        kembali.AccessibleDescription = "Esc atau Alt+Panah kiri";
        col.Add(kembali);

        int leftW = Math.Max(S(260), (int)(width * 0.3));
        int rightW = width - leftW - S(28);
        var body = Row(28);

        // Kiri: sampul + kartu rak
        var left = UiKit.Stack(gap: S(20));
        var coverCard = new BrutalPanel { Fill = p.Lavender, Width = leftW, Height = S(320), ContentPadding = new Padding(S(20)) };
        var tag = new InfoBanner(b.Kategori.ToUpperInvariant(), p.Yellow, "✦", flat: false) { Location = new Point(S(16), S(14)) };
        coverCard.Controls.Add(tag);
        var cover = new CoverBox(b, new Size(S(170), S(236)));
        cover.Location = new Point((leftW - Theme.Metrics.Shadow - cover.Width) / 2, S(66));
        coverCard.Controls.Add(cover);
        tag.BringToFront();
        left.Add(coverCard);

        var rakKey = Services.PerpustakaanService.RakDari(b);
        var rakCard = new InfoBanner("Catat kode raknya, biar nggak bolak-balik nyari.", p.Yellow, null,
            $"Petualangan dimulai\ndari rak {rakKey}.").WithWidth(leftW); // baris eksplisit: kode rak (F-01) jangan terpotong di tanda hubung
        left.Add(rakCard);
        body.Add(left);

        // Kanan: info buku
        var right = UiKit.Stack(gap: S(12));
        var chips = UiKit.Stack(FlowDirection.LeftToRight, S(10));
        chips.Add(Pill(b.Kategori, p.Lavender));
        if (!string.IsNullOrEmpty(b.Tahun)) chips.Add(Pill(b.Tahun, p.Surface));
        chips.Add(UiKit.Text($"ID buku {b.KodeBuku}", Theme.Fonts.Body(11), p.Muted));
        right.Add(chips);
        right.Add(UiKit.Text(b.Judul, Theme.Fonts.Display(44), p.Ink, rightW), S(14));
        right.Add(UiKit.Text(b.Penulis, Theme.Fonts.Body(18), p.Ink));
        right.Add(UiKit.Text($"Terbit {b.Tahun} · Kategori {b.Kategori}", Theme.Fonts.Body(12), p.Muted), S(4));

        right.Add(StatusPanel(b, rightW, hari), S(18));

        var aksi = AksiPetugas?.Invoke(b);
        if (aksi != null) right.Add(aksi, S(16));
        body.Add(right);
        col.Add(body);

        // Eksemplar
        col.Add(SectionHeader("Cek eksemplarnya", width));
        var eks = new BrutalPanel { Width = width, ContentPadding = new Padding(S(18)) };
        int inner = width - eks.Padding.Horizontal;
        var ecol = UiKit.Stack(gap: S(14));
        ecol.Add(UiKit.Text($"Semua eksemplar ada di lokasi {b.LokasiRak} saat tersedia.", Theme.Fonts.Body(12), p.Ink));
        var boxes = UiKit.Stack(FlowDirection.LeftToRight, S(18));
        int bw = (inner - S(18)) / 2;
        boxes.Add(new InfoBanner(b.Tersedia ? b.KodeBuku : "—", p.Mint, "✓", $"{(b.Tersedia ? 1 : 0)} siap dibawa pulang").WithWidth(bw));
        boxes.Add(new InfoBanner(b.Tersedia ? "—" : b.KodeBuku, p.Pink, "◷", $"{(b.Tersedia ? 0 : 1)} lagi dipinjam").WithWidth(bw));
        ecol.Add(boxes);
        ecol.Location = new Point(eks.Padding.Left, eks.Padding.Top);
        eks.Controls.Add(ecol);
        eks.Height = ecol.GetPreferredSize(Size.Empty).Height + eks.Padding.Vertical;
        col.Add(eks, S(14));

        col.Add(new InfoBanner("Setelah dikonfirmasi petugas, buku dan tanggal kembali langsung muncul di Pinjamanku. Nggak perlu nyimpen kertas lagi.",
            p.Yellow, "↗", "Ketemu bukunya, catatan ikut rapi.").WithWidth(width));
    }

    private static Control Pill(string text, Color fill)
    {
        var b = new BrutalButton
        {
            Text = text,
            Variant = fill == Theme.Current.Lavender ? BrutalVariant.Lavender : BrutalVariant.White,
            ButtonHeight = S(32), Radius = S(16), Flat = true, Enabled = true, TabStop = false,
            Font = Theme.Fonts.Body(12, bold: true), Cursor = Cursors.Default,
        }.FitText();
        return b;
    }

    private Control StatusPanel(Buku b, int width, DateTime hari)
    {
        var p = Theme.Current;
        var panel = new BrutalPanel { Fill = b.Tersedia ? p.Mint : p.Pink, Width = width, ContentPadding = new Padding(S(18)) };
        int inner = width - panel.Padding.Horizontal;
        var col = UiKit.Stack(gap: S(8));

        var top = new Panel { Width = inner, Height = S(36), BackColor = Color.Transparent };
        top.Controls.Add(new StatusSticker(StatusSticker.DariBuku(b)));
        var count = UiKit.Text($"{(b.Tersedia ? 1 : 0)} dari 1 tersedia", Theme.Fonts.Body(12, bold: true), p.OnAccent);
        count.Location = new Point(inner - count.PreferredWidth, S(8));
        top.Controls.Add(count);
        col.Add(top);

        col.Add(UiKit.Text("LOKASI PASTINYA 📍", Theme.Fonts.Body(11, bold: true), p.OnAccent), S(8));
        col.Add(UiKit.Text(b.LokasiRak, Theme.Fonts.Display(30), p.OnAccent));
        var seg = b.LokasiRak.Split('·', StringSplitOptions.TrimEntries);
        if (seg.Length == 3)
            col.Add(UiKit.Text($"Rak {seg[0]} · sisi {seg[1]} · nomor urut {seg[2]}", Theme.Fonts.Body(12), p.OnAccent));

        string judulTgl, isiTgl;
        if (b.Tersedia)
        {
            judulTgl = "Kalau dipinjam hari ini";
            isiTgl = $"Kembali {UiKit.FormatTanggal(Peminjaman.BatasKembali(hari))}";
        }
        else
        {
            var aktif = Ctx.Service.DaftarTransaksi.LastOrDefault(t => t.KodeBuku == b.KodeBuku && Peminjaman.SedangDipinjam(t));
            judulTgl = "Lagi dipinjam, perkiraan kembali";
            isiTgl = aktif != null && Peminjaman.BatasKembali(aktif) is DateTime d ? UiKit.FormatTanggal(d) : "-";
        }
        var tgl = new BrutalPanel { Fill = p.Surface, Shadow = 0, Radius = S(12), Width = inner, Height = S(60), ContentPadding = new Padding(S(12), S(8), S(12), S(8)) };
        var ic = UiKit.Text("", Theme.Fonts.Icon(18), p.Ink);
        ic.UseCompatibleTextRendering = false;
        ic.Location = new Point(S(12), S(18));
        tgl.Controls.Add(ic);
        var t1 = UiKit.Text(judulTgl, Theme.Fonts.Body(11), p.Ink);
        t1.Location = new Point(S(42), S(10));
        tgl.Controls.Add(t1);
        var t2 = UiKit.Text(isiTgl, Theme.Fonts.Body(14, bold: true), p.Ink);
        t2.Location = new Point(S(42), S(28));
        tgl.Controls.Add(t2);
        col.Add(tgl, S(12));

        if (!Ctx.IsPetugas)
        {
            var aktif = b.Tersedia ? null : Ctx.Service.DaftarTransaksi.LastOrDefault(t => t.KodeBuku == b.KodeBuku && Peminjaman.SedangDipinjam(t));
            bool milikSendiri = aktif != null && aktif.NisPeminjam.Length > 0 && aktif.NisPeminjam == Ctx.Profil.Nis;
            var pinjam = new BrutalButton
            {
                Text = b.Tersedia ? "Pinjam buku ini" : milikSendiri ? "Lagi kamu pinjam · cek Pinjamanku" : "Lagi dipinjam siswa lain",
                Glyph = b.Tersedia || milikSendiri ? "↗" : null,
                Width = inner + Theme.Metrics.Shadow,
                Enabled = b.Tersedia || milikSendiri,
            };
            pinjam.Height = pinjam.ButtonHeight + Theme.Metrics.Shadow;
            pinjam.Click += (_, _) =>
            {
                if (milikSendiri) { Ctx.Navigate("PINJAMANKU"); return; }
                Ctx.Toast("Silakan ke meja petugas 🙌",
                    $"Ambil \"{b.Judul}\" di rak {b.LokasiRak}, lalu bawa bukunya dan kartu siswa. Petugas yang catat peminjamannya.", p.Yellow);
            };
            col.Add(pinjam, S(12));
            if (!milikSendiri) col.Add(UiKit.Text("Ambil bukunya di rak, lalu tunjukkan kartu siswa ke petugas untuk konfirmasi peminjaman.",
                Theme.Fonts.Body(11), p.OnAccent, inner), S(4));
        }

        col.Location = new Point(panel.Padding.Left, panel.Padding.Top);
        panel.Controls.Add(col);
        panel.Height = col.GetPreferredSize(Size.Empty).Height + panel.Padding.Vertical;
        return panel;
    }
}
