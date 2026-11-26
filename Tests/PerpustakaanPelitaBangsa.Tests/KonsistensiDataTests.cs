using System.Globalization;

namespace PerpustakaanPelitaBangsa.Tests;

/// <summary>Audit F-06 (denda angka), F-07 (ketersediaan dari transaksi), F-13 (tanggal tidak tergantung budaya).</summary>
public class KonsistensiDataTests
{
    private static readonly DateTime Hari = new(2026, 11, 26);

    private static PerpustakaanService Buat(Action<DemoData.Paket>? ubah = null)
    {
        var demo = DemoData.Buat(Hari);
        ubah?.Invoke(demo);
        var siswa = demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList();
        return new PerpustakaanService(demo.Buku, demo.Transaksi, siswa) { HariIni = () => Hari };
    }

    [Fact]
    public void Kembali_Telat_DendaDisimpanSebagaiAngka()
    {
        var svc = Buat();
        var res = svc.KembalikanBuku("BK-001"); // TRX-003 dipinjam 10 hari lalu → telat 3 hari
        var trx = svc.DaftarTransaksi.Single(t => t.IdTransaksi == "TRX-003");
        Assert.Equal(3000, res.Denda);
        Assert.Equal(3000, trx.Denda);
        Assert.Equal("Dikembalikan", trx.StatusPeminjaman);
        Assert.Equal(3000, svc.AmbilStatistik().TotalDenda);
    }

    [Fact]
    public void Transaksi_StatusLamaBerdenda_DibacaJadiAngka()
    {
        var t = new Transaksi("TRX-1", "BK-1", "Bumi", "Alya", "2026-11-01", "2026-11-11", "Dikembalikan (Denda: Rp 3.000)", "11240");
        Assert.Equal(3000, t.Denda);
        Assert.Equal("Dikembalikan", t.StatusPeminjaman);
    }

    [Fact]
    public void Transaksi_Roundtrip10Kolom_Denda()
    {
        var t = new Transaksi("TRX-1", "BK-1", "Bumi", "Alya", "2026-11-01", "2026-11-11", "Dikembalikan", "11240") { KondisiKembali = "Baik", Denda = 3000 };
        var baca = Transaksi.FromFileFormat(t.ToFileFormat())!;
        Assert.Equal(3000, baca.Denda);
        Assert.Equal("Baik", baca.KondisiKembali);
    }

    [Fact]
    public void Ketersediaan_DiselaraskanDenganTransaksiAktif()
    {
        var svc = Buat(demo =>
        {
            demo.Buku.Single(b => b.KodeBuku == "BK-001").Tersedia = true;  // sebenarnya sedang dipinjam (TRX-003)
            demo.Buku.Single(b => b.KodeBuku == "BK-009").Tersedia = false; // tidak ada pinjaman aktif
        });
        Assert.False(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-001").Tersedia);
        Assert.True(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-009").Tersedia);
    }

    [Fact]
    public void CatatError_MenambahkanKeLog_DanTidakMelemparSaatGagal()
    {
        string path = Path.Combine(Path.GetTempPath(), $"pelita-{Guid.NewGuid():N}.log");
        try
        {
            Program.CatatError(new InvalidOperationException("uji satu"), path);
            Program.CatatError(new InvalidOperationException("uji dua"), path);
            string isi = File.ReadAllText(path);
            Assert.Contains("uji satu", isi);
            Assert.Contains("uji dua", isi);
            Program.CatatError(new Exception("x"), Path.Combine(path, "tidak", "ada.log")); // folder tidak ada: tidak boleh melempar
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void TulisAtomik_MenggantiIsiTanpaFileSementaraTersisa()
    {
        string path = Path.Combine(Path.GetTempPath(), $"pelita-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(path, "lama");
            PerpustakaanService.TulisAtomik(path, new[] { "baru" });
            Assert.Equal("baru", File.ReadAllText(path).Trim());
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Tanggal_DiBudayaNonGregorian_TetapTahunMasehi()
    {
        var asal = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("th-TH"); // kalender Buddha: 2026 → 2569
            var svc = Buat();
            var nadia = svc.DaftarSiswa.Single(s => s.Nis == "11302");
            var res = svc.PinjamBuku("BK-009", nadia);
            Assert.Equal("2026-11-26", res.Trx!.TanggalPinjam);
            Assert.Equal("2026-11-26", svc.KembalikanBuku("BK-009").Sukses ? svc.DaftarTransaksi.Single(t => t.IdTransaksi == res.Trx.IdTransaksi).TanggalKembali : "");
            Assert.Equal(3, svc.StatistikHariIni(Hari).PinjamHariIni); // TRX-006, TRX-007, dan yang baru
            Assert.Contains(DemoData.Buat(Hari).Transaksi, t => t.TanggalPinjam == "2026-11-26");
        }
        finally { CultureInfo.CurrentCulture = asal; }
    }
}
