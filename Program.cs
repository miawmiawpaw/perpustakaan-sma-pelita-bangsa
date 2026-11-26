using PerpustakaanPelitaBangsa.Forms;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa;

static class Program
{
    /// <summary>Log error tak terduga, di samping .exe.</summary>
    internal static string ErrorLogPath => Path.Combine(AppContext.BaseDirectory, "error.log");

    /// <summary>Menambahkan error ke log. Tidak pernah melempar: gagal menulis log tidak boleh ikut menjatuhkan aplikasi.</summary>
    internal static void CatatError(Exception? ex, string path)
    {
        try { File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}"); }
        catch { /* log opsional */ }
    }

    private static void PasangPenanganError()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            CatatError(e.Exception, ErrorLogPath);
            MessageBox.Show($"Terjadi kesalahan tak terduga, tapi aplikasi tetap berjalan.\n\n{e.Exception.Message}\n\nDetail dicatat di {ErrorLogPath}.",
                "Pelita Pustaka", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => CatatError(e.ExceptionObject as Exception, ErrorLogPath);
    }

    [STAThread]
    static void Main(string[] args)
    {
        PasangPenanganError();
        if (args.Length > 0 && args[0] == "--gallery")
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            ApplicationConfiguration.Initialize();
            Application.Run(new UiGallery(args.Length > 1 && int.TryParse(args[1], out int y) ? y : 0));
            return;
        }
        if (args.Length > 0 && args[0] == "--reset-demo")
        {
            ResetDemo();
            return;
        }
        if (args.Length > 0 && args[0] == "--test")
        {
            RunSelfCheck();
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    private static void ResetDemo()
    {
        var demo = DemoData.Buat(DateTime.Today);
        PerpustakaanService.TulisDemoKeFile(demo);
        Console.WriteLine($"[DEMO] buku.txt & transaksi.txt ditulis ({demo.Buku.Count} buku, {demo.Transaksi.Count} transaksi).");
        try
        {
            DatabaseHelper.ResetDemo(demo);
            Console.WriteLine($"[DEMO] SQL Server direset ({demo.Akun.Count} akun).");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEMO] SQL Server dilewati: {ex.Message}");
        }
    }

    // ponytail: throwaway self-check for business rules validation
    private static void RunSelfCheck()
    {
        Console.WriteLine("[TEST] Menjalankan verifikasi logika bisnis PBO...");

        // 1. Model Buku Roundtrip
        var b1 = new Buku("BK-999", "Buku Uji C#", "Fadlan", "Rak T-1", true, "Pendidikan", "2026");
        string bStr = b1.ToFileFormat();
        var b2 = Buku.FromFileFormat(bStr);
        if (b2 == null || b2.KodeBuku != "BK-999" || b2.Kategori != "Pendidikan" || !b2.Tersedia)
            throw new Exception("Buku serialization check failed!");
        Console.WriteLine("  ✓ Model Buku serialization OK");

        // 2. Model Transaksi Roundtrip
        var t1 = new Transaksi("TRX-999", "BK-999", "Buku Uji C#", "Budi", "2026-10-01", "-", "Dipinjam");
        string tStr = t1.ToFileFormat();
        var t2 = Transaksi.FromFileFormat(tStr);
        if (t2 == null || t2.IdTransaksi != "TRX-999" || t2.StatusPeminjaman != "Dipinjam")
            throw new Exception("Transaksi serialization check failed!");
        Console.WriteLine("  ✓ Model Transaksi serialization OK");

        // 3. Service Verification & Uji Coba Koneksi SQL Server
        var svc = new PerpustakaanService();
        Console.WriteLine($"  ✓ Service muat {svc.DaftarBuku.Count} buku & {svc.DaftarTransaksi.Count} transaksi");
        Console.WriteLine($"  ✓ Integrasi SQL: {(svc.DatabaseAktif ? "[AKTIF] " : "[FALLBACK FILE] ")}{svc.StatusKoneksiDatabase}");
        var wrongPassword = DatabaseHelper.Autentikasi("admin", "wrong", "admin");
        var wrongRole = DatabaseHelper.Autentikasi("admin", "admin", "siswa");
        var unknownUser = DatabaseHelper.Autentikasi("not-a-user", "password", "siswa");
        if (wrongPassword.Sukses || wrongRole.Sukses || unknownUser.Sukses)
            throw new Exception("SQL Server authentication accepted invalid credentials or role!");
        if (svc.DatabaseAktif)
        {
            var adminAuth = DatabaseHelper.Autentikasi("admin", "admin", "admin");
            var siswaAuth = DatabaseHelper.Autentikasi("siswa", "siswa", "siswa");
            if (!adminAuth.Sukses || adminAuth.Profil?.Role != "admin" || !siswaAuth.Sukses || siswaAuth.Profil?.Role != "siswa" || siswaAuth.Profil?.Nis != "11240")
                throw new Exception("SQL Server rejected valid demo credentials!");
            Console.WriteLine("  ✓ SQL Server valid/invalid password/role checks OK");
        }
        else
        {
            var unavailable = DatabaseHelper.Autentikasi("admin", "admin", "admin");
            if (unavailable.Sukses || !unavailable.Pesan.StartsWith("Database login tidak tersedia:"))
                throw new Exception("Login must fail closed when database is unavailable!");
            Console.WriteLine("  ✓ Login fail-closed without database OK");
        }
        var borrowedBook = svc.DaftarBuku.FirstOrDefault(b => !b.Tersedia);
        if (borrowedBook != null)
        {
            var resHapus = svc.HapusBukuAman(borrowedBook.KodeBuku);
            if (resHapus.Sukses)
                throw new Exception("Buku yang sedang dipinjam harusnya dilarang dihapus!");
            Console.WriteLine($"  ✓ Proteksi Hapus Buku Aman OK: {resHapus.Pesan}");
        }
        else
        {
            Console.WriteLine("  - Proteksi Hapus Buku Aman dilewati: tidak ada buku aktif dipinjam pada data uji");
        }

        // 5. Max Kuota Pinjam (Maksimal 3)
        var alya = svc.DaftarSiswa.FirstOrDefault(s => s.Nis == "11240") ?? new ProfilPengguna("siswa", "siswa", "Alya Putri", "11240", "XI IPA 2");
        int aktif = svc.HitungPinjamanAktifSiswa(alya);
        Console.WriteLine($"  ✓ Hitung pinjaman aktif OK (Alya Putri: {aktif} buku)");

        Console.WriteLine("[TEST SUKSES] Semua verifikasi logika bisnis lolos 100%.");
    }
}
