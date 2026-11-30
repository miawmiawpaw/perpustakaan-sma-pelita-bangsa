using System.Globalization;
using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Laporan petugas (tidak ada di Figma): statistik, grafik sirkulasi 6 bulan, dan semua transaksi.</summary>
public sealed class LaporanView : AppView
{
    private string _filter = "Semua";
    private int _halaman;

    public override string Judul => "Laporan";
    public override string Subjudul => "Ringkasan koleksi dan sirkulasi perpustakaan.";

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var hari = Ctx.HariIni;
        var (total, tersedia, dipinjam, terlambat, denda) = svc.AmbilStatistik();

        var stats = Row(20);
        int tw = Kolom(width, 4);
        stats.Add(new StatTile(StatTile.DuaDigit(total), "Total koleksi", p.Lavender) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(dipinjam), "Sedang dipinjam", p.Pink) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(terlambat), "Terlambat", p.Yellow) { Width = tw });
        stats.Add(new StatTile($"Rp {denda:N0}", "Total denda", p.Mint) { Width = tw });
        col.Add(stats);

        // Grafik 6 bulan terakhir (jumlah peminjaman per bulan)
        var id = CultureInfo.GetCultureInfo("id-ID");
        var bulan = Enumerable.Range(0, 6).Select(i => new DateTime(hari.Year, hari.Month, 1).AddMonths(i - 5)).ToList();
        var nilai = bulan.Select(b => svc.DaftarTransaksi.Count(t =>
            Peminjaman.TanggalPinjam(t) is DateTime d && d.Year == b.Year && d.Month == b.Month)).ToList();
        var chartCard = new BrutalPanel { Width = width, Height = S(320), ContentPadding = new Padding(S(22)) };
        var judul = UiKit.Text("Sirkulasi 6 bulan terakhir", Theme.Fonts.Display(20), p.Ink);
        judul.Location = new Point(S(22), S(18));
        chartCard.Controls.Add(judul);
        var chart = new DasborBarChart { Location = new Point(S(22), S(60)), Size = new Size(width - S(60), S(236)) };
        chart.SetData(bulan.Select(b => b.ToString("MMM", id)).ToList(), nilai);
        chartCard.Controls.Add(chart);
        col.Add(chartCard);

        // Semua transaksi
        col.Add(SectionHeader("Semua transaksi", width));
        var chips = UiKit.Stack(FlowDirection.LeftToRight, S(10));
        foreach (var f in new[] { "Semua", "Dipinjam", "Terlambat", "Dikembalikan" })
        {
            var b = new BrutalButton
            {
                Text = f, Variant = f == _filter ? BrutalVariant.Ink : BrutalVariant.White, Flat = true,
                ButtonHeight = S(34), Radius = S(17), Font = Theme.Fonts.Body(12, bold: true),
            }.FitText();
            b.Click += (_, _) => { _filter = f; _halaman = 0; Rebuild(); };
            chips.Add(b);
        }
        col.Add(chips, S(12));

        var daftar = svc.DaftarTransaksi.Where(t => _filter switch
        {
            "Dipinjam" => Peminjaman.SedangDipinjam(t),
            "Terlambat" => Peminjaman.HariTerlambat(t, hari) > 0,
            "Dikembalikan" => !Peminjaman.SedangDipinjam(t),
            _ => true,
        }).OrderByDescending(t => t.TanggalPinjam, StringComparer.Ordinal).ThenByDescending(t => t.IdTransaksi, StringComparer.Ordinal).ToList();

        int halamanMaks = Paginasi.HalamanMaks(daftar.Count, Paginasi.PerHalamanTabel);
        _halaman = Math.Clamp(_halaman, 0, halamanMaks);
        var tampil = daftar.Skip(_halaman * Paginasi.PerHalamanTabel).Take(Paginasi.PerHalamanTabel).ToList();
        int dari = _halaman * Paginasi.PerHalamanTabel + 1;
        var table = new BrutalTable { Width = width, Footer = $"{(tampil.Count == 0 ? "0" : $"{dari}–{dari + tampil.Count - 1}")} dari {daftar.Count} transaksi · data dari {(svc.DatabaseAktif ? "SQL Server" : "file cadangan")}." };
        table.SetColumns(("Transaksi", 1.2f), ("Siswa", 2f), ("Buku", 2.2f), ("Dipinjam", 1.2f), ("Kembali", 1.2f), ("Status", 1.6f));
        table.SetRows(tampil.Select(t =>
        {
            string Tgl(DateTime? d, string raw) => d is DateTime x ? UiKit.FormatTanggalPendek(x) : raw;
            DateTime? kembali = DateTime.TryParse(t.TanggalKembali, CultureInfo.InvariantCulture, DateTimeStyles.None, out var k) ? k : null;
            return new Control[]
            {
                BrutalTable.Cell(t.IdTransaksi, t.Denda > 0 ? $"Denda Rp {t.Denda:N0}" : null),
                BrutalTable.Cell(t.NamaPeminjam, t.NisPeminjam),
                BrutalTable.Cell(t.JudulBuku, t.KodeBuku),
                BrutalTable.Cell(Tgl(Peminjaman.TanggalPinjam(t), t.TanggalPinjam), bold: false),
                BrutalTable.Cell(Tgl(kembali, "-"), t.KondisiKembali.Length > 0 ? $"Kondisi {t.KondisiKembali.ToLowerInvariant()}" : null, bold: false),
                new StatusSticker(StatusSticker.DariTransaksi(t, hari)),
            };
        }));
        col.Add(table, S(14));
        if (halamanMaks > 0) col.Add(Paginasi.Buat(_halaman, halamanMaks, h => { _halaman = h; Rebuild(); }, width));
    }
}
