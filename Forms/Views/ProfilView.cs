using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;

namespace PerpustakaanPelitaBangsa.Forms.Views;

/// <summary>Profil siswa (tidak ada di Figma; disusun dari kartu anggota, tabel data, dan stat tile).</summary>
public sealed class ProfilView : AppView
{
    public override string Judul => "Profil";
    public override string Subjudul => "Data keanggotaan lo di perpustakaan.";

    protected override void Bangun(FlowLayoutPanel col, int width)
    {
        var p = Theme.Current;
        var profil = Ctx.Profil;

        var top = Row(20);
        int cardW = Math.Max(S(300), (int)(width * 0.36));
        var member = new MemberCard(profil, cardW, S(220));
        top.Add(member);

        int dataW = width - cardW - S(20);
        var data = new BrutalPanel { Width = dataW, Height = S(220), ContentPadding = new Padding(S(22)) };
        var dcol = UiKit.Stack(gap: S(12));
        dcol.Add(UiKit.Text("Data diri", Theme.Fonts.Display(20), p.Ink));
        void Baris(string label, string isi)
        {
            var r = new Panel { Width = dataW - S(48), Height = S(22), BackColor = Color.Transparent };
            r.Controls.Add(UiKit.Text(label, Theme.Fonts.Body(12), p.Muted));
            var v = UiKit.Text(isi, Theme.Fonts.Body(13, bold: true), p.Ink);
            v.Location = new Point(S(160), 0);
            r.Controls.Add(v);
            dcol.Add(r);
        }
        Baris("Nama lengkap", profil.NamaLengkap);
        Baris("NIS", profil.Nis);
        Baris("Kelas", profil.Kelas);
        Baris("Username", profil.Username);
        Baris("Peran", "Siswa · anggota aktif");
        dcol.Location = new Point(data.Padding.Left, data.Padding.Top);
        data.Controls.Add(dcol);
        data.Height = Math.Max(S(220), dcol.GetPreferredSize(Size.Empty).Height + data.Padding.Vertical);
        member.Height = data.Height;
        top.Add(data);
        col.Add(top);

        var (dipinjam, telat, kembali) = Ctx.Service.StatistikSiswa(profil, Ctx.HariIni);
        var stats = Row(20);
        int tw = Kolom(width, 3);
        stats.Add(new StatTile(StatTile.DuaDigit(dipinjam), "Sedang dipinjam", p.Mint) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(telat), "Terlambat", p.Pink) { Width = tw });
        stats.Add(new StatTile(StatTile.DuaDigit(kembali), "Sudah dikembalikan", p.Yellow) { Width = tw });
        col.Add(stats);

        col.Add(new InfoBanner($"Maksimal {Services.PerpustakaanService.KuotaPinjamMaksimal} buku sekaligus, {Services.PerpustakaanService.BatasHariPinjam} hari per pinjaman. Telat kena denda Rp {Services.PerpustakaanService.DendaPerHari:N0} per hari.",
            p.Yellow, "✦", "Aturan main perpustakaan").WithWidth(width));

        var keluar = new BrutalButton { Text = "Keluar akun", Glyph = "↗", Variant = BrutalVariant.White }.FitText();
        keluar.Click += (_, _) => Ctx.Logout();
        col.Add(keluar);
    }
}
