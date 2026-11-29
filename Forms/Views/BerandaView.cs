using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Beranda siswa (Figma 48:1134).</summary>
public sealed class BerandaView : AppView
{
    public override string Judul => "Beranda";
    public override string Subjudul => "Tempat nemu bacaan dan pantau pinjamanmu.";

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var svc = Ctx.Service;
        var profil = Ctx.Profil;
        var hari = Ctx.HariIni;

        // Hero + kartu anggota
        var top = Row(20);
        int memberW = Math.Max(S(260), (int)(width * 0.24));
        int heroW = width - memberW - S(20);
        int heroH = S(260);
        top.Add(Hero(heroW, heroH, profil.NamaLengkap.Split(' ')[0]));
        top.Add(new MemberCard(profil, memberW, S(190)));
        col.Add(top);

        // Pencarian
        var cari = new BrutalTextBox("Cari buku, penulis, atau vibes yang kamu mau…", actionText: "Cari buku ↵") { Width = width };
        cari.Submitted += (_, _) => Ctx.Navigate("KATALOG", cari.Text);
        col.Add(cari);

        // Statistik
        var (dipinjam, telat, kembali) = svc.StatistikSiswa(profil, hari);
        var stats = Row(20);
        int tw = Kolom(width, 3);
        stats.Add(new StatTile(StatTile.DuaDigit(dipinjam), "Dipinjam", p.Mint) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(telat), "Terlambat", p.Pink) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(kembali), "Dikembalikan", p.Yellow) { Width = tw });
        col.Add(stats);

        // Lagi kamu baca
        col.Add(SectionHeader("Lagi kamu baca", width, "Lihat semua ↗", () => Ctx.Navigate("PINJAMANKU")));
        var aktif = svc.PinjamanSiswa(profil).Where(Peminjaman.SedangDipinjam).Take(2).ToList();
        if (aktif.Count == 0)
        {
            col.Add(new EmptyStateCard("Belum ada yang kamu pinjam", "Cari buku di katalog, ambil di rak, lalu mampir ke meja petugas.",
                "Jelajahi katalog", () => Ctx.Navigate("KATALOG"), "") { Width = width });
        }
        else
        {
            var row = Row(20);
            int cw = Kolom(width, 2);
            foreach (var t in aktif)
            {
                var buku = svc.DaftarBuku.FirstOrDefault(b => b.KodeBuku == t.KodeBuku) ?? new Buku(t.KodeBuku, t.JudulBuku, "", "", false, "", "");
                int lewat = Peminjaman.HariTerlambat(t, hari);
                var banner = lewat > 0
                    ? new InfoBanner($"Telat {lewat} hari · yuk, balikin dulu", p.Yellow, null, flat: true)
                    : new InfoBanner($"Masih {Peminjaman.SisaHari(t, hari)} hari · lanjut baca, yuk", p.Mint, null, flat: true);
                string batas = Peminjaman.BatasKembali(t) is DateTime d ? UiKit.FormatTanggal(d) : "-";
                var kartu = new BookRow(buku, StatusSticker.DariTransaksi(t, hari),
                    new[] { ("Batas kembali", LineStyle.Muted), (batas, LineStyle.Bold) }, cw, banner);
                row.Add(kartu);
            }
            col.Add(row);
        }

        // Buat bacaan berikutnya
        col.Add(SectionHeader("Buat bacaan berikutnya", width, "Semua buku ↗", () => Ctx.Navigate("KATALOG")));
        var sudah = svc.PinjamanSiswa(profil).Select(t => t.KodeBuku).ToHashSet();
        var saran = svc.DaftarBuku.Where(b => b.Tersedia && !sudah.Contains(b.KodeBuku)).Take(3).ToList();
        if (saran.Count < 3) saran.AddRange(svc.DaftarBuku.Where(b => b.Tersedia && !saran.Contains(b)).Take(3 - saran.Count));
        var next = Row(20);
        int nw = Kolom(width, 3);
        foreach (var b in saran)
        {
            var buku = b;
            next.Add(new BookRow(buku, StatusSticker.DariBuku(buku),
                new[] { (buku.Penulis, LineStyle.Muted), ($"Rak {buku.LokasiRak}", LineStyle.Small), ("Lihat buku ↗", LineStyle.Link) },
                nw, onLink: () => Ctx.Navigate("DETAIL", buku), coverSize: new Size(S(68), S(96))));
        }
        col.Add(next);

        col.Add(new InfoBanner("Nggak perlu muter-muter. Kode rak ada di tiap buku. Tinggal cari, ambil, lalu mampir ke petugas.", p.Yellow).WithWidth(width));
    }

    private Control Hero(int width, int height, string nama)
    {
        var p = Theme.Current;
        var hero = new BrutalPanel { Fill = p.Blue, Size = new Size(width, height), ContentPadding = new Padding(S(26)) };
        var col = UiKit.Stack(gap: S(10));
        col.Add(UiKit.Text("CERITA BARU NUNGGUIN KAMU ✦", Theme.Fonts.Body(11, bold: true), p.OnBlue)); // kuning di atas biru hanya 4,0:1
        col.Add(UiKit.Text($"Halo, {nama}! 👋", Theme.Fonts.Display(38), p.OnBlue), S(8));
        col.Add(UiKit.Text("Mau ke mana hari ini?\nMulai dari satu halaman dulu.", Theme.Fonts.Body(14), p.OnBlue));
        var btn = new BrutalButton { Text = "Jelajahi katalog", Glyph = "↗", Variant = BrutalVariant.Yellow }.FitText();
        btn.Click += (_, _) => Ctx.Navigate("KATALOG");
        col.Add(btn, S(18));
        col.Location = new Point(hero.Padding.Left, hero.Padding.Top - S(4));
        hero.Controls.Add(col);

        var buku = Ctx.Service.DaftarBuku;
        if (buku.Count >= 2 && width > S(560))
        {
            var c2 = new CoverBox(buku.FirstOrDefault(b => b.KodeBuku == "BK-004") ?? buku[1], new Size(S(96), S(136)));
            var c1 = new CoverBox(buku.FirstOrDefault(b => b.KodeBuku == "BK-002") ?? buku[0], new Size(S(96), S(136)));
            c2.Location = new Point(width - S(150), S(70));
            c1.Location = new Point(c2.Left - S(70), S(46));
            hero.Controls.Add(c2);
            hero.Controls.Add(c1);
            c1.BringToFront();
            var spark = UiKit.Text("✦", Theme.Fonts.Body(34, bold: true), p.Yellow);
            spark.Location = new Point(width - S(70), S(22));
            hero.Controls.Add(spark);
        }
        return hero;
    }
}
