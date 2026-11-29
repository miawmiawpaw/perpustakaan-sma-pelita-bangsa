using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Katalog (Figma 48:894). Dipakai siswa dan petugas; petugas mendapat tombol "Tambah buku".</summary>
public sealed class KatalogView : AppView
{
    private const int PerHalaman = 6;
    private bool _awal = true;

    /// <summary>Pencarian, filter, dan halaman; disimpan di sesi supaya tetap ada saat kembali dari Detail.</summary>
    private sealed class StatusFilter
    {
        public string Kata = "";
        public string? Kategori;
        public bool? Tersedia;
        public string? Rak;
        public int Halaman;
    }

    private StatusFilter _f = new();

    public override string Judul => Ctx?.IsPetugas == true ? "Katalog buku" : "Cari bacaanmu.";
    public override string Subjudul => Ctx?.IsPetugas == true
        ? "Kelola koleksi: tambah, ubah, dan cek status tiap buku."
        : $"{Ctx?.Service.DaftarBuku.Count ?? 0} buku, satu tempat. Cek statusnya sebelum ke rak.";

    /// <summary>Dipanggil petugas (Task 8) untuk menambah buku; null = tombol disembunyikan.</summary>
    public Action? TambahBuku { get; set; }

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        if (_awal)
        {
            _awal = false;
            if (Arg is string s) Ctx.StatusLayar["KATALOG"] = new StatusFilter { Kata = s }; // pencarian baru dari Beranda
        }
        if (Ctx.StatusLayar.TryGetValue("KATALOG", out var simpan) && simpan is StatusFilter f) _f = f;
        else Ctx.StatusLayar["KATALOG"] = _f;
        var p = Theme.Current;
        var svc = Ctx.Service;

        var cari = new BrutalTextBox("Cari buku, penulis, atau vibes yang kamu mau…", actionText: "Cari buku ↵") { Width = width, Text = _f.Kata };
        cari.Submitted += (_, _) => { _f.Kata = cari.Text; _f.Halaman = 0; Rebuild(); };
        col.Add(cari);

        // Chip kategori
        var chips = UiKit.Stack(FlowDirection.LeftToRight, S(10));
        chips.WrapContents = true;
        chips.MaximumSize = new Size(width, 0);
        chips.Add(Chip("Semua buku", _f.Kategori == null, () => { _f.Kategori = null; _f.Halaman = 0; Rebuild(); }));
        foreach (var k in svc.DaftarKategori())
            chips.Add(Chip(k, k.Equals(_f.Kategori, StringComparison.OrdinalIgnoreCase), () => { _f.Kategori = k; _f.Halaman = 0; Rebuild(); }));
        col.Add(chips, S(18));

        // Filter + grid
        int filterW = S(190);
        int gridW = width - filterW - S(20);
        var body = Row(20);
        body.Add(Filter(filterW));

        var hasil = svc.CariBuku(_f.Kata, _f.Kategori, _f.Tersedia, _f.Rak).ToList();
        int halamanMaks = Math.Max(0, (hasil.Count - 1) / PerHalaman);
        _f.Halaman = Math.Clamp(_f.Halaman, 0, halamanMaks);
        var tampil = hasil.Skip(_f.Halaman * PerHalaman).Take(PerHalaman).ToList();

        var grid = UiKit.Stack(gap: S(20));
        var head = new Panel { Width = gridW, Height = S(52), BackColor = Color.Transparent };
        head.Controls.Add(UiKit.Text("Koleksi pilihan", Theme.Fonts.Display(22), p.Ink));
        var info = UiKit.Text($"Menampilkan {tampil.Count} dari {hasil.Count} buku", Theme.Fonts.Body(12), p.Muted);
        info.Location = new Point(0, S(32));
        head.Controls.Add(info);
        if (TambahBuku != null)
        {
            var tambah = new BrutalButton { Text = "+ Tambah buku" }.FitText();
            tambah.Location = new Point(gridW - tambah.Width, 0);
            tambah.Click += (_, _) => TambahBuku();
            head.Controls.Add(tambah);
        }
        grid.Add(head);

