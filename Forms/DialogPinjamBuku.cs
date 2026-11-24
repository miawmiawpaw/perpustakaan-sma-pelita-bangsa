using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms;

/// <summary>
/// Dialog pinjamkan buku (petugas): pilih siswa terdaftar lewat nama/NIS, lalu catat.
/// Peminjaman hanya untuk siswa yang ada di tabel pengguna.
/// </summary>
public sealed class DialogPinjamBuku : BrutalDialog
{
    private readonly PerpustakaanService _service;
    private readonly Buku _buku;
    private readonly BrutalTextBox _cari;
    private readonly FlowLayoutPanel _hasil;
    private ProfilPengguna? _siswa;

    public Transaksi? HasilTransaksi { get; private set; }

    public DialogPinjamBuku(PerpustakaanService service, Buku buku)
        : base("Pinjamkan buku", "Satu transaksi, satu catatan rapi.")
    {
        _service = service;
        _buku = buku;
        var p = Theme.Current;
        var hari = DateTime.Today;

        Isi.Add(new BookRow(buku, StatusSticker.DariBuku(buku),
            new[] { ($"{buku.Penulis} · {buku.KodeBuku}", LineStyle.Muted), ($"Rak {buku.LokasiRak}", LineStyle.Small) },
            LebarIsi, coverSize: new Size(S(56), S(80))) { Fill = p.SurfaceWarm }, S(18));

        Isi.Add(Label("Cari siswa · nama atau NIS"), S(18));
        _cari = new BrutalTextBox("11240 atau Alya Putri", actionText: "Cari ↵") { Width = LebarIsi };
        _cari.Submitted += (_, _) => TampilkanHasil();
        Isi.Add(_cari, S(6));
        _hasil = UiKit.Stack(gap: S(8));
        Isi.Add(_hasil, S(8));

        var tgl = UiKit.Stack(FlowDirection.LeftToRight, S(16));
        int half = (LebarIsi - S(16)) / 2;
        tgl.Add(Kotak("Tanggal pinjam", UiKit.FormatTanggal(hari), half));
        tgl.Add(Kotak("Batas kembali", UiKit.FormatTanggal(Peminjaman.BatasKembali(hari)), half));
        Isi.Add(tgl, S(16));

        var ok = Tombol("Catat peminjaman");
        ok.Click += (_, _) => Catat();

        if (!service.DataSiswaTersedia)
            Isi.Add(new InfoBanner("Data siswa butuh koneksi database. Nyalakan SQL Server lalu buka ulang aplikasi.", p.Pink, "!", flat: true).WithWidth(LebarIsi), S(10));
        TampilkanHasil();
    }

    private Control Kotak(string label, string isi, int width)
    {
        var col = UiKit.Stack(gap: S(6));
        col.Add(Label(label));
        var box = new BrutalPanel { Width = width, Height = S(52), ContentPadding = new Padding(S(14), S(14), S(14), S(10)) };
        var t = UiKit.Text("📅  " + isi, Theme.Fonts.Body(13), Theme.Current.Ink);
        t.Location = new Point(S(14), S(14));
        box.Controls.Add(t);
        col.Add(box);
        return col;
    }

    private void TampilkanHasil()
    {
        var p = Theme.Current;
        _hasil.SuspendLayout();
        foreach (Control c in _hasil.Controls.Cast<Control>().ToList()) c.Dispose();
        if (_siswa != null)
        {
            int aktif = _service.HitungPinjamanAktifSiswa(_siswa);
            int telat = _service.PinjamanSiswa(_siswa).Count(t => Peminjaman.HariTerlambat(t, DateTime.Today) > 0);
            var kartu = new InfoBanner($"NIS {_siswa.Nis} · {_siswa.Kelas} · Anggota aktif\n{aktif} pinjaman aktif · {telat} terlambat",
                p.Lavender, "👤", _siswa.NamaLengkap).WithWidth(LebarIsi);
            _hasil.Add(kartu);
            var ganti = UiKit.Link("Ganti siswa", () => { _siswa = null; TampilkanHasil(); });
            _hasil.Add(ganti);
            if (telat > 0)
            {
                var t = _service.PinjamanSiswa(_siswa).First(x => Peminjaman.HariTerlambat(x, DateTime.Today) > 0);
                _hasil.Add(new InfoBanner($"Ada {telat} buku terlambat. Ingatkan {_siswa.NamaLengkap.Split(' ')[0]} untuk mengembalikan {t.JudulBuku}.",
                    p.Yellow, "ⓘ", flat: true).WithWidth(LebarIsi));
            }
        }
        else if (_cari.Text.Trim().Length > 0)
        {
            var hasil = _service.CariSiswa(_cari.Text).Take(5).ToList();
            if (hasil.Count == 0)
                _hasil.Add(UiKit.Text("Siswa tidak ditemukan. Cek lagi nama atau NIS-nya.", Theme.Fonts.Body(12), p.Muted));
            foreach (var s in hasil)
            {
                var pilih = new BrutalButton
                {
                    Text = $"{s.NamaLengkap} · {s.Nis} · {s.Kelas}", Variant = BrutalVariant.White, Flat = true,
                    ButtonHeight = S(40), Radius = S(12), Font = Theme.Fonts.Body(13, bold: true), Width = LebarIsi,
                };
                pilih.Height = S(44);
                var siswa = s;
                pilih.Click += (_, _) => { _siswa = siswa; HapusError(); TampilkanHasil(); };
                _hasil.Add(pilih);
            }
        }
        else
        {
            _hasil.Add(UiKit.Text("Ketik nama atau NIS, lalu tekan Enter.", Theme.Fonts.Body(11), p.Muted));
        }
        _hasil.ResumeLayout(true);
        if (IsHandleCreated) PasUkuran();
    }

    private void Catat()
    {
        if (_siswa == null)
        {
            TampilkanError("Pilih siswa terdaftar dulu.");
            return;
        }
        var res = _service.PinjamBuku(_buku.KodeBuku, _siswa);
        if (!res.Sukses)
        {
            TampilkanError(res.Pesan);
            return;
        }
        HasilTransaksi = res.Trx;
        DialogResult = DialogResult.OK;
        Close();
    }
}
