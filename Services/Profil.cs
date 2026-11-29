using System.Diagnostics;

namespace PerpustakaanPelitaBangsa.Services;

/// <summary>
/// Pencatat waktu gambar asli, hanya aktif bila PERPUSTAKAAN_PROFIL=1. Hasilnya ditulis ke profil.log
/// di samping .exe saat jendela ditutup: per layar dan jenis kejadian, jumlah, median, p95, dan terlama.
/// </summary>
public static class Profil
{
    public static readonly bool Aktif = Environment.GetEnvironmentVariable("PERPUSTAKAAN_PROFIL") == "1";
    public static string Layar = "(login)";
    private static readonly Dictionary<(string, string), List<double>> _data = new();

    public static long Mulai() => Aktif ? Stopwatch.GetTimestamp() : 0;

    public static void Selesai(string jenis, long mulai)
    {
        if (!Aktif) return;
        double ms = Stopwatch.GetElapsedTime(mulai).TotalMilliseconds;
        if (!_data.TryGetValue((Layar, jenis), out var l)) _data[(Layar, jenis)] = l = new();
        l.Add(ms);
    }

    public static void Tulis()
    {
        if (!Aktif || _data.Count == 0) return;
        var baris = new List<string> { $"# {DateTime.Now:yyyy-MM-dd HH:mm:ss}  skala {Theme.Scale:F2}  (ms)", $"{"layar",-12}{"kejadian",-10}{"n",6}{"median",8}{"p95",8}{"maks",8}{">16ms",7}" };
        foreach (var ((layar, jenis), l) in _data.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2))
        {
            var s = l.OrderBy(x => x).ToList();
            baris.Add($"{layar,-12}{jenis,-10}{s.Count,6}{s[s.Count / 2],8:F1}{s[(int)(s.Count * 0.95)],8:F1}{s[^1],8:F1}{s.Count(x => x > 16),7}");
        }
        try { File.AppendAllLines(Path.Combine(AppContext.BaseDirectory, "profil.log"), baris.Append("")); } catch { /* pencatat tidak boleh mengganggu aplikasi */ }
    }
}
