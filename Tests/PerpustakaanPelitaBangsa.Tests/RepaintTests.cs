using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;
using PerpustakaanPelitaBangsa.Forms.Views;

namespace PerpustakaanPelitaBangsa.Tests;

[Collection("ThemeStatic")]
public class RepaintTests
{
    private static IEnumerable<Control> Semua(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Semua(x)));

    /// <summary>
    /// Bug: setelah layar dibangun ulang (resize, ganti filter/tab), sel tabel tingginya 0 sehingga isinya hilang,
    /// dan label header berlatar putih di atas pita lavender.
    /// </summary>
    [Fact]
    public void Laporan_SetelahRebuild_SelTabelTerlihatDanHeaderLavender()
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                Theme.Scale = 1f;
                var demo = DemoData.Buat(DateTime.Today);
                var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList());
                var prof = demo.Akun.Select(a => a.Profil).First(p => p.Role == "admin");
                using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), Size = new Size(1300, 1000), ShowInTaskbar = false, Opacity = 0.01, BackColor = Theme.Current.Page };
                var ctx = new AppSession(svc, new Pustakawan(prof.Username, prof.NamaLengkap, svc.DaftarBuku, svc.DaftarTransaksi), prof, (_, _) => { }, () => { }, form);
                var ws = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
                form.Controls.Add(ws);
                var view = new LaporanView { TargetWidth = 1200 };
                ws.Controls.Add(view);
                view.Tampilkan(ctx, null);
                form.Show();
                view.TargetWidth = 1100;
                view.Rebuild();

                var table = Semua(view).OfType<BrutalTable>().Single();
                foreach (var row in table.Rows)
                    foreach (var cell in row)
                        Assert.True(cell.Height > 0 && cell.Controls.Cast<Control>().All(c => c.Bottom <= cell.Height),
                            $"sel '{cell.Controls.Cast<Control>().FirstOrDefault()?.Text}' tinggi {cell.Height}");
                var header = table.Controls.Cast<Control>().Take(6).ToList();
                Assert.All(header, h => Assert.Equal(Theme.Current.Lavender, h.BackColor));
            }
            catch (Exception e) { ex = e; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (ex != null) throw new Exception("Gagal di thread UI", ex);
    }

    /// <summary>
    /// Kelap-kelip saat scroll/pindah halaman berasal dari label & panel transparan yang memaksa kartu induknya
    /// menggambar ulang sekali per anak. Satu refresh seharusnya cukup menggambar tiap kartu sekali.
    /// </summary>
    [Fact]
    public void Beranda_TiapKartuDigambarSekaliPerRefresh()
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                Theme.Scale = 1f;
                var demo = DemoData.Buat(DateTime.Today);
                var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList());
                var prof = demo.Akun.Select(a => a.Profil).First(p => p.Nis == "11240");
                using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), Size = new Size(1300, 1000), ShowInTaskbar = false, Opacity = 0.01, BackColor = Theme.Current.Page };
                var ctx = new AppSession(svc, new Siswa(prof.Username, prof.NamaLengkap, prof.Nis, prof.Kelas, svc.DaftarBuku, svc.DaftarTransaksi), prof, (_, _) => { }, () => { }, form);
                var ws = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Current.Page };
                form.Controls.Add(ws);
                var view = new BerandaView { TargetWidth = 1200 };
                ws.Controls.Add(view);
                view.Tampilkan(ctx, null);
                form.Show();
                form.Refresh();

                var hitung = new Dictionary<BrutalPanel, int>();
                foreach (var p in Semua(view).OfType<BrutalPanel>())
                {
                    hitung[p] = 0;
                    p.Paint += (_, _) => hitung[p]++;
                }
                form.Refresh();
                Assert.True(hitung.Values.Sum() > 0, "tidak ada kartu yang tergambar; test tidak valid");
                var parah = hitung.Where(kv => kv.Value > 1).Select(kv => $"{kv.Key.GetType().Name}×{kv.Value}").ToList();
                Assert.True(parah.Count == 0, "kartu digambar berkali-kali: " + string.Join(", ", parah.Take(8)));
            }
            catch (Exception e) { ex = e; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (ex != null) throw new Exception("Gagal di thread UI", ex);
    }
}
