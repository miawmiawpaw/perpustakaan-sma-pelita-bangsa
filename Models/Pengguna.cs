namespace PerpustakaanPelitaBangsa.Models;

/// <summary>
/// Kelas abstrak basis pengguna perpustakaan (Abstraksi).
/// </summary>
public abstract class Pengguna
{
    private string _username = string.Empty;
    private string _namaLengkap = string.Empty;
    protected List<Buku> _daftarBuku;
    protected List<Transaksi> _daftarTransaksi;

    public string Username
    {
        get => _username;
        set => _username = value?.Trim() ?? string.Empty;
    }

    public string NamaLengkap
    {
        get => _namaLengkap;
        set => _namaLengkap = value?.Trim() ?? string.Empty;
    }

    public List<Buku> DaftarBuku => _daftarBuku;
    public List<Transaksi> DaftarTransaksi => _daftarTransaksi;

    protected Pengguna(string username, string namaLengkap, List<Buku> daftarBuku, List<Transaksi> daftarTransaksi)
    {
        Username = username;
        NamaLengkap = string.IsNullOrWhiteSpace(namaLengkap) ? username : namaLengkap;
        _daftarBuku = daftarBuku;
        _daftarTransaksi = daftarTransaksi;
    }

    /// <summary>Label peran untuk blok akun di sidebar ("SISWA" / "PETUGAS").</summary>
    public abstract string LabelPeran { get; }

    /// <summary>
    /// Kontrak menu navigasi per peran (Polimorfisme): tiap turunan menentukan menunya sendiri.
    /// </summary>
    public abstract IReadOnlyList<MenuItem> AmbilMenu();
}

/// <summary>
/// Peran Siswa (Pewarisan dari Pengguna).
/// </summary>
public class Siswa : Pengguna
{
    private string _nis = string.Empty;
    private string _kelas = string.Empty;

    public string Nis
    {
        get => _nis;
        set => _nis = value?.Trim() ?? string.Empty;
    }

    public string Kelas
    {
        get => _kelas;
        set => _kelas = value?.Trim() ?? string.Empty;
    }

    public Siswa(string username, string namaLengkap, string nis, string kelas, List<Buku> daftarBuku, List<Transaksi> daftarTransaksi)
        : base(username, namaLengkap, daftarBuku, daftarTransaksi)
    {
        Nis = nis;
        Kelas = kelas;
    }

    public override string LabelPeran => "SISWA";

    public override IReadOnlyList<MenuItem> AmbilMenu() => new[]
    {
        new MenuItem("BERANDA", "Beranda", ""),
        new MenuItem("KATALOG", "Katalog", ""),
        new MenuItem("PINJAMANKU", "Pinjamanku", ""),
        new MenuItem("PROFIL", "Profil", ""),
    };
}

/// <summary>
/// Peran Pustakawan (Pewarisan dari Pengguna).
/// </summary>
public class Pustakawan : Pengguna
{
    public Pustakawan(string username, string namaLengkap, List<Buku> daftarBuku, List<Transaksi> daftarTransaksi)
        : base(username, namaLengkap, daftarBuku, daftarTransaksi)
    {
    }

    public override string LabelPeran => "PETUGAS";

    public override IReadOnlyList<MenuItem> AmbilMenu() => new[]
    {
        new MenuItem("SIRKULASI", "Sirkulasi", ""),
        new MenuItem("KATALOG", "Katalog", ""),
        new MenuItem("SISWA", "Siswa", ""),
        new MenuItem("LAPORAN", "Laporan", ""),
    };
}
