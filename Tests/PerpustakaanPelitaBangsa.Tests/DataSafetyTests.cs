namespace PerpustakaanPelitaBangsa.Tests;

/// <summary>
/// Audit F-01/F-02/F-03: hapus buku tidak boleh menghapus riwayat, dan kegagalan database
/// harus menggagalkan operasi (data di memori kembali seperti semula), bukan diam-diam pindah ke file.
/// </summary>
public class DataSafetyTests
{
    private static readonly DateTime Hari = new(2026, 11, 26);

    private static (PerpustakaanService Svc, ProfilPengguna Nadia) Buat()
    {
        var demo = DemoData.Buat(Hari);
        var siswa = demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList();
        var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, siswa) { HariIni = () => Hari };
        return (svc, siswa.Single(s => s.Nis == "11302"));
    }

    private static void DbGagal(PerpustakaanService svc)
    {
        svc.DatabaseAktif = true;
        svc.SimpanDb = (_, _) => throw new InvalidOperationException("koneksi putus");
    }

    [Fact]
    public void HapusBuku_YangPunyaRiwayat_Ditolak()
    {
        var (svc, _) = Buat();
        var dihapus = new List<string>();
        svc.DatabaseAktif = true;
        svc.HapusBukuDb = dihapus.Add;

        var res = svc.HapusBukuAman("BK-004"); // tersedia, tapi punya riwayat TRX-002 dan TRX-004

        Assert.False(res.Sukses);
        Assert.Contains("riwayat", res.Pesan);
        Assert.Contains(svc.DaftarBuku, b => b.KodeBuku == "BK-004");
        Assert.Empty(dihapus);
    }

    [Fact]
    public void HapusBuku_SaatDbGagal_BukuTetapAda()
    {
        var (svc, _) = Buat();
        svc.DatabaseAktif = true;
        svc.HapusBukuDb = _ => throw new InvalidOperationException("koneksi putus");

        var res = svc.HapusBukuAman("BK-009");

        Assert.False(res.Sukses);
        Assert.Contains(svc.DaftarBuku, b => b.KodeBuku == "BK-009");
        Assert.True(svc.DatabaseAktif);
    }

    [Fact]
    public void Pinjam_SaatDbAktif_HanyaBarisYangBerubahDisimpanSekaligus()
    {
        var (svc, nadia) = Buat();
        var panggilan = new List<(int Buku, int Trx)>();
        svc.DatabaseAktif = true;
        svc.SimpanDb = (b, t) => panggilan.Add((b.Count, t.Count));

        var res = svc.PinjamBuku("BK-009", nadia);

        Assert.True(res.Sukses, res.Pesan);
        Assert.Equal(new[] { (1, 1) }, panggilan);
    }

    [Fact]
    public void Pinjam_SaatDbGagal_DitolakDanDataTidakBerubah()
    {
        var (svc, nadia) = Buat();
        int jumlahTrx = svc.DaftarTransaksi.Count;
        DbGagal(svc);

        var res = svc.PinjamBuku("BK-009", nadia);

        Assert.False(res.Sukses);
        Assert.Contains("database", res.Pesan);
        Assert.DoesNotContain("koneksi putus", res.Pesan); // detail teknis hanya di error.log (audit S-03)
        Assert.True(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-009").Tersedia);
        Assert.Equal(jumlahTrx, svc.DaftarTransaksi.Count);
        Assert.True(svc.DatabaseAktif);
    }

    [Fact]
    public void Kembali_MenyimpanKondisiBuku()
    {
        var (svc, _) = Buat();
        var res = svc.KembalikanBuku("BK-001", "Rusak ringan");
        Assert.True(res.Sukses, res.Pesan);
        Assert.Equal("Rusak ringan", svc.DaftarTransaksi.Single(t => t.IdTransaksi == "TRX-003").KondisiKembali);
    }

    [Fact]
    public void Kembali_SaatDbGagal_PinjamanTetapAktif()
    {
        var (svc, _) = Buat();
        DbGagal(svc);

        var res = svc.KembalikanBuku("BK-001", "Rusak berat");

        Assert.False(res.Sukses);
        var trx = svc.DaftarTransaksi.Single(t => t.IdTransaksi == "TRX-003");
        Assert.Equal("Dipinjam", trx.StatusPeminjaman);
        Assert.Equal("-", trx.TanggalKembali);
        Assert.Equal("", trx.KondisiKembali);
        Assert.False(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-001").Tersedia);
    }

    [Fact]
    public void Ubah_SaatDbGagal_DataLamaKembali()
    {
        var (svc, _) = Buat();
        DbGagal(svc);

        var res = svc.UbahBuku("BK-009", "Judul Baru", "Penulis Baru", "X-01", "Umum", "2001");

        Assert.False(res.Sukses);
        var b = svc.DaftarBuku.Single(x => x.KodeBuku == "BK-009");
        Assert.Equal("Sejarah Indonesia Modern", b.Judul);
        Assert.Equal("M.C. Ricklefs", b.Penulis);
    }

    // Audit F-04/F-05: validasi di service, bukan hanya di dialog.
    [Theory]
    [InlineData("BK-099", "Judul", "Penulis", "N-01", "Fiksi|Baru", "2020")]
    [InlineData("BK-099", "Judul", "", "N-01", "Umum", "2020")]
    [InlineData("BK-099", "Judul", "Penulis", "", "Umum", "2020")]
    [InlineData("BK-099", "Judul", "Penulis", "N-01", "Umum", "20|20")]
    public void Tambah_DataTidakValid_Ditolak(string kode, string judul, string penulis, string rak, string kategori, string tahun)
    {
        var (svc, _) = Buat();
        var res = svc.TambahBuku(new Buku(kode, judul, penulis, rak, true, kategori, tahun));
        Assert.False(res.Sukses);
        Assert.DoesNotContain(svc.DaftarBuku, b => b.KodeBuku == "BK-099");
    }

    [Theory]
    [InlineData("", "Penulis", "N-01", "Umum")]
    [InlineData("Judul", "Penulis", "N-01", "Umum|X")]
    public void Ubah_DataTidakValid_DitolakDanTidakBerubah(string judul, string penulis, string rak, string kategori)
    {
        var (svc, _) = Buat();
        var res = svc.UbahBuku("BK-009", judul, penulis, rak, kategori, "2008");
        Assert.False(res.Sukses);
        var b = svc.DaftarBuku.Single(x => x.KodeBuku == "BK-009");
        Assert.Equal("Sejarah Indonesia Modern", b.Judul);
        Assert.Equal("Sejarah", b.Kategori);
    }

    [Fact]
    public void Tambah_SaatDbGagal_BukuTidakMasuk()
    {
        var (svc, _) = Buat();
        DbGagal(svc);

        var res = svc.TambahBuku(new Buku("BK-099", "Buku Uji", "Penulis", "N-01", true, "Umum", "2020"));

        Assert.False(res.Sukses);
        Assert.DoesNotContain(svc.DaftarBuku, b => b.KodeBuku == "BK-099");
    }
}
