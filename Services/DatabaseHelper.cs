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

        // Akun demo yang belum ada ditambahkan; profil akun demo lama dilengkapi tanpa mengubah password.
        foreach (var (profil, password) in DemoData.Buat(DateTime.Today).Akun)
        {
            using var exists = new SqlCommand("SELECT COUNT(*) FROM pengguna WHERE username = @u;", conn);
            exists.Parameters.AddWithValue("@u", profil.Username);
            if (Convert.ToInt32(exists.ExecuteScalar()) == 0)
            {
                TambahAkun(conn, null, profil, password);
                continue;
            }
            using var upd = new SqlCommand(@"UPDATE pengguna SET
                    nama_lengkap = COALESCE(nama_lengkap, @n), nis = COALESCE(nis, @nis), kelas = COALESCE(kelas, @k)
                WHERE username = @u;", conn);
            upd.Parameters.AddWithValue("@u", profil.Username);
            upd.Parameters.AddWithValue("@n", profil.NamaLengkap);
            upd.Parameters.AddWithValue("@nis", NullIfEmpty(profil.Nis));
            upd.Parameters.AddWithValue("@k", NullIfEmpty(profil.Kelas));
            upd.ExecuteNonQuery();
        }
    }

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
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(@"SELECT password_hash, salt, username, role, nama_lengkap, nis, kelas
                FROM pengguna WHERE username = @u;", conn);
            cmd.Parameters.AddWithValue("@u", username);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return (false, null, "Username atau password salah.");

            byte[] expected = Convert.FromHexString(r.GetString(0));
            byte[] salt = Convert.FromHexString(r.GetString(1));
            var profil = BacaProfil(r, 2);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
            bool valid = CryptographicOperations.FixedTimeEquals(actual, expected)
                && string.Equals(profil.Role, role, StringComparison.OrdinalIgnoreCase);
            return valid ? (true, profil, "Login berhasil.") : (false, null, "Username, password, atau role salah.");
        }
        catch (Exception ex)
        {
            return (false, null, $"Database login tidak tersedia: {ex.Message}");
        }
    }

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
        using var cmd = new SqlCommand("SELECT id_transaksi, kode_buku, judul_buku, nama_peminjam, tanggal_pinjam, tanggal_kembali, status_peminjaman, nis_peminjam FROM transaksi;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Transaksi(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6), r.IsDBNull(7) ? "" : r.GetString(7)));
        return list;
    }

    public static void SimpanBuku(Buku b)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        SimpanBuku(conn, null, b);
    }

    private static void SimpanBuku(SqlConnection conn, SqlTransaction? tx, Buku b)
    {
        const string sql = @"UPDATE buku SET judul=@j, penulis=@p, lokasi_rak=@r, tersedia=@t, kategori=@c, tahun=@y, foto_path=@f WHERE kode_buku=@k;
                             IF @@ROWCOUNT = 0 INSERT INTO buku (kode_buku, judul, penulis, lokasi_rak, tersedia, kategori, tahun, foto_path) VALUES (@k,@j,@p,@r,@t,@c,@y,@f);";
        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@k", b.KodeBuku); cmd.Parameters.AddWithValue("@j", b.Judul); cmd.Parameters.AddWithValue("@p", b.Penulis); cmd.Parameters.AddWithValue("@r", b.LokasiRak); cmd.Parameters.AddWithValue("@t", b.Tersedia); cmd.Parameters.AddWithValue("@c", b.Kategori); cmd.Parameters.AddWithValue("@y", b.Tahun); cmd.Parameters.AddWithValue("@f", NullIfEmpty(b.FotoPath));
        cmd.ExecuteNonQuery();
    }

    public static void SimpanTransaksi(Transaksi t)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        SimpanTransaksi(conn, null, t);
    }

    private static void SimpanTransaksi(SqlConnection conn, SqlTransaction? tx, Transaksi t)
    {
        const string sql = @"UPDATE transaksi SET kode_buku=@k, judul_buku=@j, nama_peminjam=@p, tanggal_pinjam=@tp, tanggal_kembali=@tk, status_peminjaman=@s, nis_peminjam=@n WHERE id_transaksi=@id;
                             IF @@ROWCOUNT = 0 INSERT INTO transaksi (id_transaksi, kode_buku, judul_buku, nama_peminjam, tanggal_pinjam, tanggal_kembali, status_peminjaman, nis_peminjam) VALUES (@id,@k,@j,@p,@tp,@tk,@s,@n);";
        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@id", t.IdTransaksi); cmd.Parameters.AddWithValue("@k", t.KodeBuku); cmd.Parameters.AddWithValue("@j", t.JudulBuku); cmd.Parameters.AddWithValue("@p", t.NamaPeminjam); cmd.Parameters.AddWithValue("@tp", t.TanggalPinjam); cmd.Parameters.AddWithValue("@tk", t.TanggalKembali); cmd.Parameters.AddWithValue("@s", t.StatusPeminjaman); cmd.Parameters.AddWithValue("@n", NullIfEmpty(t.NisPeminjam));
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
