using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Pinjamanku siswa (Figma 48:590).</summary>
public sealed class PinjamankuView : AppView
{
    private enum Tab { Aktif, Riwayat, Terlambat }
    private Tab _tab = Tab.Aktif;

    public override string Judul => "Pinjamanku";
    public override string Subjudul => "Baca santai, tanggal kembali jangan sampai kelewat.";

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var profil = Ctx.Profil;
        var hari = Ctx.HariIni;
        var semua = svc.PinjamanSiswa(profil).ToList();
        var aktif = semua.Where(Peminjaman.SedangDipinjam).ToList();
        var riwayat = semua.Where(t => !Peminjaman.SedangDipinjam(t)).ToList();
        var telat = aktif.Where(t => Peminjaman.HariTerlambat(t, hari) > 0).ToList();

        // Kartu identitas
        var id = new BrutalPanel { Fill = p.Lavender, Width = width, Height = S(72), ContentPadding = new Padding(S(18), S(12), S(18), S(12)) };
        var ic = UiKit.Text("", Theme.Fonts.Icon(20), p.OnAccent);
        ic.UseCompatibleTextRendering = false;
        ic.Location = new Point(S(18), S(22));
        id.Controls.Add(ic);
        var chip = new BrutalButton
        {
            Text = $"{riwayat.Count} buku sudah kembali ✦", Variant = BrutalVariant.White, Flat = true,
            ButtonHeight = S(34), Radius = S(17), Font = Theme.Fonts.Body(12, bold: true), TabStop = false,
        }.FitText();
        chip.Location = new Point(width - Theme.Metrics.Shadow - S(18) - chip.Width, S(16));
        id.Controls.Add(chip);
        int teksW = chip.Left - S(12) - S(54);
        var nm = UiKit.Line(profil.NamaLengkap, Theme.Fonts.Body(15, bold: true), p.OnAccent, teksW);
        nm.Location = new Point(S(54), S(12));
        id.Controls.Add(nm);
        var det = UiKit.Line($"{profil.Kelas} · NIS {profil.Nis} · Anggota aktif", Theme.Fonts.Body(12), p.OnAccent, teksW);
        det.Location = new Point(S(54), S(36));
        id.Controls.Add(det);
        col.Add(id);

        if (telat.Count > 0)
        {
            var t = telat.OrderByDescending(x => Peminjaman.HariTerlambat(x, hari)).First();
            string batas = Peminjaman.BatasKembali(t) is DateTime d ? UiKit.FormatTanggal(d) : "-";
            col.Add(new InfoBanner($"{t.JudulBuku} · batas kembali {batas}", p.Yellow, "⏰",
                $"Duh, udah telat {Peminjaman.HariTerlambat(t, hari)} hari nih. Yuk balikin sebelum dendanya nambah 💸").WithWidth(width), S(20));
        }

        // Tab
        var tabs = UiKit.Stack(FlowDirection.LeftToRight, S(10));
        tabs.Add(TabChip($"Sedang dipinjam ({aktif.Count})", Tab.Aktif));
        tabs.Add(TabChip($"Riwayat ({riwayat.Count})", Tab.Riwayat));
        tabs.Add(TabChip($"Terlambat ({telat.Count})", Tab.Terlambat, BrutalVariant.Yellow));
        col.Add(tabs, S(20));

        if (_tab == Tab.Riwayat)
        {
            col.Add(SectionHeader("Riwayat pinjaman", width));
            col.Add(Tabel(riwayat, width, $"Menampilkan {riwayat.Count} buku yang sudah dikembalikan."), S(14));
        }
        else
        {
            var daftar = _tab == Tab.Terlambat ? telat : aktif;
            col.Add(SectionHeader(_tab == Tab.Terlambat ? "Perlu dibalikin" : "Masih bareng kamu", width));
            if (daftar.Count == 0)
            {
                col.Add(new EmptyStateCard(_tab == Tab.Terlambat ? "Aman, nggak ada yang telat ✦" : "Belum ada yang kamu pinjam",
                    "Cari buku di katalog, ambil di rak, lalu mampir ke meja petugas.", "Jelajahi katalog", () => Ctx.Navigate("KATALOG"), "") { Width = width }, S(14));
            }
            else
            {
                int cw = Kolom(width, 2);
                for (int i = 0; i < daftar.Count; i += 2)
                {
                    var row = Row(20);
                    foreach (var t in daftar.Skip(i).Take(2)) row.Add(KartuPinjaman(t, cw, hari));
                    col.Add(row, S(14));
                }
            }

            if (_tab == Tab.Aktif)
            {
                col.Add(SectionHeader("Riwayat terbaru", width, riwayat.Count > 0 ? $"Lihat {riwayat.Count} catatan ↗" : null,
                    () => { _tab = Tab.Riwayat; Rebuild(); }));
                col.Add(Tabel(riwayat.Take(3).ToList(), width,
                    $"Menampilkan {Math.Min(3, riwayat.Count)} dari {riwayat.Count} buku yang sudah dikembalikan. Semua catatan tersimpan setelah petugas mengonfirmasi."), S(14));
            }
        }

