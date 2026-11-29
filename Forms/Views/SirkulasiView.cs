using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Meja sirkulasi petugas (Figma 48:334): catat peminjaman, catat pengembalian, riwayat hari ini.</summary>
public sealed class SirkulasiView : AppView
{
    private string _cariSiswa = "", _cariBuku = "", _cariKembali = "", _cariRiwayat = "";
    private string _kondisi = "Baik";
    private ProfilPengguna? _siswa;
    private Buku? _buku;
    private Transaksi? _trx;
    private string _jenis = "Semua jenis";
    private string? _fokus;
    /// <summary>Kontrol yang bisa menerima fokus setelah rebuild (kotak cari dan tombol Catat), per kunci.</summary>
    private readonly Dictionary<string, Control> _input = new();

    /// <summary>Langkah berikutnya di kartu peminjaman: siswa → buku → tombol Catat.</summary>
    private string LangkahPinjam() => _siswa == null ? "siswa" : _buku == null ? "buku" : "catat";

    public override string Judul => "Meja sirkulasi";
    public override string Subjudul => "Cari siswa, cek buku, catat. Antrean jalan, riwayat aman.";

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var hari = Ctx.HariIni;
        _input.Clear();

        var (pinjam, kembali, cek) = svc.StatistikHariIni(hari);
        var stats = Row(20);
        int tw = Kolom(width, 3);
        stats.Add(new StatTile(StatTile.DuaDigit(pinjam), "Pinjam hari ini", p.Blue, p.OnBlue) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(kembali), "Kembali hari ini", p.Mint) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(cek), "Perlu dicek", p.Yellow) { Width = tw });
        col.Add(stats);

        var forms = Row(24);
        int fw = Kolom(width, 2, 24);
        forms.Add(KartuPeminjaman(fw, hari));
        forms.Add(KartuPengembalian(fw, hari));
        col.Add(forms);

        col.Add(SectionHeader("Riwayat transaksi hari ini", width, "Lihat semua ↗", () => Ctx.Navigate("LAPORAN")));
        col.Add(Riwayat(width, hari), S(14));

        if (_fokus != null && IsHandleCreated && _input.TryGetValue(_fokus, out var target))
            BeginInvoke(() =>
            {
                if (target is BrutalTextBox tb) { tb.Inner.Focus(); tb.Inner.SelectionStart = tb.Inner.TextLength; }
                else target.Focus(); // tombol Catat: Enter langsung mencatat
            });
    }

    private BrutalTextBox Cari(string key, string placeholder, string nilai, int width, Action<string> submit)
    {
        var tb = new BrutalTextBox(placeholder) { Width = width, Text = nilai };
        tb.Submitted += (_, _) => { _fokus = key; submit(tb.Text.Trim()); Rebuild(); };
        _input[key] = tb;
        return tb;
    }

    private static Control Kepala(string glyph, Color fill, string judul, string sub, Color teks)
    {
        var row = UiKit.Stack(FlowDirection.LeftToRight, S(14));
        var box = new BrutalPanel { Fill = fill, Radius = S(10), Shadow = 0, Size = new Size(S(36), S(36)), ContentPadding = new Padding(0) };
        var g = UiKit.Text(glyph, Theme.Fonts.Icon(18), teks);
        g.UseCompatibleTextRendering = false;
        g.Location = new Point(S(7), S(8));
        box.Controls.Add(g);
        row.Add(box);
        var col = UiKit.Stack(gap: S(2));
        col.Add(UiKit.Text(judul, Theme.Fonts.Display(22), Theme.Current.Ink));
        col.Add(UiKit.Text(sub, Theme.Fonts.Body(12), Theme.Current.Muted));
        row.Add(col);
        return row;
    }

    private Control Langkah(string text) => UiKit.Text(text, Theme.Fonts.Body(12, bold: true), Theme.Current.Ink);

    private Control KartuPeminjaman(int width, DateTime hari)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var card = new BrutalPanel { Width = width, ContentPadding = new Padding(S(20)) };
        int inner = width - card.Padding.Horizontal;
        var c = UiKit.Stack(gap: S(8));
        c.Add(Kepala("", p.Blue, "Catat peminjaman", "Satu transaksi, satu catatan rapi.", p.OnBlue));

        c.Add(Langkah("1. Cari siswa · nama atau NIS"), S(18));
        if (!svc.DataSiswaTersedia)
        {
            c.Add(new InfoBanner("Data siswa butuh koneksi database. Nyalakan SQL Server lalu buka ulang aplikasi.", p.Pink, "!", flat: true).WithWidth(inner));
        }
        else if (_siswa == null)
        {
            c.Add(Cari("siswa", "11240 — Alya Putri", _cariSiswa, inner, v =>
            {
                _cariSiswa = v;
                // Hasil tunggal (mis. NIS dari pemindai kartu) langsung dipilih, lalu lanjut ke langkah berikutnya.
                var hasil = svc.CariSiswa(v).Take(2).ToList();
                if (v.Length > 0 && hasil.Count == 1) { _siswa = hasil[0]; _fokus = LangkahPinjam(); }
            }));
            c.Add(UiKit.Text("Ketik lalu tekan Enter. Bisa juga pindai kartu siswa.", Theme.Fonts.Body(11), p.Muted));
            if (_cariSiswa.Length > 0) foreach (var s in svc.CariSiswa(_cariSiswa).Take(4)) c.Add(Pilihan($"{s.NamaLengkap} · {s.Nis} · {s.Kelas}", inner, () => { _siswa = s; _fokus = LangkahPinjam(); }));
        }
        else
        {
            int aktif = svc.HitungPinjamanAktifSiswa(_siswa);
            int telat = svc.PinjamanSiswa(_siswa).Count(t => Peminjaman.HariTerlambat(t, hari) > 0);
            c.Add(new InfoBanner($"NIS {_siswa.Nis} · {_siswa.Kelas} · Anggota aktif\n{aktif} pinjaman aktif · {telat} terlambat",
                p.Lavender, "👤", _siswa.NamaLengkap).WithWidth(inner));
            c.Add(UiKit.Link("Ganti siswa", () => { _siswa = null; Rebuild(); }));
        }

        c.Add(Langkah("2. Cari buku · judul atau kode"), S(16));
        if (_buku == null)
        {
            c.Add(Cari("buku", "Bumi / BK-002", _cariBuku, inner, v =>
            {
                _cariBuku = v;
                var hasil = svc.CariBuku(v, null, true, null).Take(2).ToList();
                if (v.Length > 0 && hasil.Count == 1) { _buku = hasil[0]; _fokus = LangkahPinjam(); }
            }));
            if (_cariBuku.Length > 0)
            {
                var hasil = svc.CariBuku(_cariBuku, null, true, null).Take(4).ToList();
                if (hasil.Count == 0) c.Add(UiKit.Text("Tidak ada buku tersedia yang cocok.", Theme.Fonts.Body(11), p.Muted));
                foreach (var b in hasil) c.Add(Pilihan($"{b.Judul} · {b.KodeBuku} · Rak {b.LokasiRak}", inner, () => { _buku = b; _fokus = LangkahPinjam(); }));
            }
        }
        else
        {
            var row = new BookRow(_buku, StatusSticker.DariBuku(_buku),
                new[] { ($"{_buku.Penulis} · {_buku.KodeBuku}", LineStyle.Muted), ($"Rak {_buku.LokasiRak}", LineStyle.Small) },
                inner, coverSize: new Size(S(52), S(74))) { Fill = p.SurfaceWarm, Shadow = 0 };
            c.Add(row);
            c.Add(UiKit.Link("Ganti buku", () => { _buku = null; Rebuild(); }));
        }

        c.Add(Langkah("3. Tanggal pinjam · batas kembali"), S(16));
        c.Add(UiKit.Text($"📅  {UiKit.FormatTanggal(hari)}   →   {UiKit.FormatTanggal(Peminjaman.BatasKembali(hari))}", Theme.Fonts.Body(13), p.Ink));

        if (_siswa != null)
        {
            var telat = svc.PinjamanSiswa(_siswa).Where(t => Peminjaman.HariTerlambat(t, hari) > 0).ToList();
            if (telat.Count > 0)
                c.Add(new InfoBanner($"Ada {telat.Count} buku terlambat. Ingatkan {_siswa.NamaLengkap.Split(' ')[0]} untuk mengembalikan {telat[0].JudulBuku}.",
                    p.Yellow, "ⓘ", flat: true).WithWidth(inner), S(12));
        }

        var btn = new BrutalButton { Text = "Catat peminjaman", Glyph = "✓", Width = inner + Theme.Metrics.Shadow, Enabled = _siswa != null && _buku != null };
        btn.Height = btn.ButtonHeight + Theme.Metrics.Shadow;
        btn.Click += (_, _) =>
        {
            var res = svc.PinjamBuku(_buku!.KodeBuku, _siswa!);
            if (!res.Sukses) { Ctx.Toast("Belum bisa dicatat", res.Pesan, p.Pink); return; }
            AksiBuku.ToastBerhasilPinjam(Ctx, res.Trx!);
            _buku = null; _siswa = null; _cariBuku = _cariSiswa = ""; _fokus = "siswa"; // siap untuk siswa berikutnya di antrean
            Rebuild();
        };
        _input["catat"] = btn;
        c.Add(btn, S(14));
        c.Add(UiKit.Text($"Setelah dicatat, stok berkurang dan transaksi muncul di Pinjamanku milik siswa. Petugas: {Ctx.User.NamaLengkap}.",
            Theme.Fonts.Body(11), p.Muted, inner));

        c.Location = new Point(card.Padding.Left, card.Padding.Top);
        card.Controls.Add(c);
        card.Height = c.GetPreferredSize(Size.Empty).Height + card.Padding.Vertical;
        return card;
    }

    private Control KartuPengembalian(int width, DateTime hari)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var card = new BrutalPanel { Width = width, Fill = p.Tint, ContentPadding = new Padding(S(20)) };
        int inner = width - card.Padding.Horizontal;
        var c = UiKit.Stack(gap: S(8));
        c.Add(Kepala("", p.Mint, "Catat pengembalian", "Buku balik, status ikut beres.", p.OnAccent));

        c.Add(Langkah("Cari pinjaman · NIS, buku, atau kode"), S(18));
        if (_trx == null)
        {
            c.Add(Cari("kembali", "11240 / Laskar Pelangi", _cariKembali, inner, v =>
            {
                _cariKembali = v;
                var cocok = svc.CariPinjamanAktif(v).Take(2).ToList();
                if (v.Length > 0 && cocok.Count == 1) { _trx = cocok[0]; _fokus = "catat-kembali"; }
            }));
            var hasil = svc.CariPinjamanAktif(_cariKembali).Take(5).ToList();
            if (hasil.Count == 0)
                c.Add(UiKit.Text(_cariKembali.Length > 0 ? "Tidak ada pinjaman aktif yang cocok." : "Belum ada pinjaman aktif.", Theme.Fonts.Body(11), p.Muted));
            foreach (var t in hasil)
            {
                int lewat = Peminjaman.HariTerlambat(t, hari);
                c.Add(Pilihan($"{t.JudulBuku} · {t.NamaPeminjam}{(lewat > 0 ? $" · telat {lewat} hari" : "")}", inner, () => { _trx = t; _fokus = "catat-kembali"; }));
            }
        }
        else
        {
            var t = _trx;
            var buku = svc.DaftarBuku.FirstOrDefault(b => b.KodeBuku == t.KodeBuku) ?? new Buku(t.KodeBuku, t.JudulBuku, "", "", false, "", "");
            int lewat = Peminjaman.HariTerlambat(t, hari);
            string Tgl(DateTime? d) => d is DateTime x ? UiKit.FormatTanggal(x) : "-";
            var footer = UiKit.Stack(gap: S(6));
            footer.Add(UiKit.Text($"Dipinjam: {Tgl(Peminjaman.TanggalPinjam(t))}", Theme.Fonts.Body(12), p.Ink));
            footer.Add(UiKit.Text($"Batas kembali: {Tgl(Peminjaman.BatasKembali(t))}", Theme.Fonts.Body(12, bold: true), p.Ink));
            footer.Add(UiKit.Text($"Diterima: {UiKit.FormatTanggal(hari)}", Theme.Fonts.Body(12), p.Ink));
            if (lewat > 0)
                footer.Add(new InfoBanner($"Terlambat {lewat} hari · denda Rp {lewat * PerpustakaanService.DendaPerHari:N0}. Konfirmasi ke siswa sebelum menyimpan.",
                    p.Yellow, null, flat: true).WithWidth(inner - S(36)), S(8));
            var row = new BookRow(buku, StatusSticker.DariTransaksi(t, hari),
                new[] { (buku.Penulis, LineStyle.Muted), ($"{t.KodeBuku} · {t.IdTransaksi}", LineStyle.Small), ($"{t.NamaPeminjam} · {t.NisPeminjam}", LineStyle.SmallBold) },
                inner, footer, coverSize: new Size(S(52), S(74)));
            c.Add(row);
            c.Add(UiKit.Link("Ganti pinjaman", () => { _trx = null; Rebuild(); }));
        }

        c.Add(Langkah("Kondisi buku saat diterima"), S(14));
        var pilihKondisi = UiKit.Stack(FlowDirection.LeftToRight, S(10));
        pilihKondisi.WrapContents = true; pilihKondisi.MaximumSize = new Size(inner, 0);
        foreach (var k in new[] { "Baik", "Rusak ringan", "Rusak berat" })
        {
            var chip = new BrutalButton
            {
                Text = k, Variant = _kondisi == k ? BrutalVariant.Mint : BrutalVariant.White, Flat = _kondisi != k,
                ButtonHeight = S(40), Radius = S(20), Font = Theme.Fonts.Body(13, bold: true), AccessibleName = "Kondisi " + k,
            }.FitText();
            chip.Click += (_, _) => { _kondisi = k; Rebuild(); };
            pilihKondisi.Add(chip);
        }
        c.Add(pilihKondisi);
        c.Add(UiKit.Text(_kondisi switch { "Baik" => "Baik — lengkap dan layak baca", "Rusak ringan" => "Rusak ringan — masih bisa dibaca, ada cacat kecil", _ => "Rusak berat — sulit dibaca atau halaman hilang" },
            Theme.Fonts.Body(12), p.Muted, inner));

        var btn = new BrutalButton { Text = "Catat pengembalian", Glyph = "✓", Variant = BrutalVariant.Mint, Width = inner + Theme.Metrics.Shadow, Enabled = _trx != null };
        btn.Height = btn.ButtonHeight + Theme.Metrics.Shadow;
        btn.Click += (_, _) =>
        {
            var t = _trx!;
            string kondisiDipilih = _kondisi;
            var res = svc.KembalikanBuku(t.KodeBuku, kondisiDipilih);
            if (!res.Sukses) { Ctx.Toast("Belum bisa dicatat", res.Pesan, p.Pink); return; }
            Ctx.Toast(res.Denda > 0 ? "Buku kembali, ada denda" : "Buku sudah kembali ✓",
                $"{t.JudulBuku} · {t.NamaPeminjam} · kondisi {kondisiDipilih.ToLowerInvariant()}" + (res.Denda > 0 ? $" · denda Rp {res.Denda:N0}" : " · tepat waktu"), res.Denda > 0 ? p.Yellow : p.Mint);
            _trx = null; _cariKembali = ""; _kondisi = "Baik"; _fokus = "kembali";
            Rebuild();
        };
        _input["catat-kembali"] = btn;
        c.Add(btn, S(14));
        c.Add(UiKit.Text("Setelah dicatat, pinjaman ditutup dan eksemplar tersedia lagi. Penanganan keterlambatan mengikuti ketentuan sekolah.",
            Theme.Fonts.Body(11), p.Muted, inner));

        c.Location = new Point(card.Padding.Left, card.Padding.Top);
        card.Controls.Add(c);
        card.Height = c.GetPreferredSize(Size.Empty).Height + card.Padding.Vertical;
        return card;
    }

    private Control Pilihan(string text, int width, Action pilih)
    {
        var b = new BrutalButton
        {
            Text = text, Variant = BrutalVariant.White, Flat = true, ButtonHeight = S(40), Radius = S(12),
            Font = Theme.Fonts.Body(12, bold: true), Width = width,
        };
        b.Height = S(44);
        b.Click += (_, _) => { _fokus = null; pilih(); Rebuild(); }; // pilih() boleh menentukan fokus berikutnya
        return b;
    }

    private Control Riwayat(int width, DateTime hari)
    {
        var p = Theme.Current;
        string tgl = PerpustakaanService.Tgl(hari);
        var semua = Ctx.Service.DaftarTransaksi
            .SelectMany(t => new[]
            {
                t.TanggalPinjam == tgl ? (Trx: t, Jenis: "Pinjam") : default,
                t.TanggalKembali == tgl ? (Trx: t, Jenis: "Kembali") : default,
            })
            .Where(x => x.Trx != null)
            .Where(x => _jenis == "Semua jenis" || x.Jenis == _jenis)
            .Where(x => _cariRiwayat.Length == 0 || $"{x.Trx.NamaPeminjam} {x.Trx.NisPeminjam} {x.Trx.JudulBuku} {x.Trx.IdTransaksi}".Contains(_cariRiwayat, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.Trx.IdTransaksi, StringComparer.Ordinal)
            .ToList();

        var wrap = UiKit.Stack(gap: S(12));
        var bar = UiKit.Stack(FlowDirection.LeftToRight, S(12));
        int chipsW = S(300);
        bar.Add(Cari("riwayat", "Cari nama, NIS, buku, atau transaksi…", _cariRiwayat, width - chipsW - S(12), v => _cariRiwayat = v));
        var jenis = new BrutalButton { Text = $"{_jenis} ⌄", Variant = BrutalVariant.White, Flat = true, ButtonHeight = S(36), Radius = S(18), Font = Theme.Fonts.Body(12, bold: true) }.FitText();
        jenis.Click += (_, _) =>
        {
            _jenis = _jenis switch { "Semua jenis" => "Pinjam", "Pinjam" => "Kembali", _ => "Semua jenis" };
            Rebuild();
        };
        bar.Add(jenis);
        var tanggal = new BrutalButton { Text = hari.ToString("d MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("id-ID")), Variant = BrutalVariant.Yellow, Flat = true, ButtonHeight = S(36), Radius = S(18), Font = Theme.Fonts.Body(12, bold: true), TabStop = false }.FitText();
        bar.Add(tanggal);
        wrap.Add(bar);

        var table = new BrutalTable { Width = width, Footer = $"{semua.Count} transaksi hari ini · Semua dicatat oleh {Ctx.User.NamaLengkap} · Tersimpan otomatis setelah konfirmasi." };
        table.SetColumns(("Transaksi", 1.3f), ("Siswa", 2f), ("Buku / Kode", 2.2f), ("Jenis", 1.1f), ("Batas / Kembali", 1.4f));
        table.SetRows(semua.Select(x =>
        {
            var t = x.Trx;
            string tglKolom = x.Jenis == "Pinjam"
                ? (Peminjaman.BatasKembali(t) is DateTime d ? UiKit.FormatTanggalPendek(d) : "-")
                : UiKit.FormatTanggalPendek(hari);
            var siswa = Ctx.Service.DaftarSiswa.FirstOrDefault(s => s.Nis == t.NisPeminjam);
            return new Control[]
            {
                BrutalTable.Cell(t.IdTransaksi, x.Jenis == "Pinjam" ? "Pinjam" : "Kembali", bold: true),
                BrutalTable.Cell(t.NamaPeminjam, siswa != null ? $"{siswa.Nis} · {siswa.Kelas}" : t.NisPeminjam),
                BrutalTable.Cell(t.JudulBuku, t.KodeBuku),
                new StatusSticker(x.Jenis == "Pinjam" ? StatusKind.Pinjam : StatusKind.Kembali),
                BrutalTable.Cell(tglKolom, bold: false),
            };
        }));
        wrap.Add(table);
        return wrap;
    }
}
