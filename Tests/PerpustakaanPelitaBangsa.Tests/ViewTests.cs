using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;
using PerpustakaanPelitaBangsa.Forms.Views;

namespace PerpustakaanPelitaBangsa.Tests;

[Collection("ThemeStatic")]
public class ViewTests
{
    private static readonly DateTime Hari = DateTime.Today;

    private static void Sta(Action a)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { a(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (ex != null) throw new Exception("Gagal di thread UI", ex);
    }

    private static (AppSession Ctx, PerpustakaanService Svc) Sesi(string role, bool dbMati = false)
    {
        var demo = DemoData.Buat(Hari);
        var siswa = dbMati ? new List<ProfilPengguna>() : demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList();
        var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, siswa);
        var prof = demo.Akun.Select(a => a.Profil).First(p => role == "admin" ? p.Role == "admin" : p.Nis == "11240");
        Pengguna user = role == "admin"
            ? new Pustakawan(prof.Username, prof.NamaLengkap, svc.DaftarBuku, svc.DaftarTransaksi)
            : new Siswa(prof.Username, prof.NamaLengkap, prof.Nis, prof.Kelas, svc.DaftarBuku, svc.DaftarTransaksi);
        var host = new Panel { Size = new Size(1600, 1000) };
        return (new AppSession(svc, user, prof, (_, _) => { }, () => { }, host), svc);
    }

