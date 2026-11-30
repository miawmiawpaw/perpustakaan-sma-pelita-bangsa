using System.Globalization;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Services;

/// <summary>
/// Service pengelola data persistensi flat-file buku.txt dan transaksi.txt serta logika bisnis perpustakaan.
/// </summary>
public class PerpustakaanService
{
    public const string FileBukuName = "buku.txt";
    public const string FileTransaksiName = "transaksi.txt";
    public const int BatasHariPinjam = 7;
    public const int DendaPerHari = 1000;
    public const int KuotaPinjamMaksimal = 3;

    public List<Buku> DaftarBuku { get; private set; } = new();
    public List<Transaksi> DaftarTransaksi { get; private set; } = new();
    public bool DatabaseAktif { get; internal set; }

    /// <summary>Penghapus baris buku di database (bisa diganti di test).</summary>
    internal Action<string> HapusBukuDb { get; set; } = DatabaseHelper.HapusBuku;

    /// <summary>Penyimpan baris yang berubah ke database dalam satu transaksi SQL (bisa diganti di test).</summary>
    internal Action<IReadOnlyList<Buku>, IReadOnlyList<Transaksi>> SimpanDb { get; set; } = DatabaseHelper.SimpanPerubahan;
    public string StatusKoneksiDatabase { get; private set; } = string.Empty;
    public List<ProfilPengguna> DaftarSiswa { get; private set; } = new();
    public bool DataSiswaTersedia => DaftarSiswa.Count > 0;

    /// <summary>Akun demo admin masih berpassword bawaan; layar login menampilkan peringatan (audit S-01).</summary>
    public bool AkunDemoAktif { get; internal set; }

    /// <summary>Jam aplikasi; bisa diganti di test supaya hasil tidak bergantung tanggal hari ini.</summary>
    internal Func<DateTime> HariIni { get; set; } = () => DateTime.Today;

    private readonly string _fileBukuPath;
    private readonly string _fileTransaksiPath;
    private readonly bool _persist = true;
    public PerpustakaanService()
    {
        _fileBukuPath = ResolveFilePath(FileBukuName);
        _fileTransaksiPath = ResolveFilePath(FileTransaksiName);
        InisialisasiDataAwalJikaPerlu();
        MuatData();
    }

    /// <summary>Konstruktor in-memory untuk test: tanpa database dan tanpa file.</summary>
    internal PerpustakaanService(List<Buku> buku, List<Transaksi> transaksi, List<ProfilPengguna> siswa)
    {
        _fileBukuPath = _fileTransaksiPath = string.Empty;
        _persist = false;
        DaftarBuku = buku;
        DaftarTransaksi = transaksi;
        DaftarSiswa = siswa;
        StatusKoneksiDatabase = "In-memory";
        SelaraskanKetersediaan();
    }

    /// <summary>
    /// File cadangan selalu di folder aplikasi (di samping .exe), tidak tergantung folder kerja.
    /// Dulu folder kerja dicek dulu, jadi `dotnet run` menimpa buku.txt di folder project.
    /// </summary>
    private static string ResolveFilePath(string fileName) => Path.Combine(AppContext.BaseDirectory, fileName);

    public void InisialisasiDataAwalJikaPerlu()
    {
        if (File.Exists(_fileBukuPath) && File.Exists(_fileTransaksiPath)) return;
        var demo = DemoData.Buat(HariIni());
        if (!File.Exists(_fileBukuPath)) SimpanDaftarBuku(demo.Buku, _fileBukuPath);
        if (!File.Exists(_fileTransaksiPath)) SimpanDaftarTransaksi(demo.Transaksi, _fileTransaksiPath);
    }

    /// <summary>Menulis paket demo ke buku.txt dan transaksi.txt (dipakai --reset-demo).</summary>
    public static void TulisDemoKeFile(DemoData.Paket demo)
    {
        SimpanDaftarBuku(demo.Buku, ResolveFilePath(FileBukuName));
        SimpanDaftarTransaksi(demo.Transaksi, ResolveFilePath(FileTransaksiName));
    }

