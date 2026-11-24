using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Forms.AppShell;
using PerpustakaanPelitaBangsa.Models;
using PerpustakaanPelitaBangsa.Services;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Aksi petugas atas buku: tambah, ubah, hapus, pinjamkan. Dipakai Katalog dan Detail.</summary>
public static class AksiBuku
{
    public static void Tambah(AppSession ctx, IWin32Window owner, Action selesai)
    {
        using var dlg = new DialogTambahBuku(null, ctx.Service.DaftarKategori());
        if (dlg.ShowDialog(owner) != DialogResult.OK || dlg.HasilBuku is not Buku baru) return;
        var res = ctx.Service.TambahBuku(baru);
        if (!res.Sukses) { MessageBox.Show(owner, res.Pesan, "Tambah buku", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        ctx.Toast("Buku tersimpan ✦", $"{baru.Judul} · {baru.KodeBuku} masuk katalog.", Theme.Current.Mint);
        selesai();
    }

    /// <summary>Baris tombol petugas di Detail buku.</summary>
    public static Control Tombol(AppSession ctx, IWin32Window owner, Buku buku)
    {
        var row = UiKit.Stack(FlowDirection.LeftToRight, S(14));
        if (buku.Tersedia)
        {
            var pinjam = new BrutalButton { Text = "Pinjamkan", Glyph = "↗" }.FitText();
            pinjam.Click += (_, _) => Pinjamkan(ctx, owner, buku, () => ctx.Navigate("DETAIL", buku));
            row.Add(pinjam);
        }
        else
        {
            var kembali = new BrutalButton { Text = "Catat pengembalian", Glyph = "↗", Variant = BrutalVariant.Mint }.FitText();
            kembali.Click += (_, _) => ctx.Navigate("SIRKULASI");
            row.Add(kembali);
        }
        var ubah = new BrutalButton { Text = "Ubah", Variant = BrutalVariant.White }.FitText();
        ubah.Click += (_, _) =>
        {
            using var dlg = new DialogTambahBuku(buku, ctx.Service.DaftarKategori());
            if (dlg.ShowDialog(owner) != DialogResult.OK || dlg.HasilBuku is not Buku b) return;
            var res = ctx.Service.UbahBuku(buku.KodeBuku, b.Judul, b.Penulis, b.LokasiRak, b.Kategori, b.Tahun, b.FotoPath ?? "");
            ctx.Toast(res.Sukses ? "Data buku diperbarui ✦" : "Gagal menyimpan", res.Pesan, res.Sukses ? Theme.Current.Mint : Theme.Current.Pink);
            ctx.Navigate("DETAIL", buku);
        };
        row.Add(ubah);
        var hapus = new BrutalButton { Text = "Hapus", Variant = BrutalVariant.Pink }.FitText();
        hapus.Click += (_, _) =>
        {
            var ok = MessageBox.Show(owner, $"Hapus \"{buku.Judul}\" ({buku.KodeBuku}) dari katalog?\nData ini tidak bisa dikembalikan.",
                "Hapus buku", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (ok != DialogResult.Yes) return;
            var res = ctx.Service.HapusBukuAman(buku.KodeBuku);
            ctx.Toast(res.Sukses ? "Buku dihapus" : "Tidak bisa dihapus", res.Pesan, res.Sukses ? Theme.Current.Mint : Theme.Current.Pink);
            if (res.Sukses) ctx.Navigate("KATALOG");
        };
        row.Add(hapus);
        return row;
    }

    public static void Pinjamkan(AppSession ctx, IWin32Window owner, Buku buku, Action selesai)
    {
        using var dlg = new DialogPinjamBuku(ctx.Service, buku);
        if (dlg.ShowDialog(owner) != DialogResult.OK || dlg.HasilTransaksi is not Transaksi t) return;
        ToastBerhasilPinjam(ctx, t);
        selesai();
    }

    /// <summary>Toast Figma "Yeay, berhasil dipinjam!".</summary>
    public static void ToastBerhasilPinjam(AppSession ctx, Transaksi t)
    {
        string batas = Peminjaman.BatasKembali(t) is DateTime d ? UiKit.FormatTanggal(d) : "-";
        string pendek = Peminjaman.BatasKembali(t) is DateTime d2 ? d2.ToString("d MMMM", System.Globalization.CultureInfo.GetCultureInfo("id-ID")) : "";
        ctx.Toast($"Yeay, berhasil dipinjam! 🎉 Jangan lupa balikin tanggal {pendek}~", $"{t.JudulBuku} · {t.NamaPeminjam} · kembali {batas}", Theme.Current.Mint);
    }
}
