using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace MisaKayit;

// Oyun penceresi öndeyken yalnız onun iç alanının küçük JPEG karesi (başka pencere/masaüstü alınmaz).
static class Ekran
{
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [DllImport("user32")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern bool IsIconic(IntPtr h);

    static readonly ImageCodecInfo jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
    public static bool SiyahUyarildi;

    public static IntPtr Pencere(HashSet<int> pids)
    {
        IntPtr bulunan = IntPtr.Zero;
        N.EnumProc f = (h, l) =>
        {
            if (!N.IsWindowVisible(h)) return true;
            var sb = new StringBuilder(256); N.GetWindowText(h, sb, 256);
            if (!sb.ToString().Contains("Misa Online", StringComparison.OrdinalIgnoreCase)) return true;
            N.GetWindowThreadProcessId(h, out uint pid);
            if (pids.Contains((int)pid)) { bulunan = h; return false; }
            return true;
        };
        N.EnumWindows(f, IntPtr.Zero); GC.KeepAlive(f);
        return bulunan;
    }

    // 0 = alındı, 1 = pencere önde değil, 2 = siyah kare
    public static int Kaydet(IntPtr h, string yol, int genislik = 1280, long kalite = 65)
    {
        if (h == IntPtr.Zero || IsIconic(h) || GetForegroundWindow() != h) return 1;
        if (!GetClientRect(h, out var r)) return 1;
        int w = r.R - r.L, hh = r.B - r.T; if (w < 200 || hh < 150) return 1;
        var p = new POINT(); ClientToScreen(h, ref p);
        using var tam = new Bitmap(w, hh, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(tam)) g.CopyFromScreen(p.X, p.Y, 0, 0, new Size(w, hh));
        int top = 0; for (int i = 1; i <= 8; i++) for (int j = 1; j <= 8; j++) { var c = tam.GetPixel(w * i / 9, hh * j / 9); top += c.R + c.G + c.B; }
        if (top < 64 * 30) return 2;
        int nw = Math.Min(genislik, w), nh = hh * nw / w;
        using var kucuk = new Bitmap(nw, nh, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(kucuk)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(tam, 0, 0, nw, nh); }
        using var ep = new EncoderParameters(1); ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, kalite);
        kucuk.Save(yol, jpeg, ep);
        return 0;
    }
}

// Paketlerdeki Unreal adlarını (Msg_*, PL_*, BP_*, IA_* …) 0-7 bit kaymayla arar; canlı yorum ve olaylar.csv için.
static class Adlar
{
    static bool Harf(int c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';

    public static IEnumerable<string> Bul(byte[] b, int off, int len)
    {
        var tek = new HashSet<string>();
        var s = new byte[len];
        for (int k = 0; k < 8; k++)
        {
            for (int i = 0; i < len; i++)
            {
                int x = b[off + i] >> k; if (k > 0 && i + 1 < len) x |= b[off + i + 1] << (8 - k);
                s[i] = (byte)x;
            }
            int bas = -1;
            for (int i = 0; i <= len; i++)
            {
                if (i < len && Harf(s[i])) { if (bas < 0) bas = i; continue; }
                if (bas >= 0 && i - bas >= 6)
                {
                    var t = Encoding.ASCII.GetString(s, bas, Math.Min(i - bas, 64));
                    int us = t.IndexOf('_');
                    if (t[0] >= 'A' && t[0] <= 'Z' && us > 0 && us <= 12 && us < t.Length - 3 && t.Count(char.IsLetter) >= 5) tek.Add(t);
                }
                bas = -1;
            }
        }
        return tek;
    }
}