        col.Add(new InfoBanner("Bawa buku dan kartu siswa. Status di sini akan ikut diperbarui setelah pengembalian dicatat.",
            p.Mint, "↩", "Mau balikin? Langsung ke meja petugas.").WithWidth(width));
    }

    private Control TabChip(string text, Tab tab, BrutalVariant idle = BrutalVariant.White)
    {
        var b = new BrutalButton
        {
            Text = text, Variant = _tab == tab ? BrutalVariant.Ink : idle, Flat = true,
            ButtonHeight = S(36), Radius = S(18), Font = Theme.Fonts.Body(12, bold: true),
        }.FitText();
        b.Click += (_, _) => { _tab = tab; Rebuild(); };
        return b;
    }

    private Control KartuPinjaman(Transaksi t, int width, DateTime hari)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var buku = svc.DaftarBuku.FirstOrDefault(b => b.KodeBuku == t.KodeBuku) ?? new Buku(t.KodeBuku, t.JudulBuku, "", "", false, "", "");
        int inner = width - S(32) - Theme.Metrics.Shadow;
        int lewat = Peminjaman.HariTerlambat(t, hari);
        string batas = Peminjaman.BatasKembali(t) is DateTime d ? UiKit.FormatTanggal(d) : "-";
        string pinjam = Peminjaman.TanggalPinjam(t) is DateTime dp ? UiKit.FormatTanggal(dp) : t.TanggalPinjam;

        var footer = UiKit.Stack(gap: S(10));
        var tglRow = new Panel { Width = inner, Height = S(20), BackColor = Color.Transparent };
        tglRow.Controls.Add(UiKit.Text("Tanggal pinjam", Theme.Fonts.Body(12), p.Muted));
        var tp = UiKit.Text(pinjam, Theme.Fonts.Body(12, bold: true), p.Ink);
        tp.Location = new Point(inner - tp.PreferredWidth, 0);
        tglRow.Controls.Add(tp);
        footer.Add(tglRow);

        var box = new BrutalPanel { Fill = lewat > 0 ? p.Yellow : p.Mint, Shadow = 0, Radius = S(14), Width = inner, ContentPadding = new Padding(S(14), S(10), S(14), S(12)) };
        var bcol = UiKit.Stack(gap: S(4));
        bcol.Add(UiKit.Text("BATAS KEMBALI", Theme.Fonts.Body(11, bold: true), p.OnAccent));
        bcol.Add(UiKit.Text(batas, Theme.Fonts.Display(24), p.OnAccent));
        bcol.Add(UiKit.Text(lewat > 0 ? $"Sudah lewat {lewat} hari. Yuk, balikin hari ini." : $"Masih {Peminjaman.SisaHari(t, hari)} hari lagi. Selamat lanjut baca!",
            Theme.Fonts.Body(12), p.OnAccent));
        bcol.Location = new Point(box.Padding.Left, box.Padding.Top);
        box.Controls.Add(bcol);
        box.Height = bcol.GetPreferredSize(Size.Empty).Height + box.Padding.Vertical;
        footer.Add(box);
        footer.Add(UiKit.Text("Lokasi pengembalian: meja petugas perpustakaan.", Theme.Fonts.Body(11), p.Muted));
        var lihat = new BrutalButton { Text = "Lihat detail buku", Glyph = "↗", Variant = BrutalVariant.White, Width = inner };
        lihat.Height = lihat.ButtonHeight + Theme.Metrics.Shadow;
        lihat.Click += (_, _) => Ctx.Navigate("DETAIL", buku);
        footer.Add(lihat, S(6));
        footer.Width = inner;

        return new BookRow(buku, StatusSticker.DariTransaksi(t, hari),
            new[] { (buku.Penulis, LineStyle.Muted), ($"{t.KodeBuku} · {t.IdTransaksi}", LineStyle.Small) }, width, footer);
    }

    private BrutalTable Tabel(List<Transaksi> list, int width, string footer)
    {
        var hari = Ctx.HariIni;
        var table = new BrutalTable { Width = width, Footer = footer };
        table.SetColumns(("Buku / Transaksi", 3), ("Dipinjam", 1.4f), ("Batas kembali", 1.4f), ("Dikembalikan", 1.4f), ("Status", 1.6f));
        table.SetRows(list.Select(t =>
        {
            var buku = Ctx.Service.DaftarBuku.FirstOrDefault(b => b.KodeBuku == t.KodeBuku);
            string Tgl(DateTime? d, string raw) => d is DateTime x ? UiKit.FormatTanggalPendek(x) : raw;
            DateTime? kembali = DateTime.TryParse(t.TanggalKembali, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var k) ? k : null;
            return new Control[]
            {
                BrutalTable.Cell(t.JudulBuku, $"{buku?.Penulis ?? "-"} · {t.IdTransaksi}"),
                BrutalTable.Cell(Tgl(Peminjaman.TanggalPinjam(t), t.TanggalPinjam), bold: false),
                BrutalTable.Cell(Tgl(Peminjaman.BatasKembali(t), "-"), bold: false),
                BrutalTable.Cell(Tgl(kembali, "-"), t.KondisiKembali.Length > 0 ? $"Kondisi {t.KondisiKembali.ToLowerInvariant()}" : null),
                new StatusSticker(StatusSticker.DariTransaksi(t, hari)),
            };
        }));
        return table;
    }
}
