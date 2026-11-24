using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;
using PerpustakaanPelitaBangsa.Forms.Views;

namespace PerpustakaanPelitaBangsa.Tests;

[Collection("ThemeStatic")]
public class ReviewFixTests
{
    private static void Sta(Action a)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { a(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (ex != null) throw new Exception("Gagal di thread UI", ex);
    }

    private static IEnumerable<Control> Semua(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Semua(x)));

    [Fact]
    public void Tabel_SelTidakMelewatiKolomBerikutnya()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var demo = DemoData.Buat(DateTime.Today);
            var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList());
            // Judul panjang (BK-007) supaya kolom Buku pasti sempit.
            svc.DaftarTransaksi.Add(new Transaksi("TRX-099", "BK-007", "Algoritma dan Pemrograman Java", "Nadia Azzahra Putri Kusumawardhani", "2026-11-01", "2026-11-05", "Dikembalikan", "11302"));
            var prof = demo.Akun.First(a => a.Profil.Role == "admin").Profil;
            var ctx = new AppSession(svc, new Pustakawan("admin", "Bu Rani", svc.DaftarBuku, svc.DaftarTransaksi), prof, (_, _) => { }, () => { }, new Panel());
            using var v = new LaporanView { TargetWidth = 700 };
            v.Tampilkan(ctx, null);
            var table = Semua(v).OfType<BrutalTable>().Single();
            foreach (var row in table.Rows)
                for (int i = 0; i < row.Length - 1; i++)
                    Assert.True(row[i].Right <= row[i + 1].Left, $"sel {i} kanan={row[i].Right} > sel {i + 1} kiri={row[i + 1].Left}");
        });
    }

    [Fact]
    public void Sidebar_NamaPanjangTidakKeluarKartu()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            string nama = "Raden Ajeng Nadia Azzahra Putri Kusumawardhani Wijayakusuma";
            var prof = new ProfilPengguna("x", "siswa", nama, "11302", "X IPA 1");
            using var sb = new Sidebar(new Siswa("x", nama, "11302", "X IPA 1", new(), new()), prof) { Height = 900 };
            sb.PerformLayout();
            int batas = Theme.Metrics.SidebarWidth - Theme.Metrics.Padding + 2;
            foreach (var l in Semua(sb).OfType<Label>())
            {
                int kanan = l.Right;
                for (var p = l.Parent; p != null && p != sb; p = p.Parent) kanan += p.Left;
                Assert.True(kanan <= batas, $"'{l.Text}' kanan={kanan} > {batas}");
            }
        });
    }

    [Fact]
    public void MemberCard_NamaPanjangTidakKeluarKartu()
    {
        Sta(() =>
        {
            Theme.Scale = 1f;
            var prof = new ProfilPengguna("x", "siswa", "Raden Ajeng Nadia Azzahra Putri Kusumawardhani", "11302", "X IPA 1");
            using var card = new MemberCard(prof, 260, 190);
            foreach (var l in Semua(card).OfType<Label>())
                Assert.True(l.Right <= 260 - Theme.Metrics.Shadow, $"'{l.Text}' kanan={l.Right}");
        });
    }

    [Fact]
    public void HapusBuku_SaatDbAktif_IkutHapusDariDatabase()
    {
        var demo = DemoData.Buat(DateTime.Today);
        var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, new List<ProfilPengguna>());
        var dihapus = new List<string>();
        svc.DatabaseAktif = true;
        svc.HapusBukuDb = kode => dihapus.Add(kode);
        var res = svc.HapusBukuAman("BK-009");
        Assert.True(res.Sukses, res.Pesan);
        Assert.Equal(new[] { "BK-009" }, dihapus);
    }

    [Fact]
    public void AkunDemo_HanyaDiseedSaatTabelKosong()
    {
        var demo = DemoData.Buat(DateTime.Today);
        Assert.Equal(demo.Akun.Count, DatabaseHelper.AkunDemoUntukSeed(0, demo).Count);
        Assert.Empty(DatabaseHelper.AkunDemoUntukSeed(3, demo));
    }
}
