namespace PerpustakaanPelitaBangsa.Tests;

public class ServiceTests
{
    private static readonly DateTime Hari = new(2026, 10, 21);

    private static (PerpustakaanService Svc, DemoData.Paket Demo) Buat()
    {
        var demo = DemoData.Buat(Hari);
        var siswa = demo.Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList();
        return (new PerpustakaanService(demo.Buku, demo.Transaksi, siswa) { HariIni = () => Hari }, demo);
    }

    private static ProfilPengguna Siswa(PerpustakaanService svc, string nis) => svc.DaftarSiswa.Single(s => s.Nis == nis);

    [Fact]
    public void Pinjam_SimpanNis()
    {
        var (svc, _) = Buat();
        var bima = Siswa(svc, "11261");
        var hasil = svc.PinjamBuku("BK-006", bima);
        Assert.True(hasil.Sukses, hasil.Pesan);
        Assert.Equal("11261", hasil.Trx!.NisPeminjam);
        Assert.Equal("Bima Pratama", hasil.Trx.NamaPeminjam);
        Assert.False(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-006").Tersedia);
    }

    [Fact]
    public void Pinjam_KuotaPerNis()
    {
        var (svc, _) = Buat();
        var alya = Siswa(svc, "11240"); // sudah 2 aktif
        Assert.True(svc.PinjamBuku("BK-006", alya).Sukses);
        var keempat = svc.PinjamBuku("BK-007", alya);
        Assert.False(keempat.Sukses);
        Assert.Contains("batas maksimal", keempat.Pesan);
    }

    [Fact]
    public void Pinjam_BukuDipinjamDitolak()
    {
        var (svc, _) = Buat();
        var hasil = svc.PinjamBuku("BK-001", Siswa(svc, "11261"));
        Assert.False(hasil.Sukses);
        Assert.Null(hasil.Trx);
    }

    [Fact]
    public void PinjamanSiswa_FallbackNamaUntukBarisLama()
    {
        var (svc, _) = Buat();
        svc.DaftarTransaksi.Add(new Transaksi("TRX-OLD", "BK-009", "Sejarah Indonesia Modern", "Alya Putri", "2026-09-01", "2026-09-05", "Dikembalikan"));
        var alya = Siswa(svc, "11240");
        Assert.Contains(svc.PinjamanSiswa(alya), t => t.IdTransaksi == "TRX-OLD");
        Assert.DoesNotContain(svc.PinjamanSiswa(Siswa(svc, "11261")), t => t.IdTransaksi == "TRX-OLD");
    }

    [Fact]
    public void PinjamanSiswa_TerbaruDulu()
    {
        var (svc, _) = Buat();
        var list = svc.PinjamanSiswa(Siswa(svc, "11240")).ToList();
        Assert.Equal("TRX-006", list.First().IdTransaksi);
        Assert.Equal("TRX-001", list.Last().IdTransaksi);
    }

    [Fact]
    public void StatistikSiswa_Alya()
    {
        var (svc, _) = Buat();
        Assert.Equal((2, 1, 2), svc.StatistikSiswa(Siswa(svc, "11240"), Hari));
    }

    [Fact]
    public void StatistikSiswa_TanpaPinjaman_SemuaNol()
    {
        var (svc, _) = Buat();
        svc.DaftarTransaksi.RemoveAll(t => t.NisPeminjam == "11189");
        Assert.Equal((0, 0, 0), svc.StatistikSiswa(Siswa(svc, "11189"), Hari));
    }

    [Fact]
    public void StatistikHariIni_Demo() =>
        Assert.Equal((2, 1, 6), Buat().Svc.StatistikHariIni(Hari));

    [Fact]
    public void CariSiswa_ByNisDanNama()
    {
        var (svc, _) = Buat();
        Assert.Equal("Alya Putri", svc.CariSiswa("1124").Single().NamaLengkap);
        Assert.Equal("Bima Pratama", svc.CariSiswa("bima").Single().NamaLengkap);
        Assert.Equal(30, svc.CariSiswa("").Count());
    }

    [Fact]
    public void DataSiswa_KosongSaatDbMati()
    {
        var demo = DemoData.Buat(Hari);
        var svc = new PerpustakaanService(demo.Buku, demo.Transaksi, new List<ProfilPengguna>());
        Assert.False(svc.DataSiswaTersedia);
        Assert.Empty(svc.CariSiswa(""));
    }

    [Fact]
    public void CariPinjamanAktif_ByNisAtauJudul()
    {
        var (svc, _) = Buat();
        Assert.Equal(new[] { "TRX-003", "TRX-006" }, svc.CariPinjamanAktif("11240").Select(t => t.IdTransaksi).OrderBy(x => x));
        Assert.Equal("TRX-003", svc.CariPinjamanAktif("laskar").Single().IdTransaksi);
    }

    [Fact]
    public void Kembalikan_TelatTigaHari_Denda3000()
    {
        var (svc, _) = Buat();
        var hasil = svc.KembalikanBuku("BK-001");
        Assert.True(hasil.Sukses);
        Assert.Equal(3000, hasil.Denda);
        Assert.True(svc.DaftarBuku.Single(b => b.KodeBuku == "BK-001").Tersedia);
    }

    [Fact]
    public void CariBuku_FilterTersedia()
    {
        var (svc, _) = Buat();
        var tersedia = svc.CariBuku("", null, true, null).Select(b => b.KodeBuku).ToList();
        Assert.DoesNotContain("BK-001", tersedia);
        Assert.Contains("BK-006", tersedia);
        Assert.Equal(new[] { "BK-005", "BK-006" }, svc.CariBuku("tere", null, null, null).Select(b => b.KodeBuku));
    }

    [Fact]
    public void CariBuku_FilterKategoriDanRak()
    {
        var (svc, _) = Buat();
        Assert.Equal(new[] { "BK-004" }, svc.CariBuku("", "Pengembangan diri", null, null).Select(b => b.KodeBuku));
        Assert.Equal(new[] { "BK-005", "BK-006", "BK-002" }.OrderBy(x => x), svc.CariBuku("", null, null, "F-03").Select(b => b.KodeBuku).OrderBy(x => x));
    }

    [Fact]
    public void DaftarKategoriDanRak()
    {
        var (svc, _) = Buat();
        Assert.Contains("Fiksi Indonesia", svc.DaftarKategori());
        Assert.Equal(svc.DaftarKategori().Distinct().Count(), svc.DaftarKategori().Count);
        Assert.Contains("F-03", svc.DaftarRak());
    }
}
