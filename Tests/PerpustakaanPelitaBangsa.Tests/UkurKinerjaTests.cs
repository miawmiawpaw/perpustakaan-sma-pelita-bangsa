using System.Diagnostics;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;
using PerpustakaanPelitaBangsa.Forms.Views;
using Xunit.Abstractions;

namespace PerpustakaanPelitaBangsa.Tests;

/// <summary>Pengukur waktu bangun dan gambar tiap layar, tanpa menyentuh layar atau jendela lain. Jalan hanya bila PERPUSTAKAAN_UKUR=1.</summary>
[Collection("ThemeStatic")]
public class UkurKinerjaTests(ITestOutputHelper o)
{
    private static IEnumerable<Control> Semua(Control c) => c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Semua(x)));

    private static void Sta(Action a)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { a(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        if (ex != null) throw new Exception("Gagal", ex);
    }

    private static double Ms(Action a, int ulang = 5)
    {
        a(); // pemanasan
        var w = new List<double>();
        for (int i = 0; i < ulang; i++) { var sw = Stopwatch.StartNew(); a(); w.Add(sw.Elapsed.TotalMilliseconds); }
        w.Sort(); return w[w.Count / 2];
    }

    [Fact]
    public void Ukur()
    {
        if (Environment.GetEnvironmentVariable("PERPUSTAKAAN_UKUR") != "1") return;
        Sta(() =>
        {
            foreach (bool gelap in new[] { false, true })
            {
                if (gelap != Theme.IsDark) Theme.Toggle();
                Theme.Scale = 1.5f;
                var demo = DemoData.Buat(DateTime.Today);
                var siswa = demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList();
                var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, siswa);
                var prof = demo.Akun.Select(a => a.Profil).First(p => p.Role == "admin");
                var user = new Pustakawan(prof.Username, prof.NamaLengkap, svc.DaftarBuku, svc.DaftarTransaksi);
                var ctx = new AppSession(svc, user, prof, (_, _) => { }, () => { }, new Panel { Size = new Size(1600, 1000) });
                o.WriteLine($"=== {(gelap ? "GELAP" : "TERANG")} skala 1.5 lebar 1400 ===");
                foreach (var key in new[] { "SIRKULASI", "KATALOG", "SISWA", "LAPORAN", "DETAIL" })
                {
                    AppView v = null!;
                    double bangun = Ms(() =>
                    {
                        v?.Dispose();
                        v = key switch { "SIRKULASI" => new SirkulasiView(), "KATALOG" => new KatalogView(), "SISWA" => new SiswaView(), "LAPORAN" => new LaporanView(), _ => new DetailBukuView() };
                        v.TargetWidth = 1400;
                        v.Tampilkan(ctx, key == "DETAIL" ? svc.DaftarBuku[0] : null);
                        UiKit.Solidkan(v);
                    });
                    v.CreateControl();
                    int n = Semua(v).Count();
                    var bmp = new Bitmap(Math.Max(1, v.Width), Math.Max(1, v.Height));
                    double gambar = Ms(() => v.DrawToBitmap(bmp, new Rectangle(0, 0, v.Width, v.Height)));
                    var jenis = Semua(v).GroupBy(c => c.GetType().Name).OrderByDescending(g => g.Count()).Take(4).Select(g => $"{g.Key}×{g.Count()}");
                    o.WriteLine($"{key,-10} bangun {bangun,6:F0} ms | gambar penuh {gambar,6:F0} ms | {v.Width}x{v.Height} px | {n} kontrol ({string.Join(", ", jenis)})");
                    // 5 anak terberat (kedalaman ≤ 3)
                    var kandidat = Semua(v).Where(c => c.Controls.Count > 0 && c.Width > 0 && c.Height > 0 && c.Parent is FlowLayoutPanel).ToList();
                    var berat = kandidat.Select(c =>
                    {
                        var b = new Bitmap(c.Width, c.Height);
                        double t = Ms(() => c.DrawToBitmap(b, new Rectangle(0, 0, c.Width, c.Height)), 3);
                        b.Dispose();
                        return (c, t);
                    }).OrderByDescending(x => x.t).Take(3);
                    foreach (var (c, t) in berat) o.WriteLine($"      terberat: {c.GetType().Name} '{(c.Text.Length > 20 ? c.Text[..20] : c.Text)}' {c.Width}x{c.Height} {t:F1} ms, {Semua(c).Count()} kontrol");
                    if (key == "KATALOG") { var blok = Semua(v).Where(c => c.Parent is FlowLayoutPanel && c.Width > 1300 && c.Height > 1400).OrderByDescending(c => c.Height).First(); var bb = new Bitmap(blok.Width, blok.Height); double a = Ms(() => blok.DrawToBitmap(bb, new Rectangle(0, 0, blok.Width, blok.Height))); foreach (var l in Semua(blok).OfType<Label>()) l.UseCompatibleTextRendering = false; double b2 = Ms(() => blok.DrawToBitmap(bb, new Rectangle(0, 0, blok.Width, blok.Height))); foreach (var l in Semua(blok).OfType<Label>()) l.Visible = false; double c2 = Ms(() => blok.DrawToBitmap(bb, new Rectangle(0, 0, blok.Width, blok.Height))); var sisa = new List<string>(); foreach (var jenisKontrol in new[] { typeof(CoverBox), typeof(BrutalButton), typeof(StatusSticker), typeof(BookCard) }) { foreach (var x in Semua(blok).Where(c => jenisKontrol.IsInstanceOfType(c))) x.Visible = false; sisa.Add($"-{jenisKontrol.Name} {Ms(() => blok.DrawToBitmap(bb, new Rectangle(0, 0, blok.Width, blok.Height))):F0}"); } o.WriteLine($"      UJI blok katalog: awal {a:F0} ms, tanpa label {c2:F0} ms, lalu kumulatif: {string.Join(", ", sisa)}"); }
                    bmp.Dispose(); v.Dispose();
                }
                using var sb = new Sidebar(ctx.User, ctx.Profil) { Height = 900 };
                sb.CreateControl();
                using var sbb = new Bitmap(sb.Width, sb.Height);
                o.WriteLine($"SIDEBAR gambar {Ms(() => sb.DrawToBitmap(sbb, new Rectangle(0, 0, sb.Width, sb.Height))):F0} ms, {Semua(sb).Count()} kontrol");
            }
            if (Theme.IsDark) Theme.Toggle();
            Theme.Scale = 1f;
        });
    }
}
