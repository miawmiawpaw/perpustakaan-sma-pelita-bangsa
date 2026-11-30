using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Services;

/// <summary>
/// Helper koneksi dan operasi database SQL Server.
/// ponytail: failover otomatis ke flat file txt jika server SQL Server mati/tidak terhubung.
/// </summary>
public static class DatabaseHelper
{
    public static string ConnectionString => Environment.GetEnvironmentVariable("PERPUSTAKAAN_SQLSERVER_CONNECTION")
        ?? "Server=.\\SQLEXPRESS;Database=pbo_perpustakaan;Trusted_Connection=True;TrustServerCertificate=True;Connection Timeout=3;";

    public static void EnsureUsersTable()
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        // Sama seperti database/schema.sql, supaya database kosong (mis. database uji) langsung bisa dipakai.
        Exec(conn, @"IF OBJECT_ID(N'dbo.buku', N'U') IS NULL
            CREATE TABLE dbo.buku (
                kode_buku VARCHAR(20) NOT NULL PRIMARY KEY,
                judul VARCHAR(255) NOT NULL,
                penulis VARCHAR(150) NOT NULL,
                lokasi_rak VARCHAR(100) NOT NULL,
                tersedia BIT NOT NULL DEFAULT 1,
                kategori VARCHAR(50) NULL DEFAULT 'Umum',
                tahun VARCHAR(10) NULL DEFAULT '',
                foto_path VARCHAR(255) NULL
            );");
        Exec(conn, @"IF OBJECT_ID(N'dbo.transaksi', N'U') IS NULL
            CREATE TABLE dbo.transaksi (
                id_transaksi VARCHAR(20) NOT NULL PRIMARY KEY,
                kode_buku VARCHAR(20) NOT NULL,
                judul_buku VARCHAR(255) NOT NULL,
                nama_peminjam VARCHAR(150) NOT NULL,
                tanggal_pinjam VARCHAR(20) NOT NULL,
                tanggal_kembali VARCHAR(20) NULL DEFAULT '-',
                status_peminjaman VARCHAR(100) NOT NULL,
                nis_peminjam VARCHAR(20) NULL,
                kondisi_kembali VARCHAR(50) NULL,
                denda BIGINT NOT NULL DEFAULT 0,
                CONSTRAINT fk_transaksi_buku FOREIGN KEY (kode_buku) REFERENCES dbo.buku(kode_buku) ON DELETE CASCADE
            );");
        Exec(conn, @"IF OBJECT_ID(N'dbo.pengguna', N'U') IS NULL
            CREATE TABLE dbo.pengguna (
                username VARCHAR(64) PRIMARY KEY,
                password_hash VARCHAR(256) NOT NULL,
                salt VARCHAR(64) NOT NULL,
                role VARCHAR(10) NOT NULL,
                CONSTRAINT ck_pengguna_role CHECK (role IN ('admin', 'siswa'))
            );");
        Exec(conn, "IF COL_LENGTH('dbo.buku', 'foto_path') IS NULL ALTER TABLE dbo.buku ADD foto_path VARCHAR(255) NULL;");
        Exec(conn, "IF COL_LENGTH('dbo.pengguna', 'nama_lengkap') IS NULL ALTER TABLE dbo.pengguna ADD nama_lengkap VARCHAR(150) NULL;");
        Exec(conn, "IF COL_LENGTH('dbo.pengguna', 'nis') IS NULL ALTER TABLE dbo.pengguna ADD nis VARCHAR(20) NULL;");
        Exec(conn, "IF COL_LENGTH('dbo.pengguna', 'kelas') IS NULL ALTER TABLE dbo.pengguna ADD kelas VARCHAR(20) NULL;");
        Exec(conn, "IF COL_LENGTH('dbo.transaksi', 'nis_peminjam') IS NULL ALTER TABLE dbo.transaksi ADD nis_peminjam VARCHAR(20) NULL;");
        Exec(conn, "IF COL_LENGTH('dbo.transaksi', 'kondisi_kembali') IS NULL ALTER TABLE dbo.transaksi ADD kondisi_kembali VARCHAR(50) NULL;");
        Exec(conn, "IF COL_LENGTH('dbo.transaksi', 'denda') IS NULL ALTER TABLE dbo.transaksi ADD denda BIGINT NOT NULL DEFAULT 0;");

        // Akun demo hanya dibuat untuk database baru (tabel pengguna kosong); --reset-demo membuat ulang semuanya.
        using var count = new SqlCommand("SELECT COUNT(*) FROM pengguna;", conn);
        int jumlah = Convert.ToInt32(count.ExecuteScalar());
        foreach (var (profil, password) in AkunDemoUntukSeed(jumlah, DemoData.Buat(DateTime.Today)))
            TambahAkun(conn, null, profil, password);
    }

    /// <summary>Akun demo yang perlu dibuat: semua bila tabel pengguna kosong, selain itu tidak ada.</summary>
    public static List<(ProfilPengguna Profil, string Password)> AkunDemoUntukSeed(int jumlahPengguna, DemoData.Paket demo) =>
        jumlahPengguna == 0 ? demo.Akun.ToList() : new();

    private static void Exec(SqlConnection conn, string sql, SqlTransaction? tx = null)
    {
        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.ExecuteNonQuery();
    }

    private static object NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? DBNull.Value : s;

    private static void TambahAkun(SqlConnection conn, SqlTransaction? tx, ProfilPengguna profil, string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        using var cmd = new SqlCommand(@"INSERT INTO pengguna (username, password_hash, salt, role, nama_lengkap, nis, kelas)
            VALUES (@u, @h, @s, @r, @n, @nis, @k);", conn, tx);
        cmd.Parameters.AddWithValue("@u", profil.Username);
        cmd.Parameters.AddWithValue("@h", Convert.ToHexString(hash));
        cmd.Parameters.AddWithValue("@s", Convert.ToHexString(salt));
        cmd.Parameters.AddWithValue("@r", profil.Role);
        cmd.Parameters.AddWithValue("@n", profil.NamaLengkap);
        cmd.Parameters.AddWithValue("@nis", NullIfEmpty(profil.Nis));
        cmd.Parameters.AddWithValue("@k", NullIfEmpty(profil.Kelas));
        cmd.ExecuteNonQuery();
    }

    private static ProfilPengguna BacaProfil(SqlDataReader r, int start) => new(
        r.GetString(start), r.GetString(start + 1),
        r.IsDBNull(start + 2) ? r.GetString(start) : r.GetString(start + 2),
        r.IsDBNull(start + 3) ? "" : r.GetString(start + 3),
        r.IsDBNull(start + 4) ? "" : r.GetString(start + 4));

    public static (bool Sukses, ProfilPengguna? Profil, string Pesan) Autentikasi(string username, string password, string role)
    {
#if MANDIRI
        return AutentikasiMandiri(username, password, role);
#else
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            // Siswa boleh masuk dengan username atau NIS; kecocokan username didahulukan.
            using var cmd = new SqlCommand(@"SELECT TOP 1 password_hash, salt, username, role, nama_lengkap, nis, kelas
                FROM pengguna WHERE username = @u OR nis = @u
                ORDER BY CASE WHEN username = @u THEN 0 ELSE 1 END;", conn);
            cmd.Parameters.AddWithValue("@u", username);
            using var r = cmd.ExecuteReader();
            // Pesan sama untuk user tak dikenal dan password/role salah, supaya keberadaan username tidak bisa ditebak.
            if (!r.Read()) return (false, null, PesanLoginSalah);

            byte[] expected = Convert.FromHexString(r.GetString(0));
            byte[] salt = Convert.FromHexString(r.GetString(1));
            var profil = BacaProfil(r, 2);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
            bool valid = CryptographicOperations.FixedTimeEquals(actual, expected)
                && string.Equals(profil.Role, role, StringComparison.OrdinalIgnoreCase);
            return valid ? (true, profil, "Login berhasil.") : (false, null, PesanLoginSalah);
        }
        catch (Exception ex)
        {
            CatatanError.Catat(ex); // detail (nama server, jaringan) hanya di log
            return (false, null, "Database login tidak tersedia: SQL Server belum menyala atau tidak bisa dihubungi.");
        }
#endif
    }

#if MANDIRI
    /// <summary>Build mandiri (tanpa SQL Server): akun demo dicek di memori. Build biasa tetap fail-closed lewat database.</summary>
    private static (bool Sukses, ProfilPengguna? Profil, string Pesan) AutentikasiMandiri(string username, string password, string role)
    {
        var akun = DemoData.Buat(DateTime.Today).Akun
            .Where(a => a.Profil.Username == username || a.Profil.Nis == username)
            .OrderBy(a => a.Profil.Username == username ? 0 : 1).FirstOrDefault();
        bool valid = akun.Profil != null && akun.Password == password
            && string.Equals(akun.Profil.Role, role, StringComparison.OrdinalIgnoreCase);
        return valid ? (true, akun.Profil, "Login berhasil.") : (false, null, PesanLoginSalah);
    }
#endif

    public const string PesanLoginSalah = "Username, password, atau role salah.";

    /// <summary>True bila akun demo admin masih memakai password bawaan "admin".</summary>
    public static bool AdminMasihPasswordDemo() => Autentikasi("admin", "admin", "admin").Sukses;

    public static List<ProfilPengguna> AmbilSemuaSiswa()
    {
        var list = new List<ProfilPengguna>();
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(@"SELECT username, role, nama_lengkap, nis, kelas FROM pengguna
            WHERE role = 'siswa' ORDER BY nama_lengkap;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(BacaProfil(r, 0));
        return list;
    }

    public static (bool Sukses, string Pesan) TestKoneksi()
    {
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT @@VERSION;", conn);
            var version = cmd.ExecuteScalar()?.ToString() ?? "Unknown";
            return (true, $"Terhubung ke SQL Server ({version.Split('\n')[0]})");
        }
        catch (Exception ex)
        {
            return (false, $"Gagal terhubung ke SQL Server: {ex.Message}");
        }
    }

    public static List<Buku> AmbilSemuaBuku()
    {
        var list = new List<Buku>();
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT kode_buku, judul, penulis, lokasi_rak, tersedia, kategori, tahun, foto_path FROM buku;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Buku(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetBoolean(4), r.IsDBNull(5) ? "" : r.GetString(5), r.IsDBNull(6) ? "" : r.GetString(6), r.IsDBNull(7) ? "" : r.GetString(7)));
        return list;
    }

    public static List<Transaksi> AmbilSemuaTransaksi()
    {
        var list = new List<Transaksi>();
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT id_transaksi, kode_buku, judul_buku, nama_peminjam, tanggal_pinjam, tanggal_kembali, status_peminjaman, nis_peminjam, kondisi_kembali, denda FROM transaksi;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var t = new Transaksi(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6), r.IsDBNull(7) ? "" : r.GetString(7))
                { KondisiKembali = r.IsDBNull(8) ? "" : r.GetString(8) };
            // Baris lama: denda 0 di kolom tapi masih tertulis di teks status (sudah dibaca konstruktor).
            if (r.GetInt64(9) > 0) t.Denda = r.GetInt64(9);
            list.Add(t);
        }
        return list;
    }

