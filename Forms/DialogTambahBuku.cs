using static PerpustakaanPelitaBangsa.Theme;
using PerpustakaanPelitaBangsa.Controls;
using PerpustakaanPelitaBangsa.Helpers;
using PerpustakaanPelitaBangsa.Models;

namespace PerpustakaanPelitaBangsa.Forms;

/// <summary>Dialog tambah/ubah buku (petugas). Field dan validasi sama seperti versi lama, gaya Figma.</summary>
public sealed class DialogTambahBuku : BrutalDialog
{
    private readonly BrutalTextBox _kode, _judul, _penulis, _rak, _tahun;
    private readonly ComboBox _kategori;
    private readonly PictureBox _preview;
    private string _fotoPath = "";

    public Buku? HasilBuku { get; private set; }

    public DialogTambahBuku(Buku? existing = null, IEnumerable<string>? kategoriAda = null)
        : base(existing == null ? "Tambah buku" : "Ubah data buku",
               existing == null ? "Isi data buku baru. Kode buku harus unik." : $"Perbarui data {existing.KodeBuku}.")
    {
        var p = Theme.Current;
        int half = (LebarIsi - S(16)) / 2;

        BrutalTextBox Input(string label, string placeholder, int width, FlowLayoutPanel target, int gap = 12)
        {
            var col = UiKit.Stack(gap: S(6));
            col.Add(Label(label));
            var tb = new BrutalTextBox(placeholder, null) { Width = width };
            tb.Inner.AccessibleName = label;
            col.Add(tb);
            target.Add(col, S(gap));
            return tb;
        }

        var row1 = UiKit.Stack(FlowDirection.LeftToRight, S(16));
        _kode = Input("Kode buku", "BK-010", half, row1, 0);
        _tahun = Input("Tahun terbit", "2026", half, row1, 16);
        Isi.Add(row1, S(18));
        _judul = Input("Judul", "Judul buku", LebarIsi, Isi);
        _penulis = Input("Penulis", "Nama penulis", LebarIsi, Isi);

        var row2 = UiKit.Stack(FlowDirection.LeftToRight, S(16));
        _rak = Input("Lokasi rak", "F-03 · B2 · 014", half, row2, 0);
        var kcol = UiKit.Stack(gap: S(6));
        kcol.Add(Label("Kategori"));
        _kategori = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Fonts.Body(14),
            BackColor = p.Surface,
            ForeColor = p.Ink,
            Width = half - Theme.Metrics.Shadow,
            AccessibleName = "Kategori",
        };
        var daftar = new[] { "Fiksi Indonesia", "Pengembangan diri", "Pendidikan", "Sains", "Sejarah", "Umum" }
            .Concat(kategoriAda ?? Array.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        _kategori.Items.AddRange(daftar);
        _kategori.SelectedIndex = 0;
        kcol.Add(_kategori, S(10));
        row2.Add(kcol, S(16));
        Isi.Add(row2, S(12));

        // Sampul
        Isi.Add(Label("Foto sampul (opsional)"), S(14));
        var fotoRow = UiKit.Stack(FlowDirection.LeftToRight, S(16));
        _preview = new PictureBox { Size = new Size(S(72), S(100)), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, BackColor = p.SurfaceWarm };
        fotoRow.Add(_preview);
        var pilih = new BrutalButton { Text = "Pilih foto", Glyph = "↗", Variant = BrutalVariant.White }.FitText();
        pilih.Click += (_, _) => PilihFoto();
        fotoRow.Add(pilih);
        Isi.Add(fotoRow, S(6));

        if (existing != null)
        {
            _kode.Text = existing.KodeBuku;
            _kode.Inner.ReadOnly = true;
            _judul.Text = existing.Judul;
            _penulis.Text = existing.Penulis;
            _rak.Text = existing.LokasiRak;
            _tahun.Text = existing.Tahun;
            _kategori.Text = existing.Kategori;
            _fotoPath = existing.FotoPath ?? "";
            _preview.Image = UiHelper.LoadCover(existing, _preview.Size);
        }

        var simpan = Tombol(existing == null ? "Simpan buku" : "Simpan perubahan");
        simpan.Click += (_, _) => Simpan();
        AcceptButton = simpan;
    }

    private void PilihFoto()
    {
        using var dlg = new OpenFileDialog { Filter = "Gambar|*.jpg;*.jpeg;*.png;*.bmp", Title = "Pilih foto sampul" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var image = Image.FromFile(dlg.FileName);
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "book-covers");
            Directory.CreateDirectory(folder);
            string target = Path.Combine(folder, $"{Guid.NewGuid():N}{Path.GetExtension(dlg.FileName).ToLowerInvariant()}");
            File.Copy(dlg.FileName, target, true);
            _fotoPath = Path.Combine("book-covers", Path.GetFileName(target));
            _preview.Image = new Bitmap(image);
            HapusError();
        }
        catch
        {
            TampilkanError("File foto tidak dapat dibaca.");
        }
    }

    private void Simpan()
    {
        string kode = _kode.Text.Trim(), judul = _judul.Text.Trim(), penulis = _penulis.Text.Trim();
        string rak = _rak.Text.Trim(), tahun = _tahun.Text.Trim();
        string kategori = string.IsNullOrWhiteSpace(_kategori.Text) ? "Umum" : _kategori.Text.Trim();

        foreach (var (tb, value, msg) in new[]
        {
            (_kode, kode, "Kode buku wajib diisi."),
            (_judul, judul, "Judul buku wajib diisi."),
            (_penulis, penulis, "Nama penulis wajib diisi."),
            (_rak, rak, "Lokasi rak wajib diisi."),
        })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                TampilkanError(msg);
                tb.Inner.Focus();
                return;
            }
        }
        if (new[] { kode, judul, penulis, rak, kategori, tahun }.Any(s => s.Contains('|')))
        {
            TampilkanError("Karakter | tidak boleh dipakai.");
            return;
        }
        if (!string.IsNullOrWhiteSpace(tahun) && (!int.TryParse(tahun, out int year) || year is < 1900 or > 2100))
        {
            TampilkanError("Tahun harus berupa 4 digit antara 1900 dan 2100.");
            _tahun.Inner.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(tahun)) tahun = DateTime.Now.Year.ToString();

        HasilBuku = new Buku(kode, judul, penulis, rak, true, kategori, tahun, _fotoPath);
        DialogResult = DialogResult.OK;
        Close();
    }
}