        if (tampil.Count == 0)
        {
            grid.Add(new EmptyStateCard("Yah, bukunya nggak ketemu 😭 Coba kata kunci lain yuk!",
                $"Hasil untuk \"{_f.Kata}\" · 0 buku", "Reset pencarian", Reset) { Width = gridW });
        }
        else
        {
            int cols = gridW >= S(640) ? 3 : 2;
            int cw = (gridW - S(20) * (cols - 1)) / cols;
            for (int i = 0; i < tampil.Count; i += cols)
            {
                var row = Row(20);
                foreach (var b in tampil.Skip(i).Take(cols))
                {
                    var card = new BookCard(b, cw) { HoverFill = p.Yellow };
                    card.LihatBuku += buku => Ctx.Navigate("DETAIL", buku);
                    row.Add(card);
                }
                grid.Add(row);
            }
            if (halamanMaks > 0) grid.Add(Paginasi(halamanMaks, gridW));
        }
        grid.Add(UiKit.Text("Status buku diperbarui setiap transaksi petugas.", Theme.Fonts.Body(11), p.Muted), S(8));
        body.Add(grid);
        col.Add(body, S(18));
    }

    private void Reset()
    {
        _f.Kata = "";
        _f.Kategori = null;
        _f.Tersedia = null;
        _f.Rak = null;
        _f.Halaman = 0;
        Rebuild();
    }

    private static Control Chip(string text, bool aktif, Action klik)
    {
        var b = new BrutalButton
        {
            Text = text,
            Variant = aktif ? BrutalVariant.Ink : BrutalVariant.White,
            ButtonHeight = S(34),
            Radius = S(17),
            Flat = true,
            Font = Theme.Fonts.Body(12, bold: true),
        }.FitText();
        b.Click += (_, _) => klik();
        return b;
    }

    private Control Filter(int width)
    {
        var p = Theme.Current;
        var panel = new BrutalPanel { Width = width, ContentPadding = new Padding(S(14)) };
        int inner = width - panel.Padding.Horizontal;
        var col = UiKit.Stack(gap: S(8));
        var head = new Panel { Width = inner, Height = S(22), BackColor = Color.Transparent };
        head.Controls.Add(UiKit.Text("☰  Filter buku", Theme.Fonts.Body(13, bold: true), p.Ink));
        var reset = UiKit.Link("Reset", Reset, Theme.Fonts.Body(11, bold: true));
        reset.Location = new Point(inner - reset.PreferredWidth, S(2));
        head.Controls.Add(reset);
        col.Add(head);

        col.Add(UiKit.Text("KATEGORI", Theme.Fonts.Body(11, bold: true), p.Ink), S(14));
        col.Add(Opsi("Semua kategori", _f.Kategori == null, () => { _f.Kategori = null; Rebuild(); }));
        foreach (var k in Ctx.Service.DaftarKategori())
            col.Add(Opsi(k, k.Equals(_f.Kategori, StringComparison.OrdinalIgnoreCase), () => { _f.Kategori = k; _f.Halaman = 0; Rebuild(); }));

        col.Add(UiKit.Text("KETERSEDIAAN", Theme.Fonts.Body(11, bold: true), p.Ink), S(16));
        col.Add(Opsi("Semua status", _f.Tersedia == null, () => { _f.Tersedia = null; Rebuild(); }));
        col.Add(Opsi("Ready dipinjam", _f.Tersedia == true, () => { _f.Tersedia = true; _f.Halaman = 0; Rebuild(); }));
        col.Add(Opsi("Lagi dipinjam", _f.Tersedia == false, () => { _f.Tersedia = false; _f.Halaman = 0; Rebuild(); }));

        col.Add(UiKit.Text("LOKASI RAK", Theme.Fonts.Body(11, bold: true), p.Ink), S(16));
        var rak = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Fonts.Body(12),
            BackColor = p.Surface,
            ForeColor = p.Ink,
            Width = inner,
            AccessibleName = "Lokasi rak",
        };
        rak.Items.Add("Semua rak");
        foreach (var r in Ctx.Service.DaftarRak()) rak.Items.Add(r);
        rak.SelectedItem = _f.Rak ?? "Semua rak";
        rak.SelectedIndexChanged += (_, _) =>
        {
            var v = rak.SelectedItem as string;
            string? baru = v == "Semua rak" ? null : v;
            if (baru == _f.Rak) return;
            _f.Rak = baru;
            _f.Halaman = 0;
            BeginInvoke(Rebuild);
        };
        col.Add(rak, S(6));

        col.Add(KartuPetunjuk(inner), S(18));

        col.Location = new Point(panel.Padding.Left, panel.Padding.Top);
        panel.Controls.Add(col);
        panel.Height = col.GetPreferredSize(Size.Empty).Height + panel.Padding.Vertical;
        return panel;
    }

    /// <summary>Kartu kuning "Biar nggak nyasar": arti huruf F dan N di kode buku.</summary>
    private static Control KartuPetunjuk(int width)
    {
        var p = Theme.Current;
        int pad = S(16), kotak = S(30);
        var kartu = new BrutalPanel { Fill = p.Yellow, Border = false, Shadow = 0, Radius = S(18), Width = width, ContentPadding = new Padding(pad) };
        int y = pad;

        var judul = UiKit.Text("Biar nggak nyasar", Theme.Fonts.Body(14, bold: true), p.OnAccent, width - 2 * pad - kotak - S(8));
        judul.Location = new Point(pad, y + Math.Max(0, (kotak - judul.PreferredHeight) / 2));
        kartu.Controls.Add(judul);

        var panah = new BrutalPanel { Fill = Color.White, Shadow = 0, Radius = kotak / 2, Size = new Size(kotak, kotak), ContentPadding = new Padding(0) };
        var tanda = UiKit.Text("↗", Theme.Fonts.Body(14, bold: true), Color.Black);
        tanda.Location = new Point((kotak - tanda.PreferredWidth) / 2, (kotak - tanda.PreferredHeight) / 2);
        panah.Controls.Add(tanda);
        panah.Location = new Point(width - pad - kotak, y);
        kartu.Controls.Add(panah);
        y += Math.Max(kotak, judul.PreferredHeight) + S(14);

        foreach (var (huruf, arti) in new[] { ("F", "Fiksi"), ("N", "Nonfiksi") })
        {
            var b = new BrutalPanel { Fill = Color.White, Shadow = 0, Radius = S(8), Size = new Size(kotak, kotak), ContentPadding = new Padding(0) };
            var h = UiKit.Text(huruf, Theme.Fonts.Display(13), Color.Black);
            h.Location = new Point((kotak - h.PreferredWidth) / 2, (kotak - h.PreferredHeight) / 2);
            b.Controls.Add(h);
            b.Location = new Point(pad, y);
            kartu.Controls.Add(b);
            var t = UiKit.Text(arti, Theme.Fonts.Body(14, bold: true), p.OnAccent);
            t.Location = new Point(pad + kotak + S(12), y + (kotak - t.PreferredHeight) / 2);
            kartu.Controls.Add(t);
            y += kotak + S(8);
        }

        var ket = UiKit.Text("Kode lengkap ada di detail buku.", Theme.Fonts.Body(12), p.OnAccent, width - 2 * pad);
        ket.Location = new Point(pad, y + S(6));
        kartu.Controls.Add(ket);
        kartu.Height = ket.Bottom + pad;
        return kartu;
    }

    private static Control Opsi(string text, bool aktif, Action klik)
    {
        var p = Theme.Current;
        var l = UiKit.Link((aktif ? "◉  " : "○  ") + text, klik, Theme.Fonts.Body(12, bold: aktif), aktif ? p.Link : p.Ink);
        l.LinkBehavior = LinkBehavior.NeverUnderline;
        l.AccessibleName = text;
        l.AccessibleRole = AccessibleRole.RadioButton;
        return l;
    }

    private Control Paginasi(int halamanMaks, int width)
    {
        var row = UiKit.Stack(FlowDirection.LeftToRight, S(10));
        Control Tombol(string text, bool aktif, Action klik, bool enabled = true)
        {
            var b = new BrutalButton
            {
                Text = text, Variant = aktif ? BrutalVariant.Ink : BrutalVariant.White,
                ButtonHeight = S(36), Radius = S(18), Flat = true, Enabled = enabled,
                Font = Theme.Fonts.Body(12, bold: true),
            };
            b.Size = new Size(S(40), S(40));
            b.Click += (_, _) => klik();
            return b;
        }
        row.Add(Tombol("←", false, () => { _f.Halaman--; Rebuild(); }, _f.Halaman > 0));
        for (int i = 0; i <= halamanMaks; i++)
        {
            int h = i;
            row.Add(Tombol((i + 1).ToString(), i == _f.Halaman, () => { _f.Halaman = h; Rebuild(); }));
        }
        row.Add(Tombol("→", false, () => { _f.Halaman++; Rebuild(); }, _f.Halaman < halamanMaks));
        row.Margin = new Padding(Math.Max(0, (width - row.GetPreferredSize(Size.Empty).Width) / 2), S(8), 0, 0);
        return row;
    }
}
