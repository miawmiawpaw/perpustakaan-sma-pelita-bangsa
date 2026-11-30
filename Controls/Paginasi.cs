namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>Baris tombol halaman (← 1 2 3 →) yang dipakai Katalog, Data siswa, dan Laporan.</summary>
public static class Paginasi
{
    public const int PerHalamanTabel = 10;

    public static int HalamanMaks(int jumlah, int perHalaman) => Math.Max(0, (jumlah - 1) / perHalaman);

    public static Control Buat(int halaman, int halamanMaks, Action<int> ke, int width)
    {
        var row = UiKit.Stack(FlowDirection.LeftToRight, Theme.S(10));
        Control Tombol(string text, bool aktif, int tujuan, bool enabled = true, string? nama = null)
        {
            var b = new BrutalButton
            {
                Text = text, Variant = aktif ? BrutalVariant.Ink : BrutalVariant.White,
                ButtonHeight = Theme.S(36), Radius = Theme.S(18), Flat = true, Enabled = enabled,
                Font = Theme.Fonts.Body(12, bold: true), AccessibleName = nama ?? "Halaman " + text,
            };
            b.Size = new Size(Theme.S(40), Theme.S(40));
            b.Click += (_, _) => ke(tujuan);
            return b;
        }
        row.Add(Tombol("←", false, halaman - 1, halaman > 0, "Halaman sebelumnya"));
        for (int i = 0; i <= halamanMaks; i++) row.Add(Tombol((i + 1).ToString(), i == halaman, i));
        row.Add(Tombol("→", false, halaman + 1, halaman < halamanMaks, "Halaman berikutnya"));
        row.Margin = new Padding(Math.Max(0, (width - row.GetPreferredSize(Size.Empty).Width) / 2), Theme.S(8), 0, 0);
        return row;
    }
}
