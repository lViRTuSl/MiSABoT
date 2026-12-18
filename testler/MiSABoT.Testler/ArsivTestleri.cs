using System.Text;
using Xunit;

namespace MiSABoT.Testler;

public class ArsivTestleri
{
    const uint YEREL = 0xC0A80105, SUNUCU = 0x5DB8D822;   // 192.168.1.5, 93.184.216.34

    static byte[] Paket(int proto, uint kay, uint hed, int sp, int dp, byte[] yuk, byte bayrak = 0x18)
    {
        int ust = proto == 6 ? 20 : 8; var b = new byte[20 + ust + yuk.Length];
        b[0] = 0x45; b[2] = (byte)(b.Length >> 8); b[3] = (byte)b.Length; b[8] = 64; b[9] = (byte)proto;
        for (int i = 0; i < 4; i++) { b[12 + i] = (byte)(kay >> (24 - 8 * i)); b[16 + i] = (byte)(hed >> (24 - 8 * i)); }
        b[20] = (byte)(sp >> 8); b[21] = (byte)sp; b[22] = (byte)(dp >> 8); b[23] = (byte)dp;
        if (proto == 6) { b[32] = 0x50; b[33] = bayrak; }
        yuk.CopyTo(b, 20 + ust); return b;
    }

    static byte[] Ue(int seq, int ack, byte[] ek)
    {
        ulong h = 1 | ((ulong)ack << 4) | ((ulong)seq << 18); ulong v = 2 | (h << 6);
        var b = new byte[6 + ek.Length]; for (int i = 0; i < 6; i++) b[i] = (byte)(v >> (8 * i)); ek.CopyTo(b, 6); return b;
    }

    static byte[] Kaydir(string s, int k)
    {
        var a = Encoding.ASCII.GetBytes("xx" + s + "\0yy"); var b = new byte[a.Length + 1];
        for (int i = 0; i < a.Length; i++) { b[i] |= (byte)(a[i] << k); b[i + 1] |= (byte)(a[i] >> (8 - k)); }
        return b;
    }

    static byte[] ClientHello(string ad)
    {
        var sni = new List<byte>(); var n = Encoding.ASCII.GetBytes(ad);
        sni.AddRange(new byte[] { 0, 0, 0, (byte)(n.Length + 5), 0, (byte)(n.Length + 3), 0, 0, (byte)n.Length }); sni.AddRange(n);
        var hs = new List<byte> { 3, 3 }; hs.AddRange(new byte[32]); hs.Add(0); hs.AddRange(new byte[] { 0, 2, 0x13, 0x01 }); hs.AddRange(new byte[] { 1, 0 });
        hs.Add((byte)(sni.Count >> 8)); hs.Add((byte)sni.Count); hs.AddRange(sni);
        var m = new List<byte> { 1, 0, (byte)(hs.Count >> 8), (byte)hs.Count }; m.AddRange(hs);
        var r = new List<byte> { 22, 3, 1, (byte)(m.Count >> 8), (byte)m.Count }; r.AddRange(m); return r.ToArray();
    }

    static byte[] Rast(int n, int tohum) { var b = new byte[n]; new Random(tohum).NextBytes(b); return b; }