    /// <summary>Menyimpan baris yang berubah dalam satu transaksi SQL: semuanya tersimpan, atau tidak sama sekali.</summary>
    public static void SimpanPerubahan(IReadOnlyList<Buku> buku, IReadOnlyList<Transaksi> transaksi)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();
        foreach (var b in buku) SimpanBuku(conn, tx, b);
        foreach (var t in transaksi) SimpanTransaksi(conn, tx, t);
        tx.Commit();
    }

    private static void SimpanBuku(SqlConnection conn, SqlTransaction? tx, Buku b)
    {
        const string sql = @"UPDATE buku SET judul=@j, penulis=@p, lokasi_rak=@r, tersedia=@t, kategori=@c, tahun=@y, foto_path=@f WHERE kode_buku=@k;
                             IF @@ROWCOUNT = 0 INSERT INTO buku (kode_buku, judul, penulis, lokasi_rak, tersedia, kategori, tahun, foto_path) VALUES (@k,@j,@p,@r,@t,@c,@y,@f);";
        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@k", b.KodeBuku); cmd.Parameters.AddWithValue("@j", b.Judul); cmd.Parameters.AddWithValue("@p", b.Penulis); cmd.Parameters.AddWithValue("@r", b.LokasiRak); cmd.Parameters.AddWithValue("@t", b.Tersedia); cmd.Parameters.AddWithValue("@c", b.Kategori); cmd.Parameters.AddWithValue("@y", b.Tahun); cmd.Parameters.AddWithValue("@f", NullIfEmpty(b.FotoPath));
        cmd.ExecuteNonQuery();
    }

    private static void SimpanTransaksi(SqlConnection conn, SqlTransaction? tx, Transaksi t)
    {
        const string sql = @"UPDATE transaksi SET kode_buku=@k, judul_buku=@j, nama_peminjam=@p, tanggal_pinjam=@tp, tanggal_kembali=@tk, status_peminjaman=@s, nis_peminjam=@n, kondisi_kembali=@kk, denda=@d WHERE id_transaksi=@id;
                             IF @@ROWCOUNT = 0 INSERT INTO transaksi (id_transaksi, kode_buku, judul_buku, nama_peminjam, tanggal_pinjam, tanggal_kembali, status_peminjaman, nis_peminjam, kondisi_kembali, denda) VALUES (@id,@k,@j,@p,@tp,@tk,@s,@n,@kk,@d);";
        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@id", t.IdTransaksi); cmd.Parameters.AddWithValue("@k", t.KodeBuku); cmd.Parameters.AddWithValue("@j", t.JudulBuku); cmd.Parameters.AddWithValue("@p", t.NamaPeminjam); cmd.Parameters.AddWithValue("@tp", t.TanggalPinjam); cmd.Parameters.AddWithValue("@tk", t.TanggalKembali); cmd.Parameters.AddWithValue("@s", t.StatusPeminjaman); cmd.Parameters.AddWithValue("@n", NullIfEmpty(t.NisPeminjam)); cmd.Parameters.AddWithValue("@kk", NullIfEmpty(t.KondisiKembali)); cmd.Parameters.AddWithValue("@d", t.Denda);
        cmd.ExecuteNonQuery();
    }

    public static void HapusBuku(string kodeBuku)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("DELETE FROM buku WHERE kode_buku = @k;", conn);
        cmd.Parameters.AddWithValue("@k", kodeBuku);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Mengosongkan buku, transaksi, dan pengguna, lalu mengisi ulang dari paket demo (satu transaksi SQL).
    /// </summary>
    public static void ResetDemo(DemoData.Paket paket)
    {
        EnsureUsersTable();
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();
        Exec(conn, "DELETE FROM transaksi; DELETE FROM buku; DELETE FROM pengguna;", tx);
        foreach (var b in paket.Buku) SimpanBuku(conn, tx, b);
        foreach (var t in paket.Transaksi) SimpanTransaksi(conn, tx, t);
        foreach (var (profil, password) in paket.Akun) TambahAkun(conn, tx, profil, password);
        tx.Commit();
    }
}
