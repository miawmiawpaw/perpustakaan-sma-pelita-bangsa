using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.AppShell;

/// <summary>
/// Konteks sesi login yang dibagikan ke setiap view: service, pengguna (Siswa/Pustakawan), navigasi, toast.
/// </summary>
public sealed class AppSession
{
    private readonly Action<string, object?> _navigate;
    private readonly Action _logout;
    private readonly Control _toastHost;

    public AppSession(PerpustakaanService service, Pengguna user, ProfilPengguna profil,
        Action<string, object?> navigate, Action logout, Control toastHost)
    {
        Service = service;
        User = user;
        Profil = profil;
        _navigate = navigate;
        _logout = logout;
        _toastHost = toastHost;
    }

    public PerpustakaanService Service { get; }
    public Pengguna User { get; }
    public ProfilPengguna Profil { get; }
    public bool IsPetugas => User is Pustakawan;
    public DateTime HariIni => DateTime.Today;

    public void Navigate(string key, object? arg = null) => _navigate(key, arg);
    public void Logout() => _logout();
    public void Toast(string judul, string detail, Color fill) => ToastCard.Show(_toastHost, judul, detail, fill);
}