    [Fact]
    public void Siniflandirma()
    {
        Assert.Equal(("cozuldu", "ue-onay"), Ilk2(Arsiv.Siniflandir(Paket(17, YEREL, SUNUCU, 50000, 10803, Ue(10, 9, new byte[7])))));
        var ad = Arsiv.Siniflandir(Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(11, 10, Kaydir("PL_Empire_1_3", 3))));
        Assert.Equal("kismen", ad.durum); Assert.Equal("ue-ad", ad.sinif); Assert.Contains("PL_Empire_1_3", ad.ayrinti); Assert.Contains("seq=11", ad.ayrinti);
        Assert.Equal(("bilinmeyen", "ue-iris"), Ilk2(Arsiv.Siniflandir(Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(12, 10, Rast(300, 1))))));
        var tls = Arsiv.Siniflandir(Paket(6, YEREL, SUNUCU, 50001, 443, ClientHello("api.misaonline.com")));
        Assert.Equal(("sifreli", "tls-merhaba"), Ilk2(tls)); Assert.Equal("sni=api.misaonline.com", tls.ayrinti);
        Assert.Equal(("cozuldu", "tcp-kontrol"), Ilk2(Arsiv.Siniflandir(Paket(6, YEREL, SUNUCU, 50001, 443, new byte[0], 0x02))));
        Assert.Equal(("cozuldu", "http"), Ilk2(Arsiv.Siniflandir(Paket(6, YEREL, SUNUCU, 50002, 80, Encoding.ASCII.GetBytes("GET /x HTTP/1.1\r\n")))));
        Assert.Equal(("sifreli", "tcp-sifreli"), Ilk2(Arsiv.Siniflandir(Paket(6, SUNUCU, YEREL, 7199, 50003, Rast(600, 2)))));
    }
    static (string, string) Ilk2((string a, string b, string c) x) => (x.a, x.b);

    [Fact]
    public void YonTablodan()
    {
        Arsiv.Baglantilar.TcpEkle(50010, SUNUCU, 7199); Arsiv.Baglantilar.UdpEkle(50011);
        Assert.Equal(1, Arsiv.Baglantilar.Yon(Paket(6, YEREL, SUNUCU, 50010, 7199, new byte[3])));
        Assert.Equal(-1, Arsiv.Baglantilar.Yon(Paket(6, SUNUCU, YEREL, 7199, 50010, new byte[3])));
        Assert.Equal(0, Arsiv.Baglantilar.Yon(Paket(6, SUNUCU, YEREL, 443, 50099, new byte[3])));
        Assert.Equal(-1, Arsiv.Baglantilar.Yon(Paket(17, SUNUCU, YEREL, 10803, 51000, new byte[8])));
        Assert.Equal(1, Arsiv.Baglantilar.Yon(Paket(17, YEREL, 0x08080808, 50011, 53, new byte[8])));
    }

    [Fact]
    public void YazOkuAyikla()
    {
        var kok = Path.Combine(Path.GetTempPath(), "arsivtest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var y = new ArsivYazici(kok, () => 2048); long t = 1_766_000_000_000_000;
            y.Yaz(t, Paket(17, YEREL, SUNUCU, 50000, 10803, Ue(10, 9, new byte[7])), true);
            y.Yaz(t + 1000, Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(11, 10, Rast(300, 3))), false);
            y.Yaz(t + 2000, Paket(6, YEREL, SUNUCU, 50001, 443, ClientHello("cdn.example.org")), true);
            y.Yaz(t + 240_000_000, Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(12, 10, Kaydir("Msg_NoTarget", 5))), false);   // 4 dk sonra: aynı parça
            y.Yaz(t + 480_000_000, Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(13, 10, Rast(200, 4))), false);                 // 8 dk: yeni parça, aynı oturum
            y.Yaz(t + 900_000_000, Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(14, 10, Rast(200, 5))), false);                 // 7 dk boşluk: yeni oturum
            y.Kapat();
            var ot = Directory.GetDirectories(kok).OrderBy(x => x).ToArray();
            Assert.Equal(2, ot.Length);
            var parcalar = Directory.GetFiles(ot[0], "parca_*.pcapng.gz").OrderBy(x => x).ToArray();
            Assert.Equal(2, parcalar.Length);
            Assert.True(File.Exists(Path.Combine(ot[0], "akislar.csv"))); Assert.True(File.Exists(Path.Combine(ot[0], "oturum.json")));
            Assert.Contains("cdn.example.org", File.ReadAllText(Path.Combine(ot[0], "akislar.csv")));

            var k = ArsivYazici.Oku(parcalar[0]).ToList();
            Assert.Equal(4, k.Count);
            Assert.Equal(t, k[0].Us); Assert.True(k[0].Giden); Assert.False(k[1].Giden);
            Assert.StartsWith("cozuldu ue-onay seq=10", k[0].Yorum); Assert.StartsWith("bilinmeyen ue-iris", k[1].Yorum);
            Assert.Contains("Msg_NoTarget", k[3].Yorum);

            var hedef = Path.Combine(kok + "_cikti");
            Arsiv.Ayikla(kok, hedef, null, "bilinmeyen");
            var csv = File.ReadAllLines(Path.Combine(hedef, "etiketler.csv"));
            Assert.Equal(4, csv.Length);   // başlık + 3 ue-iris
            Assert.All(csv.Skip(1), l => Assert.Contains(",bilinmeyen,ue-iris,", l));
            var pc = File.ReadAllBytes(Path.Combine(hedef, "trafik.pcap"));
            Assert.Equal(0xa1b2c3d4, BitConverter.ToUInt32(pc, 0)); Assert.Equal(101, BitConverter.ToInt32(pc, 20));
            Assert.Contains("ue-iris", File.ReadAllText(Path.Combine(hedef, "ozet.txt")));
            Directory.Delete(hedef, true);
        }
        finally { try { Directory.Delete(kok, true); } catch { } }
    }

    [Fact]
    public void BoyutSiniriEskiyiSiler()
    {
        var kok = Path.Combine(Path.GetTempPath(), "arsivtest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var y = new ArsivYazici(kok, () => 16); long t = 1_766_000_000_000_000; var yuk = new byte[1400]; var r = new Random(9);
            for (int o = 0; o < 3; o++)
                for (int i = 0; i < 6000; i++) { r.NextBytes(yuk); y.Yaz(t + o * 1_000_000_000L + i * 1000, Paket(17, SUNUCU, YEREL, 10803, 50000, Ue(i & 0x3FFF, 1, yuk)), false); }
            y.Kapat();
            var ot = Directory.GetDirectories(kok).OrderBy(x => x).ToArray();
            Assert.True(ot.Length < 3);
            long top = Directory.GetFiles(kok, "*.gz", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
            Assert.True(top <= 16L << 20, $"toplam {top}");
        }
        finally { try { Directory.Delete(kok, true); } catch { } }
    }
}
