using System.Text.Json;

namespace PerpustakaanPelitaBangsa.Forms.AppShell;

/// <summary>
/// Preferensi tampilan yang diingat antar sesi: mode gelap, ukuran/posisi jendela, dan peran terakhir di login.
/// Disimpan sebagai pengaturan.json di samping .exe. Bukan data penting: file rusak/hilang = pakai bawaan.
/// </summary>
public sealed class Pengaturan
{
    public bool Gelap { get; set; }
    public string Peran { get; set; } = "siswa";
    public bool Maksimal { get; set; } = true;
    public int X { get; set; }
    public int Y { get; set; }
    public int Lebar { get; set; }
    public int Tinggi { get; set; }

    public static string PathBawaan => Path.Combine(AppContext.BaseDirectory, "pengaturan.json");

    public static Pengaturan Muat(string? path = null)
    {
        try { return JsonSerializer.Deserialize<Pengaturan>(File.ReadAllText(path ?? PathBawaan)) ?? new(); }
        catch { return new(); }
    }

    public void Simpan(string? path = null)
    {
        try { File.WriteAllText(path ?? PathBawaan, JsonSerializer.Serialize(this)); }
        catch { /* preferensi opsional */ }
    }

    /// <summary>Ukuran jendela tersimpan, bila masih masuk akal dan terlihat di salah satu layar.</summary>
    public Rectangle? Bingkai(Size minimum)
    {
        var r = new Rectangle(X, Y, Lebar, Tinggi);
        if (Lebar < minimum.Width || Tinggi < minimum.Height) return null;
        return Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r)) ? r : null;
    }
}
