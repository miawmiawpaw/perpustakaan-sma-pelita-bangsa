namespace PerpustakaanPelitaBangsa.Services;

/// <summary>
/// Log error di samping .exe. Detail teknis (nama server, stack trace) masuk ke sini,
/// sedangkan pengguna hanya melihat pesan singkat.
/// </summary>
public static class CatatanError
{
    public static string Path => System.IO.Path.Combine(AppContext.BaseDirectory, "error.log");

    public static void Catat(Exception? ex) => Catat(ex, Path);

    /// <summary>Menambahkan error ke log. Tidak pernah melempar: gagal menulis log tidak boleh ikut menjatuhkan aplikasi.</summary>
    public static void Catat(Exception? ex, string path)
    {
        try { File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}"); }
        catch { /* log opsional */ }
    }
}
