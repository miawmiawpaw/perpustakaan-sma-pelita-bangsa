using System.Globalization;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Services;

/// <summary>
/// Aturan tanggal peminjaman: batas kembali, sisa hari, dan keterlambatan.
/// </summary>
public static class Peminjaman
{
    public static DateTime BatasKembali(DateTime tanggalPinjam) =>
        tanggalPinjam.Date.AddDays(PerpustakaanService.BatasHariPinjam);

    public static bool SedangDipinjam(Transaksi t) =>
        t.StatusPeminjaman.StartsWith("Dipinjam", StringComparison.OrdinalIgnoreCase);

    public static DateTime? TanggalPinjam(Transaksi t) =>
        DateTime.TryParse(t.TanggalPinjam, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.Date : null;

    public static DateTime? BatasKembali(Transaksi t) =>
        TanggalPinjam(t) is DateTime d ? BatasKembali(d) : null;

    public static int HariTerlambat(Transaksi t, DateTime hariIni)
    {
        if (!SedangDipinjam(t) || BatasKembali(t) is not DateTime batas) return 0;
        return Math.Max(0, (hariIni.Date - batas).Days);
    }

    public static int SisaHari(Transaksi t, DateTime hariIni)
    {
        if (!SedangDipinjam(t) || BatasKembali(t) is not DateTime batas) return 0;
        return Math.Max(0, (batas - hariIni.Date).Days);
    }
}
