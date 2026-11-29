using PerpustakaanPelitaBangsa.Services;
using System.Runtime.InteropServices;

namespace PerpustakaanPelitaBangsa.Forms.AppShell;

/// <summary>
/// Area konten yang bisa di-scroll. WS_EX_COMPOSITED membuat Windows menyusun seluruh isi (semua
/// kontrol anak) menjadi satu frame sebelum ditampilkan, jadi saat scroll tidak terlihat kontrol
/// yang tergambar satu per satu.
/// </summary>
public sealed class WorkspacePanel : Panel
{
    private const int WS_EX_COMPOSITED = 0x02000000;

    public WorkspacePanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void WndProc(ref Message m)
    {
        if (!Profil.Aktif) { base.WndProc(ref m); return; }
        // WM_PAINT dengan WS_EX_COMPOSITED menggambar seluruh isi; scroll dan roda mouse memicunya.
        string? jenis = m.Msg switch { 0x000F => "gambar", 0x0115 => "scroll", 0x020A => "roda", _ => null };
        long t = jenis != null ? Profil.Mulai() : 0;
        base.WndProc(ref m);
        if (jenis != null) Profil.Selesai(jenis, t);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_COMPOSITED;
            return cp;
        }
    }
}

/// <summary>
/// Menahan gambar sebuah kontrol (WM_SETREDRAW) selama isinya dibangun ulang; saat dilepas,
/// kontrol digambar ulang sekali secara utuh.
/// </summary>
public sealed class TahanGambar : IDisposable
{
    private const int WM_SETREDRAW = 0x000B;
    private readonly Control _control;
    private readonly bool _aktif;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public TahanGambar(Control control)
    {
        _control = control;
        _aktif = control.IsHandleCreated;
        if (_aktif) SendMessage(control.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
    }

    public void Dispose()
    {
        if (!_aktif || _control.IsDisposed) return;
        SendMessage(_control.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
        _control.Invalidate(true);
    }
}
