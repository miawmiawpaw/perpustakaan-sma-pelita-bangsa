using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Controls;

/// <summary>Kartu anggota lavender (Figma Beranda): avatar inisial, nama, kelas · NIS, barcode, status aktif.</summary>
public sealed class MemberCard : BrutalPanel
{
    public MemberCard(ProfilPengguna profil, int width, int height)
    {
        var p = Theme.Current;
        Fill = p.Lavender;
        Size = new Size(width, height);
        ContentPadding = new Padding(S(20));

        var avatar = new Bulat(UiKit.Inisial(profil.NamaLengkap), p.Surface) { Location = new Point(Padding.Left, Padding.Top) };
        Controls.Add(avatar);
        int teksX = avatar.Right + S(12);
        int teksW = width - Theme.Metrics.Shadow - S(20) - teksX;
        var nama = UiKit.Line(profil.NamaLengkap, Theme.Fonts.Display(20), p.OnAccent, teksW);
        nama.Location = new Point(teksX, Padding.Top - S(2));
        Controls.Add(nama);
        var kelas = UiKit.Line($"{profil.Kelas} · NIS {profil.Nis}", Theme.Fonts.Body(12), p.OnAccent, teksW);
        kelas.Location = new Point(nama.Left, nama.Bottom + S(2));
        Controls.Add(kelas);

        var label = UiKit.Text("KARTU ANGGOTA PERPUSTAKAAN", Theme.Fonts.Body(11), p.OnAccent);
        label.Location = new Point(Padding.Left, avatar.Bottom + S(18));
        Controls.Add(label);
        int inner = width - Padding.Horizontal;
        var barcode = new Barcode(profil.Nis) { Location = new Point(Padding.Left, label.Bottom + S(10)), Size = new Size(Math.Min(inner, S(190)), S(30)) };
        Controls.Add(barcode);
        var aktif = UiKit.Text("Aktif · Tahun ajaran 2026/2027", Theme.Fonts.Body(11), p.OnAccent);
        aktif.Location = new Point(Padding.Left, barcode.Bottom + S(12));
        Controls.Add(aktif);
    }

    /// <summary>Lingkaran bergaris berisi inisial.</summary>
    public sealed class Bulat : Control
    {
        private readonly Color _fill;
        public Bulat(string text, Color fill, int size = 42)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = text;
            _fill = fill;
            Size = new Size(S(size), S(size));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            BrutalDraw.Prepare(g);
            var r = new RectangleF(S(1), S(1), Width - S(3), Height - S(3));
            using (var b = new SolidBrush(_fill)) g.FillEllipse(b, r);
            using (var pen = new Pen(Theme.Current.Border, Theme.Metrics.Border)) g.DrawEllipse(pen, r);
            using var f = Theme.Fonts.Display(Height / Theme.Scale * 0.38f);
            BrutalDraw.Text(g, Text, f, Theme.Current.Ink, r, StringAlignment.Center, StringAlignment.Center);
        }
    }

    /// <summary>Barcode dekoratif yang konsisten untuk satu NIS.</summary>
    private sealed class Barcode : Control
    {
        private readonly string _seed;
        public Barcode(string seed)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _seed = string.IsNullOrEmpty(seed) ? "0000" : seed;
            AccessibleName = $"Barcode NIS {seed}";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using var b = new SolidBrush(Theme.Current.OnAccent);
            float x = 0;
            int i = 0;
            while (x < Width)
            {
                int d = _seed[i % _seed.Length] - '0' + i;
                float w = S(1f + d % 3);
                e.Graphics.FillRectangle(b, x, 0, w, Height);
                x += w + S(1f + (d * 7) % 3);
                i++;
            }
        }
    }
}
