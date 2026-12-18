using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace MiSABoT;

/// <summary>Kullanıcının oyunda bastığı tuşları dinler (yalnız kayıt: öğrenme ve istatistik için). Kendi gönderdiğimiz tuşları saymaz.</summary>
public static class KlavyeKanca
{
    [StructLayout(LayoutKind.Sequential)] struct KBD { public uint vk, scan, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    delegate IntPtr Proc(int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, Proc f, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);

    static readonly Dictionary<uint, string> BEYAZ = Enumerable.Range(0, 10).ToDictionary(i => (uint)(0x30 + i), i => i.ToString())
        .Concat(Enumerable.Range(0, 5).ToDictionary(i => (uint)(0x70 + i), i => $"F{i + 1}"))
        .Concat(new Dictionary<uint, string> { [0x51] = "q", [0x45] = "e", [0x52] = "r", [0x5A] = "z", [0x09] = "TAB", [0x20] = "SPACE" }).ToDictionary(x => x.Key, x => x.Value);
    static readonly HashSet<uint> basili = new(); static readonly ConcurrentQueue<(double t, uint vk, bool alt)> kuyruk = new();
    static Proc cb; static IntPtr kanca;

    static IntPtr Isle(int n, IntPtr w, IntPtr l)
    {
        if (n == 0)
        {
            var k = Marshal.PtrToStructure<KBD>(l); int m = (int)w;
            if (m is 0x100 or 0x104)
            {
                lock (basili)
                    if (basili.Add(k.vk) && (k.flags & 0x10) == 0 && k.extra != WinPlatform.ISARET && kuyruk.Count < 2000)
                        kuyruk.Enqueue((Zaman.Simdi, k.vk, basili.Contains(0x12) || basili.Contains(0xA4) || basili.Contains(0xA5)));
            }
            else if (m is 0x101 or 0x105) lock (basili) basili.Remove(k.vk);
        }
        return CallNextHookEx(IntPtr.Zero, n, w, l);
    }

    public static void Baslat()
    {
        new Thread(() =>
        {
            cb = Isle; kanca = SetWindowsHookEx(13, cb, GetModuleHandle(null), 0);
            if (kanca == IntPtr.Zero) { Gunluk.Yaz("Klavye dinleme açılamadı"); return; }
            while (D.Calis && GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
            UnhookWindowsHookEx(kanca);
        }) { IsBackground = true, Name = "kanca" }.Start();
        new Thread(() =>
        {
            while (D.Calis)
            {
                Thread.Sleep(50);
                if (D.Sohbet && Zaman.Simdi - D.SohbetT > 30) D.Sohbet = false;
                while (kuyruk.TryDequeue(out var x))
                {
                    if (!D.Oyunda) continue;
                    if (D.Sohbet) D.SohbetT = x.t;
                    if (x.vk == 0x0D) { D.Sohbet = !D.Sohbet; D.SohbetT = x.t; continue; }
                    if (x.vk == 0x1B) { D.Sohbet = false; continue; }
                    if (D.Sohbet || !BEYAZ.TryGetValue(x.vk, out var ad)) continue;
                    if (x.alt && char.IsDigit(ad[0])) ad = "ALT+" + ad;
                    try { Vt.Olay("tus", ad, "kullanici"); } catch { }
                    if (D.PotTus.TryGetValue(ad.ToLowerInvariant(), out var b)) D.PotSay.AddOrUpdate(b, 1, (_, v) => v + 1);
                }
            }
        }) { IsBackground = true, Name = "kanca_isle" }.Start();
    }
}