    private static IEnumerable<Control> Semua(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Semua(x)));

    private static int KananAbsolut(Control c, Control akar)
    {
        int x = c.Right;
        for (var p = c.Parent; p != null && p != akar; p = p.Parent) x += p.Left;
        return x;
    }

    private static AppView Buat(string key, AppSession ctx, object? arg, int width)
    {
        AppView v = key switch
        {
            "BERANDA" => new BerandaView(), "KATALOG" => new KatalogView(), "DETAIL" => new DetailBukuView(),
            "PINJAMANKU" => new PinjamankuView(), "PROFIL" => new ProfilView(), "SIRKULASI" => new SirkulasiView(),
            "SISWA" => new SiswaView(), _ => new LaporanView(),
        };
        v.TargetWidth = width;
        v.Tampilkan(ctx, arg);
        return v;
    }

    /// <summary>Kembali dari Detail ke Katalog: pencarian dan filter tidak hilang (view baru, sesi sama).</summary>
    [Fact]
    public void Katalog_FilterTetapSaatDibukaLagi()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, _) = Sesi("siswa");
            using (Buat("KATALOG", ctx, "Bumi", 1100)) { }
            using var lagi = Buat("KATALOG", ctx, null, 1100);
            Assert.Equal("Bumi", Semua(lagi).OfType<BrutalTextBox>().First().Text);
            Assert.Contains(Semua(lagi).OfType<Label>(), l => l.Text == "Menampilkan 1 dari 1 buku");
        });
    }

    /// <summary>Klik di mana pun pada kartu buku (judul, sampul, teks) membuka detail, bukan hanya di pinggirnya.</summary>
    [Fact]
    public void KartuBuku_KlikIsiKartuMembukaDetail()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var buku = DemoData.Buat(Hari).Buku[0];
            using var card = new BookCard(buku, 300);
            int dibuka = 0;
            card.LihatBuku += _ => dibuka++;
            var klik = typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            var isi = Semua(card).Where(c => c is not BrutalButton && Semua(card).OfType<BrutalButton>().All(b => !Semua(b).Contains(c))).ToList();
            foreach (var c in isi) klik.Invoke(c, new object[] { EventArgs.Empty });
            Assert.Equal(isi.Count, dibuka);
        });
    }

    /// <summary>Meja sirkulasi tanpa mouse: hasil tunggal langsung terpilih, lalu tombol Catat aktif.</summary>
    [Fact]
    public void Sirkulasi_HasilTunggalLangsungTerpilih()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, _) = Sesi("admin");
            using var v = Buat("SIRKULASI", ctx, null, 1200);
            BrutalTextBox Kotak(string placeholder) => Semua(v).OfType<BrutalTextBox>().Single(t => t.Inner.PlaceholderText == placeholder);

            var siswa = Kotak("11240 — Alya Putri");
            siswa.Text = "11302"; // pindai kartu Nadia
            siswa.Submit();
            Assert.Contains(Semua(v).OfType<Label>(), l => l.Text == "Nadia Azzahra");

            var buku = Kotak("Bumi / BK-002");
            buku.Text = "BK-009";
            buku.Submit();
            Assert.Contains(Semua(v).OfType<BrutalButton>(), b => b.Text == "Catat peminjaman" && b.Enabled);
        });
    }

    /// <summary>Audit F-10: siswa yang sedang meminjam buku itu tidak disebut "siswa lain".</summary>
    [Fact]
    public void Detail_BukuYangSedangKitaPinjam_BukanSiswaLain()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, svc) = Sesi("siswa"); // Alya, NIS 11240, meminjam BK-001
            using var v = Buat("DETAIL", ctx, svc.DaftarBuku.Single(b => b.KodeBuku == "BK-001"), 1100);
            var teks = Semua(v).Select(c => c.Text).ToList();
            Assert.DoesNotContain(teks, t => t.Contains("siswa lain"));
            Assert.Contains(Semua(v).OfType<BrutalButton>(), b => b.Text.Contains("kamu pinjam") && b.Enabled);

            using var lain = Buat("DETAIL", ctx, svc.DaftarBuku.Single(b => b.KodeBuku == "BK-005"), 1100); // dipinjam Raka
            Assert.Contains(Semua(lain).OfType<BrutalButton>(), b => b.Text.Contains("siswa lain") && !b.Enabled);
        });
    }

    /// <summary>Audit U-02: banner tanpa ikon memakai seluruh lebar untuk teksnya.</summary>
    [Fact]
    public void Banner_TanpaIkon_TeksSelebarBanner()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            using var b = new InfoBanner("Teks panjang yang perlu dibungkus mengikuti lebar banner.", Color.Yellow, null, "Judul", flat: true).WithWidth(200);
            int lebarTeks = b.Body.Controls.OfType<Label>().Max(l => l.MaximumSize.Width);
            Assert.Equal(200 - b.Padding.Horizontal, lebarTeks);
        });
    }

    /// <summary>Audit A-01/A-02: teks yang bisa diklik harus bisa dicapai dengan Tab (LinkLabel), bukan Label biasa.</summary>
    [Theory]
    [InlineData("siswa", "BERANDA"), InlineData("siswa", "KATALOG"), InlineData("siswa", "DETAIL"), InlineData("siswa", "PINJAMANKU"), InlineData("siswa", "PROFIL")]
    [InlineData("admin", "SIRKULASI"), InlineData("admin", "KATALOG"), InlineData("admin", "DETAIL"), InlineData("admin", "SISWA"), InlineData("admin", "LAPORAN")]
    public void Layar_TeksYangBisaDiklikBisaDifokus(string role, string key)
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, svc) = Sesi(role);
            using var v = Buat(key, ctx, key == "DETAIL" ? svc.DaftarBuku[0] : null, 1100);
            using var sb = new Sidebar(ctx.User, ctx.Profil) { Height = 900 };
            // Isi BookCard dikecualikan: klik kartu hanya pintasan mouse, keyboard memakai tombol "Lihat buku" di kartu itu.
            static bool DalamKartu(Control c) { for (var p = c.Parent; p != null; p = p.Parent) if (p is BookCard) return true; return false; }
            var bukanTab = Semua(v).Concat(Semua(sb))
                .Where(c => c is Label && c is not LinkLabel && c.Cursor == Cursors.Hand && !DalamKartu(c))
                .Select(c => c.Text).ToList();
            Assert.Empty(bukanTab);
            Assert.All(Semua(v).Concat(Semua(sb)).OfType<LinkLabel>(), l => Assert.True(l.TabStop, l.Text));
        });
    }

    [Theory]
    [InlineData("siswa", "BERANDA"), InlineData("siswa", "KATALOG"), InlineData("siswa", "DETAIL"), InlineData("siswa", "PINJAMANKU"), InlineData("siswa", "PROFIL")]
    [InlineData("admin", "SIRKULASI"), InlineData("admin", "KATALOG"), InlineData("admin", "DETAIL"), InlineData("admin", "SISWA"), InlineData("admin", "LAPORAN")]
    public void Layar_TidakMelewatiLebar(string role, string key)
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            foreach (int width in new[] { 700, 1400 })
            {
                var (ctx, svc) = Sesi(role);
                object? arg = key == "DETAIL" ? svc.DaftarBuku.First(b => b.KodeBuku == "BK-007") : null;
                using var v = Buat(key, ctx, arg, width);
                var lewat = Semua(v).Where(c => c.Visible && KananAbsolut(c, v) > width + Theme.Metrics.ShadowHover + 2)
                    .Select(c => $"{c.GetType().Name} '{c.Text}' kanan={KananAbsolut(c, v)}").ToList();
                Assert.True(lewat.Count == 0, $"{key} @ {width}: " + string.Join("; ", lewat.Take(5)));
            }
        });
    }

    private static int Jumlah(string key) => key == "SISWA" ? 30 : DemoData.Buat(Hari).Transaksi.Count;

    [Theory]
    [InlineData("SISWA", "siswa")]
    [InlineData("LAPORAN", "transaksi")]
    public void TabelPanjang_Per10Data_BisaKeHalamanBerikutnya(string key, string satuan)
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, _) = Sesi("admin");
            using var v = Buat(key, ctx, null, 1200);
            Assert.Contains(Semua(v).OfType<Label>(), l => l.Text.StartsWith($"1–10 dari {Jumlah(key)} {satuan}") || l.Text.StartsWith($"Menampilkan 1–10 dari {Jumlah(key)} {satuan}"));
            Semua(v).OfType<BrutalButton>().Single(b => b.AccessibleName == "Halaman berikutnya").PerformClick();
            Assert.Contains(Semua(v).OfType<Label>(), l => l.Text.Contains($"11–20 dari {Jumlah(key)} {satuan}"));
            Assert.Equal(Paginasi.HalamanMaks(Jumlah(key), 10) + 1, Semua(v).OfType<BrutalButton>().Count(b => b.AccessibleName is { } n && n.StartsWith("Halaman ") && char.IsDigit(n[^1])));
        });
    }

    [Fact]
    public void Sirkulasi_CatatPeminjaman_LewatUI()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, svc) = Sesi("admin");
            int awal = svc.DaftarTransaksi.Count;
            using var v = Buat("SIRKULASI", ctx, null, 1200);

            BrutalTextBox Input(string placeholder) => Semua(v).OfType<BrutalTextBox>().Single(t => t.Inner.PlaceholderText == placeholder);
            BrutalButton Tombol(string prefix) => Semua(v).OfType<BrutalButton>().First(b => b.Text.StartsWith(prefix));

            var cariSiswa = Input("11240 — Alya Putri");
            cariSiswa.Text = "a"; // banyak hasil: pilih lewat klik
            cariSiswa.Submit();
            Tombol("Bima Pratama ·").PerformClick();

            var cariBuku = Input("Bumi / BK-002");
            cariBuku.Text = "Pulang"; // satu hasil: langsung terpilih
            cariBuku.Submit();

            var catat = Tombol("Catat peminjaman");
            Assert.True(catat.Enabled);
            catat.PerformClick();

            Assert.Equal(awal + 1, svc.DaftarTransaksi.Count);
            var baru = svc.DaftarTransaksi.Last();
            Assert.Equal("11261", baru.NisPeminjam);
            Assert.Equal("BK-006", baru.KodeBuku);
            Assert.False(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-006").Tersedia);
        });
    }

    [Fact]
    public void Sirkulasi_CatatPengembalian_DendaTelat()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, svc) = Sesi("admin");
            using var v = Buat("SIRKULASI", ctx, null, 1200);
            Semua(v).OfType<BrutalButton>().First(b => b.Text.StartsWith("Laskar Pelangi · Alya Putri")).PerformClick();
            Semua(v).OfType<BrutalButton>().First(b => b.Text == "Catat pengembalian").PerformClick();
            var t = svc.DaftarTransaksi.Single(x => x.IdTransaksi == "TRX-003");
            Assert.True(t.Denda > 0);
            Assert.True(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-001").Tersedia);
        });
    }

    [Fact]
    public void Sirkulasi_DbMati_TampilPesan()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, _) = Sesi("admin", dbMati: true);
            using var v = Buat("SIRKULASI", ctx, null, 1200);
            Assert.Contains(Semua(v).OfType<Label>(), l => l.Text.Contains("Data siswa butuh koneksi database"));
            using var s = Buat("SISWA", ctx, null, 1200);
            Assert.Contains(Semua(s).OfType<Label>(), l => l.Text.Contains("Data siswa butuh koneksi database"));
        });
    }

    [Fact]
    public void Detail_SiswaTidakPunyaAksiTulis()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var (ctx, svc) = Sesi("siswa");
            int awal = svc.DaftarTransaksi.Count;
            using var v = Buat("DETAIL", ctx, svc.DaftarBuku.First(b => b.KodeBuku == "BK-006"), 1200);
            Assert.DoesNotContain(Semua(v).OfType<BrutalButton>(), b => b.Text is "Ubah" or "Hapus" or "Pinjamkan");
            Semua(v).OfType<BrutalButton>().First(b => b.Text == "Pinjam buku ini").PerformClick();
            Assert.Equal(awal, svc.DaftarTransaksi.Count);
        });
    }
}
