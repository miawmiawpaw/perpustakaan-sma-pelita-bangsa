namespace PerpustakaanPelitaBangsa.Models;

/// <summary>
/// Profil akun dari tabel pengguna. Nis/Kelas kosong untuk petugas.
/// </summary>
public record ProfilPengguna(string Username, string Role, string NamaLengkap, string Nis, string Kelas)
{
    public bool IsSiswa => Role.Equals("siswa", StringComparison.OrdinalIgnoreCase);
}
