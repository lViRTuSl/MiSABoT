#if NETFRAMEWORK
namespace System.Collections.Generic
{

/// <summary>.NET Framework için küçük öncelik kuyruğu (Klavye kuyruğu birkaç öğe tutar).</summary>
public sealed class PriorityQueue<TElement, TPriority>
{
    readonly List<(TElement e, TPriority p)> l = new(); readonly IComparer<TPriority> c = Comparer<TPriority>.Default;
    public int Count => l.Count;
    public void Clear() => l.Clear();
    public void Enqueue(TElement e, TPriority p)
    {
        int i = l.Count; while (i > 0 && c.Compare(l[i - 1].p, p) > 0) i--;
        l.Insert(i, (e, p));
    }
    public TElement Dequeue()
    {
        if (l.Count == 0) throw new InvalidOperationException();
        var e = l[0].e; l.RemoveAt(0); return e;
    }
}
}
#endif

namespace MiSABoT
{
    /// <summary>.NET Framework 4.8 ile .NET 8 arasında ortak yardımcılar (exe'ye çalışma ortamı gömülmesin diye 4.8 hedeflenir).</summary>
    public static class Uyum
    {
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static long Clamp(long v, long a, long b) => v < a ? a : v > b ? b : v;
        public static string Hex(byte[] b) => BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
        public static string RastHex(int n) { var b = new byte[n]; using (var r = System.Security.Cryptography.RandomNumberGenerator.Create()) r.GetBytes(b); return Hex(b); }
        public static string Sha256Hex(System.IO.Stream s) { using var h = System.Security.Cryptography.SHA256.Create(); return Hex(h.ComputeHash(s)); }
        public static int Pid => System.Diagnostics.Process.GetCurrentProcess().Id;
        public static string ExeYolu => System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
        public static void Tasi(string a, string b, bool ustune = false)
        {
            if (ustune && System.IO.File.Exists(b)) System.IO.File.Delete(b);
            System.IO.File.Move(a, b);
        }
        public static System.Net.Http.HttpResponseMessage Gonder(this System.Net.Http.HttpClient h, System.Net.Http.HttpRequestMessage r,
            System.Net.Http.HttpCompletionOption o = System.Net.Http.HttpCompletionOption.ResponseContentRead) => h.SendAsync(r, o).GetAwaiter().GetResult();
#if NETFRAMEWORK
        public static void Write(this System.IO.Stream s, byte[] b) => s.Write(b, 0, b.Length);
        public static string[] Split(this string s, string ayrac, StringSplitOptions o) => s.Split(new[] { ayrac }, o);
#endif
    }
}