    public void MuatData()
    {
#if MANDIRI
        // Build mandiri: tanpa SQL Server. Siswa dan akun dari data demo, buku dan transaksi dari berkas di folder aplikasi.
        DatabaseAktif = false;
        StatusKoneksiDatabase = "Mode mandiri: tanpa SQL Server";
        DaftarSiswa = DemoData.Buat(HariIni()).Akun.Select(a => a.Profil).Where(p => p.IsSiswa).ToList();
        AkunDemoAktif = true;
#else
        // Ensure login accounts exist before connection-status capture.
        try { DatabaseHelper.EnsureUsersTable(); }
        catch { /* Login will fail closed if DB is unavailable. */ }
        var (suksesDb, pesanDb) = DatabaseHelper.TestKoneksi();
        DatabaseAktif = suksesDb;
        StatusKoneksiDatabase = pesanDb;
#endif

        if (DatabaseAktif)
        {
            try
            {
                DaftarBuku = DatabaseHelper.AmbilSemuaBuku();
                DaftarTransaksi = DatabaseHelper.AmbilSemuaTransaksi();
                DaftarSiswa = DatabaseHelper.AmbilSemuaSiswa();
                AkunDemoAktif = DatabaseHelper.AdminMasihPasswordDemo();
                SelaraskanKetersediaan();
                // Sinkronkan ke flat file txt sebagai backup
                SimpanSemuaKeFile();
                return;
            }
            catch
            {
                DatabaseAktif = false;
            }
        }

        // Fallback: muat dari flat-file txt jika SQL Server mati/gagal
        DaftarBuku.Clear();
        if (File.Exists(_fileBukuPath))
        {
            foreach (string line in File.ReadAllLines(_fileBukuPath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var b = Buku.FromFileFormat(line);
                if (b != null) DaftarBuku.Add(b);
            }
        }

        DaftarTransaksi.Clear();
        if (File.Exists(_fileTransaksiPath))
        {
            foreach (string line in File.ReadAllLines(_fileTransaksiPath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var t = Transaksi.FromFileFormat(line);
                if (t != null) DaftarTransaksi.Add(t);
            }
        }
        SelaraskanKetersediaan();
    }

    /// <summary>
    /// Menyimpan baris yang berubah: ke database dulu (satu transaksi SQL), lalu ke file cadangan.
    /// Kalau database gagal, <paramref name="batal"/> mengembalikan data di memori dan pesan error dikembalikan;
    /// mode database tidak dimatikan diam-diam, supaya perubahan tidak hanya tersimpan di file lalu tertimpa saat start.
    /// </summary>
    private string? Simpan(Action batal, IReadOnlyList<Buku> buku, IReadOnlyList<Transaksi> transaksi)
    {
        if (DatabaseAktif)
        {
            try { SimpanDb(buku, transaksi); }
            catch (Exception ex)
            {
                batal();
                return PesanDbGagal(ex);
            }
        }
        if (_persist) SimpanSemuaKeFile();
        return null;
    }

    private static string PesanDbGagal(Exception ex)
    {
        CatatanError.Catat(ex); // detail teknis hanya di log
        return "Gagal menyimpan ke database, perubahan dibatalkan. Pastikan SQL Server menyala lalu coba lagi.";
    }

    private void SimpanSemuaKeFile()
    {
        SimpanDaftarBuku(DaftarBuku, _fileBukuPath);
        SimpanDaftarTransaksi(DaftarTransaksi, _fileTransaksiPath);
    }

    private static void SimpanDaftarBuku(List<Buku> list, string path) => TulisAtomik(path, list.Select(b => b.ToFileFormat()));

    private static void SimpanDaftarTransaksi(List<Transaksi> list, string path) => TulisAtomik(path, list.Select(t => t.ToFileFormat()));

    /// <summary>Tulis ke file sementara lalu ganti nama, supaya crash di tengah penulisan tidak merusak file lama.</summary>
    internal static void TulisAtomik(string path, IEnumerable<string> lines)
    {
        string tmp = path + ".tmp";
        File.WriteAllLines(tmp, lines);
        File.Move(tmp, path, overwrite: true);
    }

    /// <summary>Field wajib terisi dan tidak ada '|' (pemisah kolom di buku.txt). Null = valid.</summary>
    private static string? ValidasiBuku(string kode, string judul, string penulis, string rak, string kategori, string tahun, string foto)
    {
        foreach (var (nilai, nama) in new[] { (kode, "Kode buku"), (judul, "Judul buku"), (penulis, "Nama penulis"), (rak, "Lokasi rak") })
            if (string.IsNullOrWhiteSpace(nilai)) return $"{nama} tidak boleh kosong.";
        if (new[] { kode, judul, penulis, rak, kategori, tahun, foto }.Any(s => s?.Contains('|') == true))
            return "Karakter | tidak boleh dipakai.";
        return null;
    }

    public (bool Sukses, string Pesan) TambahBuku(Buku baru)
    {
        if (ValidasiBuku(baru.KodeBuku, baru.Judul, baru.Penulis, baru.LokasiRak, baru.Kategori, baru.Tahun, baru.FotoPath) is string salah)
            return (false, salah);

        if (DaftarBuku.Any(b => b.KodeBuku.Equals(baru.KodeBuku, StringComparison.OrdinalIgnoreCase)))
            return (false, $"Buku dengan kode '{baru.KodeBuku}' sudah terdaftar.");

        DaftarBuku.Add(baru);
        if (Simpan(() => DaftarBuku.Remove(baru), new[] { baru }, Array.Empty<Transaksi>()) is string gagal)
            return (false, gagal);
        return (true, $"Buku '{baru.Judul}' berhasil ditambahkan.");
    }

    public (bool Sukses, string Pesan) UbahBuku(string kodeBuku, string judul, string penulis, string rak, string kategori, string tahun, string fotoPath = "")
    {
        var buku = DaftarBuku.FirstOrDefault(b => b.KodeBuku.Equals(kodeBuku, StringComparison.OrdinalIgnoreCase));
        if (buku == null) return (false, "Buku tidak ditemukan.");
        if (ValidasiBuku(kodeBuku, judul, penulis, rak, kategori, tahun, fotoPath) is string salah) return (false, salah);
        var lama = (buku.Judul, buku.Penulis, buku.LokasiRak, buku.Kategori, buku.Tahun, buku.FotoPath);
        buku.Judul = judul;
        buku.Penulis = penulis;
        buku.LokasiRak = rak;
        buku.Kategori = kategori;
        buku.Tahun = tahun;
        buku.FotoPath = fotoPath;
        void Batal() => (buku.Judul, buku.Penulis, buku.LokasiRak, buku.Kategori, buku.Tahun, buku.FotoPath) = lama;
        if (Simpan(Batal, new[] { buku }, Array.Empty<Transaksi>()) is string gagal) return (false, gagal);
        return (true, "Data buku berhasil diperbarui.");
    }

    public (bool Sukses, string Pesan) HapusBukuAman(string kodeBuku)
    {
        var buku = DaftarBuku.FirstOrDefault(b => b.KodeBuku.Equals(kodeBuku, StringComparison.OrdinalIgnoreCase));
        if (buku == null) return (false, "Buku tidak ditemukan.");

        // Validasi proteksi bisnis: Buku yang sedang dipinjam dilarang dihapus
        if (!buku.Tersedia)
            return (false, $"Buku '{buku.Judul}' sedang dipinjam. Kembalikan buku terlebih dahulu sebelum dihapus!");

        // Riwayat dipakai laporan dan Pinjamanku; di database FK-nya CASCADE, jadi menghapus buku ikut menghapus riwayatnya.
        if (DaftarTransaksi.Any(t => t.KodeBuku.Equals(buku.KodeBuku, StringComparison.OrdinalIgnoreCase)))
            return (false, $"Buku '{buku.Judul}' punya riwayat peminjaman, jadi tidak bisa dihapus supaya riwayat dan laporan tetap utuh.");

        if (DatabaseAktif)
        {
            try { HapusBukuDb(buku.KodeBuku); }
            catch (Exception ex) { return (false, PesanDbGagal(ex)); }
        }
        DaftarBuku.Remove(buku);
        if (_persist) SimpanSemuaKeFile();
        return (true, $"Buku '{buku.Judul}' berhasil dihapus.");
    }

    /// <summary>Format tanggal penyimpanan (yyyy-MM-dd, kalender Masehi apa pun budaya Windows-nya).</summary>
    public static string Tgl(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Tersedia = tidak ada pinjaman aktif. Flag di file/DB bisa basi (diedit manual, data lama), jadi diselaraskan saat muat.</summary>
    private void SelaraskanKetersediaan()
    {
        var dipinjam = DaftarTransaksi.Where(Peminjaman.SedangDipinjam)
            .Select(t => t.KodeBuku).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var b in DaftarBuku) b.Tersedia = !dipinjam.Contains(b.KodeBuku);
    }

    private static bool MilikSiswa(Transaksi t, ProfilPengguna s) =>
        !string.IsNullOrEmpty(t.NisPeminjam)
            ? t.NisPeminjam.Equals(s.Nis, StringComparison.OrdinalIgnoreCase)
            : t.NamaPeminjam.Equals(s.NamaLengkap, StringComparison.OrdinalIgnoreCase);

    private static bool Cocok(string? teks, string kata) =>
        !string.IsNullOrEmpty(teks) && teks.Contains(kata, StringComparison.OrdinalIgnoreCase);

    public (bool Sukses, string Pesan, Transaksi? Trx) PinjamBuku(string kodeBuku, ProfilPengguna siswa)
    {
        if (siswa == null || string.IsNullOrWhiteSpace(siswa.Nis))
            return (false, "Pilih siswa terdaftar dulu.", null);

        var buku = DaftarBuku.FirstOrDefault(b => b.KodeBuku.Equals(kodeBuku, StringComparison.OrdinalIgnoreCase));
        if (buku == null) return (false, "Buku tidak ditemukan.", null);
        if (!buku.Tersedia) return (false, $"Buku '{buku.Judul}' sedang dipinjam siswa lain.", null);

        // Validasi kuota pinjam siswa (maks 3 buku aktif)
        if (HitungPinjamanAktifSiswa(siswa) >= KuotaPinjamMaksimal)
            return (false, $"{siswa.NamaLengkap} sudah mencapai batas maksimal ({KuotaPinjamMaksimal} buku aktif).", null);

        // Validasi duplikasi peminjaman buku yang sama
        if (DaftarTransaksi.Any(t => MilikSiswa(t, siswa) && Peminjaman.SedangDipinjam(t)
                && t.KodeBuku.Equals(kodeBuku, StringComparison.OrdinalIgnoreCase)))
            return (false, $"{siswa.NamaLengkap} sudah meminjam buku ini dan belum mengembalikannya.", null);

        int nomor = DaftarTransaksi
            .Select(t => int.TryParse(t.IdTransaksi.Replace("TRX-", ""), out int n) ? n : 0)
            .DefaultIfEmpty(0).Max() + 1;
        string idTrx = $"TRX-{nomor:D3}";

        buku.Tersedia = false;
        var trx = new Transaksi(idTrx, buku.KodeBuku, buku.Judul, siswa.NamaLengkap,
            Tgl(HariIni()), "-", "Dipinjam", siswa.Nis);
        DaftarTransaksi.Add(trx);

        void Batal() { buku.Tersedia = true; DaftarTransaksi.Remove(trx); }
        if (Simpan(Batal, new[] { buku }, new[] { trx }) is string gagal) return (false, gagal, null);
        return (true, $"Buku '{buku.Judul}' berhasil dipinjam atas nama {siswa.NamaLengkap}. ID: {idTrx}", trx);
    }

    public (bool Sukses, string Pesan, long Denda) KembalikanBuku(string kodeBuku, string kondisi = "Baik")
    {
        var buku = DaftarBuku.FirstOrDefault(b => b.KodeBuku.Equals(kodeBuku, StringComparison.OrdinalIgnoreCase));
        if (buku == null) return (false, "Buku tidak ditemukan.", 0);
        if (buku.Tersedia) return (false, $"Buku '{buku.Judul}' sudah berstatus Tersedia di rak.", 0);

        var trx = DaftarTransaksi.LastOrDefault(t =>
            t.KodeBuku.Equals(kodeBuku, StringComparison.OrdinalIgnoreCase) && Peminjaman.SedangDipinjam(t));
        if (trx == null) return (false, "Catatan transaksi peminjaman aktif tidak ditemukan.", 0);

        DateTime today = HariIni();
        long denda = (long)Peminjaman.HariTerlambat(trx, today) * DendaPerHari;

        var lama = (trx.TanggalKembali, trx.StatusPeminjaman, trx.KondisiKembali, trx.Denda);
        trx.TanggalKembali = Tgl(today);
        trx.StatusPeminjaman = "Dikembalikan";
        trx.KondisiKembali = kondisi;
        trx.Denda = denda;
        buku.Tersedia = true;
        void Batal() { (trx.TanggalKembali, trx.StatusPeminjaman, trx.KondisiKembali, trx.Denda) = lama; buku.Tersedia = false; }
        if (Simpan(Batal, new[] { buku }, new[] { trx }) is string gagal) return (false, gagal, 0);

        string pesan = denda > 0
            ? $"Buku '{buku.Judul}' berhasil dikembalikan. Terlambat dikenakan denda Rp {denda:N0}."
            : $"Buku '{buku.Judul}' berhasil dikembalikan tepat waktu tanpa denda.";
        return (true, pesan, denda);
    }

    public int HitungPinjamanAktifSiswa(ProfilPengguna siswa) =>
        DaftarTransaksi.Count(t => MilikSiswa(t, siswa) && Peminjaman.SedangDipinjam(t));

    /// <summary>Semua transaksi milik siswa, terbaru dulu.</summary>
    public IEnumerable<Transaksi> PinjamanSiswa(ProfilPengguna siswa) =>
        DaftarTransaksi.Where(t => MilikSiswa(t, siswa))
            .OrderByDescending(t => t.TanggalPinjam, StringComparer.Ordinal)
            .ThenByDescending(t => t.IdTransaksi, StringComparer.Ordinal);

    public IEnumerable<ProfilPengguna> CariSiswa(string kata)
    {
        kata = kata?.Trim() ?? "";
        return kata.Length == 0
            ? DaftarSiswa
            : DaftarSiswa.Where(s => Cocok(s.NamaLengkap, kata) || Cocok(s.Nis, kata));
    }

    public IEnumerable<Transaksi> CariPinjamanAktif(string kata)
    {
        kata = kata?.Trim() ?? "";
        return DaftarTransaksi.Where(t => Peminjaman.SedangDipinjam(t) && (kata.Length == 0
            || Cocok(t.NisPeminjam, kata) || Cocok(t.NamaPeminjam, kata)
            || Cocok(t.JudulBuku, kata) || Cocok(t.KodeBuku, kata)));
    }

    public (int PinjamHariIni, int KembaliHariIni, int PerluDicek) StatistikHariIni(DateTime hariIni)
    {
        string tgl = Tgl(hariIni);
        return (
            DaftarTransaksi.Count(t => t.TanggalPinjam == tgl),
            DaftarTransaksi.Count(t => t.TanggalKembali == tgl),
            DaftarTransaksi.Count(t => Peminjaman.HariTerlambat(t, hariIni) > 0));
    }

    public (int Dipinjam, int Terlambat, int Dikembalikan) StatistikSiswa(ProfilPengguna s, DateTime hariIni)
    {
        var milik = DaftarTransaksi.Where(t => MilikSiswa(t, s)).ToList();
        return (
            milik.Count(Peminjaman.SedangDipinjam),
            milik.Count(t => Peminjaman.HariTerlambat(t, hariIni) > 0),
            milik.Count(t => !Peminjaman.SedangDipinjam(t)));
    }

    public IEnumerable<Buku> CariBuku(string kata, string? kategori, bool? tersedia, string? rak)
    {
        kata = kata?.Trim() ?? "";
        return DaftarBuku.Where(b =>
            (kata.Length == 0 || Cocok(b.Judul, kata) || Cocok(b.Penulis, kata) || Cocok(b.KodeBuku, kata) || Cocok(b.Kategori, kata))
            && (string.IsNullOrEmpty(kategori) || b.Kategori.Equals(kategori, StringComparison.OrdinalIgnoreCase))
            && (tersedia is null || b.Tersedia == tersedia)
            && (string.IsNullOrEmpty(rak) || RakDari(b).Equals(rak, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Segmen pertama lokasi rak, mis. "F-03" dari "F-03 · B2 · 014".</summary>
    public static string RakDari(Buku b) => b.LokasiRak.Split('·')[0].Trim();

    public IReadOnlyList<string> DaftarKategori() =>
        DaftarBuku.Select(b => b.Kategori).Where(k => !string.IsNullOrWhiteSpace(k))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(k => k).ToList();

    public IReadOnlyList<string> DaftarRak() =>
        DaftarBuku.Select(RakDari).Where(r => r.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(r => r).ToList();

    public (int TotalBuku, int Tersedia, int Dipinjam, int Terlambat, long TotalDenda) AmbilStatistik()
    {
        int total = DaftarBuku.Count;
        int dipinjam = DaftarBuku.Count(b => !b.Tersedia);
        DateTime today = HariIni();
        int terlambat = DaftarTransaksi.Count(t => Peminjaman.HariTerlambat(t, today) > 0);
        long totalDenda = DaftarTransaksi.Sum(t => t.Denda);
        return (total, total - dipinjam, dipinjam, terlambat, totalDenda);
    }
}
