using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MiSABoT;

/// <summary>İşletim sistemiyle tüm temas burada: pencere bulma, ekran yakalama, tuş/fare gönderme, ses. Bellek okuma yok.</summary>
public sealed class WinPlatform : IPlatform
{
    static readonly string[] HARIC = { "chrome", "msedge", "firefox", "opera", "brave", "discord", "python", "pythonw", "misayardimci", "misabot", "misakayit", "explorer", "code", "obs64", "obs32", "obs", "telegram", "whatsapp", "notepad" };
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTU { [FieldOffset(0)] public MOUSEINPUT m; [FieldOffset(0)] public KEYBDINPUT k; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTU u; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int size, w, h; public short planes, bits; public int comp, img, xp, yp, used, imp; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool f);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint op);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint start, uint lines, byte[] bits, ref BITMAPINFOHEADER bi, uint use);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int size);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("winmm.dll")] static extern bool PlaySound(byte[] s, IntPtr m, uint f);
    [DllImport("kernel32.dll")] static extern bool Beep(int hz, int ms);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);

    public static readonly IntPtr ISARET = (IntPtr)0x4D495341; // "MISA": kendi gönderdiğimiz girdiler (kanca bunları kullanıcı tuşu saymaz)
    readonly Dictionary<uint, string> adlar = new(); IntPtr sonH; double sonAra;

    public WinPlatform() { try { SetProcessDpiAwarenessContext((IntPtr)(-4)); } catch { } }

    string SurecAdi(uint pid)
    {
        lock (adlar)
        {
            if (adlar.TryGetValue(pid, out var a)) return a;
            try { a = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); } catch { a = ""; }
            if (adlar.Count > 500) adlar.Clear(); adlar[pid] = a; return a;
        }
    }

    public IntPtr OyunPenceresi(string baslik)
    {
        if (sonH != IntPtr.Zero && Zaman.Simdi - sonAra < 10 && IsWindowVisible(sonH) && Baslik(sonH).Contains(baslik, StringComparison.OrdinalIgnoreCase)) return sonH;
        IntPtr en = IntPtr.Zero; int puan = -1; var sb = new StringBuilder(512);
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h)) return true;
            sb.Clear(); GetWindowText(h, sb, 512); var t = sb.ToString();
            if (!t.Contains(baslik, StringComparison.OrdinalIgnoreCase)) return true;
            GetWindowThreadProcessId(h, out var pid); var ad = SurecAdi(pid);
            if (HARIC.Contains(ad) || pid == Uyum.Pid) return true;
            if (!IsIconic(h) && GetClientRect(h, out var r) && (r.R < 200 || r.B < 150)) return true;
            int p = (ad.StartsWith("misa") ? 10 : 0) + (IsIconic(h) ? 0 : 5);
            if (p > puan) { puan = p; en = h; }
            return true;
        }, IntPtr.Zero);
        sonH = en; sonAra = Zaman.Simdi; return en;
    }

    static string Baslik(IntPtr h) { var sb = new StringBuilder(512); GetWindowText(h, sb, 512); return sb.ToString(); }

    public Dikdortgen? PencereRect(IntPtr h)
    {
        if (h == IntPtr.Zero || IsIconic(h) || !GetClientRect(h, out var r)) return null;
        var p = new POINT(); if (!ClientToScreen(h, ref p)) return null;
        int w = r.R - r.L, y = r.B - r.T; return w < 200 || y < 150 ? null : new Dikdortgen(p.X, p.Y, w, y);
    }

    public IntPtr OndekiPencere() => GetForegroundWindow();

    public bool OnePlana(IntPtr h)
    {
        if (h == IntPtr.Zero) return false;
        if (GetForegroundWindow() == h) return true;
        if (IsIconic(h)) ShowWindow(h, 9);
        uint ben = GetCurrentThreadId(), on = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        bool bag = on != 0 && on != ben && AttachThreadInput(ben, on, true);
        try { BringWindowToTop(h); SetForegroundWindow(h); } finally { if (bag) AttachThreadInput(ben, on, false); }
        Thread.Sleep(150); return GetForegroundWindow() == h;
    }

    public Goruntu Yakala(Dikdortgen r)
    {
        int w = Math.Max(1, r.W), y = Math.Max(1, r.H);
        var ekran = GetDC(IntPtr.Zero); var dc = CreateCompatibleDC(ekran); var bmp = CreateCompatibleBitmap(ekran, w, y); var eski = SelectObject(dc, bmp);
        try
        {
            BitBlt(dc, 0, 0, w, y, ekran, r.X, r.Y, 0x00CC0020 | 0x40000000);
            var bi = new BITMAPINFOHEADER { size = 40, w = w, h = -y, planes = 1, bits = 32 }; var p = new byte[w * y * 4];
            SelectObject(dc, eski); GetDIBits(dc, bmp, 0, (uint)y, p, ref bi, 0);
            for (int i = 3; i < p.Length; i += 4) p[i] = 255;
            return new Goruntu(w, y, p);
        }
        finally { DeleteObject(bmp); DeleteDC(dc); ReleaseDC(IntPtr.Zero, ekran); }
    }

    public bool TusBasili(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;
    public (int x, int y) Fare() { GetCursorPos(out var p); return (p.X, p.Y); }
    public void ImlecKoy(int x, int y) => SetCursorPos(x, y);

    public void FareMutlak(double x, double y)
    {
        int vx = GetSystemMetrics(76), vy = GetSystemMetrics(77), vw = Math.Max(1, GetSystemMetrics(78)), vh = Math.Max(1, GetSystemMetrics(79));
        var i = new INPUT { type = 0 };
        i.u.m = new MOUSEINPUT { dx = (int)Math.Round((x - vx) * 65535.0 / (vw - 1)), dy = (int)Math.Round((y - vy) * 65535.0 / (vh - 1)), flags = 0x0001 | 0x8000 | 0x4000, extra = ISARET };
        SendInput(1, new[] { i }, Marshal.SizeOf<INPUT>());
    }

    public void FareDugme(bool sag, bool yukari)
    {
        uint f = sag ? (yukari ? 0x0010u : 0x0008u) : (yukari ? 0x0004u : 0x0002u);
        var i = new INPUT { type = 0 }; i.u.m = new MOUSEINPUT { flags = f, extra = ISARET };
        SendInput(1, new[] { i }, Marshal.SizeOf<INPUT>());
    }

    static readonly HashSet<int> GENIS = new() { 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x24, 0x23, 0x21, 0x22 };
    public void TusGonder(IList<int> vk, bool yukari)
    {
        var l = new INPUT[vk.Count];
        for (int n = 0; n < vk.Count; n++)
        {
            uint sc = MapVirtualKey((uint)vk[n], 0); uint f = 0x0008 | (yukari ? 0x0002u : 0) | (GENIS.Contains(vk[n]) ? 0x0001u : 0);
            l[n] = new INPUT { type = 1 }; l[n].u.k = new KEYBDINPUT { scan = (ushort)sc, flags = f, extra = ISARET };
        }
        SendInput((uint)l.Length, l, Marshal.SizeOf<INPUT>());
    }

    public bool EkranGorunur(IEnumerable<Dikdortgen> bolgeler)
    {
        var oyun = D.Hwnd; if (oyun == IntPtr.Zero) return false;
        foreach (var b in bolgeler)
        {
            var p = new POINT { X = b.X + b.W / 2, Y = b.Y + b.H / 2 };
            if (GetAncestor(WindowFromPoint(p), 2) != oyun) return false;
        }
        return true;
    }

    public void SesCal(byte[] wav) { try { PlaySound(wav, IntPtr.Zero, 0x0004 | 0x0002); } catch { } }
    public void Bip(int hz, int ms) { try { Beep(Uyum.Clamp(hz, 37, 32767), ms); } catch { } }
}
