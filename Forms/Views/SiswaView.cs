using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Data siswa untuk petugas (tidak ada di Figma; tabel bergaya Figma). Read-only.</summary>
public sealed class SiswaView : AppView
{
    private string _cari = "";
    private int _halaman;

    public override string Judul => "Data siswa";
    public override string Subjudul => "Anggota terdaftar, pinjaman aktif, dan siapa yang perlu diingatkan.";

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var hari = Ctx.HariIni;

        if (!svc.DataSiswaTersedia)
        {
            col.Add(new EmptyStateCard("Data siswa butuh koneksi database", "Nyalakan SQL Server, lalu buka ulang aplikasi untuk melihat daftar siswa.", glyph: "") { Width = width });
            return;
        }

        var cari = new BrutalTextBox("Cari nama atau NIS…", actionText: "Cari ↵") { Width = width, Text = _cari };
        cari.Submitted += (_, _) => { _cari = cari.Text.Trim(); _halaman = 0; Rebuild(); };
        col.Add(cari);

        var daftar = svc.CariSiswa(_cari).ToList();
        int totalTelat = daftar.Count(s => svc.PinjamanSiswa(s).Any(t => Peminjaman.HariTerlambat(t, hari) > 0));
        var stats = Row(20);
        int tw = Kolom(width, 3);
        stats.Add(new StatTile(StatTile.DuaDigit(svc.DaftarSiswa.Count), "Siswa terdaftar", p.Lavender) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(svc.DaftarSiswa.Count(s => svc.HitungPinjamanAktifSiswa(s) > 0)), "Sedang meminjam", p.Mint) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(totalTelat), "Perlu diingatkan", p.Yellow) { Width = tw });
        col.Add(stats);

        if (daftar.Count == 0)
        {
            col.Add(new EmptyStateCard("Siswanya nggak ketemu", $"Hasil untuk \"{_cari}\" · 0 siswa", "Reset pencarian", () => { _cari = ""; _halaman = 0; Rebuild(); }, "") { Width = width });
            return;
        }

        int halamanMaks = Paginasi.HalamanMaks(daftar.Count, Paginasi.PerHalamanTabel);
        _halaman = Math.Clamp(_halaman, 0, halamanMaks);
        var tampil = daftar.Skip(_halaman * Paginasi.PerHalamanTabel).Take(Paginasi.PerHalamanTabel).ToList();
        int dari = _halaman * Paginasi.PerHalamanTabel + 1;
        var table = new BrutalTable { Width = width, Footer = $"Menampilkan {dari}–{dari + tampil.Count - 1} dari {daftar.Count} siswa (terdaftar {svc.DaftarSiswa.Count})." };
        table.SetColumns(("Nama", 2.4f), ("NIS", 1f), ("Kelas", 1f), ("Pinjaman aktif", 1.2f), ("Status", 1.6f));
        table.SetRows(tampil.Select(s =>
        {
            int aktif = svc.HitungPinjamanAktifSiswa(s);
            int telat = svc.PinjamanSiswa(s).Count(t => Peminjaman.HariTerlambat(t, hari) > 0);
            Control status = telat > 0 ? new StatusSticker(StatusKind.Telat)
                : aktif > 0 ? new StatusSticker(StatusKind.Dipinjam)
                : BrutalTable.Cell("Aman", bold: false);
            return new Control[]
            {
                BrutalTable.Cell(s.NamaLengkap, $"username {s.Username}"),
                BrutalTable.Cell(s.Nis, bold: false),
                BrutalTable.Cell(s.Kelas, bold: false),
                BrutalTable.Cell($"{aktif} buku"),
                status,
            };
        }));
        col.Add(table);
        if (halamanMaks > 0) col.Add(Paginasi.Buat(_halaman, halamanMaks, h => { _halaman = h; Rebuild(); }, width));
    }
}
