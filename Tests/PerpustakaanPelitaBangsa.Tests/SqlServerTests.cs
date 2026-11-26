using Microsoft.Data.SqlClient;

namespace PerpustakaanPelitaBangsa.Tests;

/// <summary>
/// Test integrasi SQL Server (audit: jalur SQL belum teruji). Hanya jalan bila env var
/// PERPUSTAKAAN_TEST_SQLSERVER berisi connection string ke database uji yang KOSONG, mis.
/// "Server=.\SQLEXPRESS;Database=pbo_perpustakaan_test;Trusted_Connection=True;TrustServerCertificate=True".
/// Setiap test mereset isi database itu ke data demo, jadi jangan arahkan ke database utama.
/// </summary>
public sealed class SqlFactAttribute : FactAttribute
{
    public const string EnvVar = "PERPUSTAKAAN_TEST_SQLSERVER";

    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvVar)))
            Skip = $"Set {EnvVar} ke database uji kosong untuk menjalankan test SQL Server.";
    }
}

[CollectionDefinition("SqlServer", DisableParallelization = true)]
public class SqlServerCollection { }

[Collection("SqlServer")]
public class SqlServerTests
{
    private static readonly DateTime Hari = DateTime.Today;

    private static DemoData.Paket SiapkanDatabase()
    {
        string cs = Environment.GetEnvironmentVariable(SqlFactAttribute.EnvVar)!;
        string db = new SqlConnectionStringBuilder(cs).InitialCatalog;
        Assert.False(string.IsNullOrEmpty(db) || db.Equals("pbo_perpustakaan", StringComparison.OrdinalIgnoreCase),
            "Test SQL mereset isi database; pakai database uji terpisah, bukan pbo_perpustakaan.");
        Environment.SetEnvironmentVariable("PERPUSTAKAAN_SQLSERVER_CONNECTION", cs);
        var demo = DemoData.Buat(Hari);
        DatabaseHelper.ResetDemo(demo);
        return demo;
    }

    private static PerpustakaanService ServiceDb()
    {
        var svc = new PerpustakaanService();
        Assert.True(svc.DatabaseAktif, svc.StatusKoneksiDatabase);
        return svc;
    }

    [SqlFact]
    public void Login_DenganUsernameAtauNis()
    {
        SiapkanDatabase();
        var nis = DatabaseHelper.Autentikasi("11240", "siswa", "siswa");
        Assert.True(nis.Sukses, nis.Pesan);
        Assert.Equal("siswa", nis.Profil!.Username);
        Assert.True(DatabaseHelper.Autentikasi("siswa", "siswa", "siswa").Sukses);
        Assert.False(DatabaseHelper.Autentikasi("11240", "salah", "siswa").Sukses);
        Assert.False(DatabaseHelper.Autentikasi("11240", "siswa", "admin").Sukses);

        // Audit S-02: user tak dikenal dan password salah mendapat pesan yang sama.
        Assert.Equal(DatabaseHelper.Autentikasi("tidak-ada", "x", "siswa").Pesan, DatabaseHelper.Autentikasi("siswa", "salah", "siswa").Pesan);
    }

    [SqlFact]
    public void AkunDemoBawaan_Terdeteksi()
    {
        SiapkanDatabase();
        Assert.True(ServiceDb().AkunDemoAktif);
    }

    [SqlFact]
    public void PinjamLaluKembali_TersimpanDiDatabase()
    {
        SiapkanDatabase();
        var svc = ServiceDb();
        var nadia = svc.DaftarSiswa.Single(s => s.Nis == "11302");

        var pinjam = svc.PinjamBuku("BK-009", nadia);
        Assert.True(pinjam.Sukses, pinjam.Pesan);
        Assert.False(DatabaseHelper.AmbilSemuaBuku().Single(b => b.KodeBuku == "BK-009").Tersedia);

        var kembali = svc.KembalikanBuku("BK-009", "Rusak ringan");
        Assert.True(kembali.Sukses, kembali.Pesan);

        var trx = DatabaseHelper.AmbilSemuaTransaksi().Single(t => t.IdTransaksi == pinjam.Trx!.IdTransaksi);
        Assert.Equal("Dikembalikan", trx.StatusPeminjaman);
        Assert.Equal("Rusak ringan", trx.KondisiKembali);
        Assert.Equal("11302", trx.NisPeminjam);
        Assert.True(DatabaseHelper.AmbilSemuaBuku().Single(b => b.KodeBuku == "BK-009").Tersedia);
        Assert.True(svc.DatabaseAktif);
    }

    [SqlFact]
    public void HapusBuku_BerRiwayatDitolak_TanpaRiwayatTerhapus()
    {
        var demo = SiapkanDatabase();
        var svc = ServiceDb();
        int riwayatBk004 = demo.Transaksi.Count(t => t.KodeBuku == "BK-004");

        Assert.False(svc.HapusBukuAman("BK-004").Sukses);
        Assert.Equal(riwayatBk004, DatabaseHelper.AmbilSemuaTransaksi().Count(t => t.KodeBuku == "BK-004"));

        Assert.True(svc.HapusBukuAman("BK-009").Sukses);
        Assert.DoesNotContain(DatabaseHelper.AmbilSemuaBuku(), b => b.KodeBuku == "BK-009");

        // Simpan berikutnya tetap ke database (dulu: gagal diam-diam setelah hapus).
        var res = svc.PinjamBuku("BK-006", svc.DaftarSiswa.Single(s => s.Nis == "11302"));
        Assert.True(res.Sukses, res.Pesan);
        Assert.Contains(DatabaseHelper.AmbilSemuaTransaksi(), t => t.IdTransaksi == res.Trx!.IdTransaksi);
    }
}
