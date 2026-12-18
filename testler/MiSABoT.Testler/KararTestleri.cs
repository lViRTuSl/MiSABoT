using MiSABoT;
using Xunit;

public class KararTestleri
{
    [Fact]
    public void AdKumele()
    {
        var e = Karar.AdKumele(new[] { ("Kulboynuz", 20), ("Kuiboynuz", 2), ("Kara Kurt", 5) });
        Assert.Equal("Kulboynuz", e["Kuiboynuz"]);
        Assert.Equal("Kara Kurt", e["Kara Kurt"]);
    }

    static Karar.BeceriBilgi B(string tur) => new("x", 5, 0, null, null, tur != "kapali", false, null, false, false, tur);

    [Fact]
    public void BeceriAyristirHedefli()
    {
        var b = Karar.BeceriAyristir(new[] { ("Bekleme", "6 sn"), ("Hazırlık", "0,5 sn"), ("Hedef", "Gerekli"), ("Hasar", "120") }, "ÖLÜM DARBESİ", "Yakın dövüş", "");
        Assert.Equal("hedefli", b.Tur);
        Assert.Equal(6, b.Bekleme);
        Assert.True(b.Yakin);
        Assert.Equal("Ölüm Darbesi", b.Ad);
        var s = Karar.BeceriSatiri(b, "1");
        Assert.True(s.Aktif);
        Assert.Equal(2, s.Bekleme);
    }

    [Fact]
    public void BeceriAyristirGorunmez()
    {
        var b = Karar.BeceriAyristir(new[] { ("Bekleme", "30 sn") }, "Gizlenme", "", "Görünmez olursun");
        Assert.Equal("kapali", b.Tur);
        Assert.True(b.Gorunmez);
        Assert.False(Karar.BeceriSatiri(b, "F3").Aktif);
    }

    [Fact]
    public void YuvaPlani()
    {
        var p = Karar.YuvaPlani(new[] { B("alan"), B("hedefli"), B("kapali"), B("hedefli") });
        var d = p.ToDictionary(x => x.kart, x => x.tus);
        Assert.Equal("1", d[1]);
        Assert.Equal("2", d[3]);
        Assert.Equal("4", d[0]);
        Assert.Equal("F3", d[2]);
    }

    /// <summary>Eski botun kuralı (OYUN_BILGISI ninja, 18 Ara): hedefli 1-4, alan 4-5-F1-F2, pasif F3→F2→F1. "Hepsi pasif" dizilimi çıkmamalı.</summary>
    [Fact]
    public void NinjaBecerileriDogruYuvalara()
    {
        (string, string)[] H(string hedef, bool hasar) => hasar ? new[] { ("Bekleme Süresi", "12 sn"), ("Hedef", hedef), ("Hasar", "%180") } : new[] { ("Bekleme Süresi", "40 sn"), ("Hedef", hedef) };
        var kartlar = new[]
        {
            Karar.BeceriAyristir(H("Gerektirmez", true), "Ölüm Sarmalı", "Yakın dövüş", ""),
            Karar.BeceriAyristir(H("Gerektirmez", true), "Hayalet Darbe", "Yakın dövüş", ""),
            Karar.BeceriAyristir(H("Gerekli", true), "Gölge Akını", "Yakın dövüş", ""),
            Karar.BeceriAyristir(H("Gerektirmez", false), "Gölgede Kaybol", "", "Gölgelere gizlenir"),
            Karar.BeceriAyristir(H("Gerekli", true), "Gölge Yükselişi", "Yakın dövüş", ""),
            Karar.BeceriAyristir(new[] { ("Bekleme Süresi", "20 sn"), ("Alan", "Alan hasarı"), ("Hasar", "%90") }, "Hançer Girdabı", "Yakın dövüş", ""),
            Karar.BeceriAyristir(H("Gerekli", true), "Geri Adım", "Yakın dövüş", "Gözden kaybol, arkasında belir, sapla"),
        };
        Assert.Equal(new[] { "alan", "alan", "hedefli", "kapali", "hedefli", "alan", "hedefli" }, kartlar.Select(k => k.Tur));
        var d = Karar.YuvaPlani(kartlar).ToDictionary(x => x.kart, x => x.tus);
        Assert.Equal(("1", "2", "3"), (d[2], d[4], d[6]));
        Assert.Equal(("4", "5", "F1"), (d[0], d[1], d[5]));
        Assert.Equal("F3", d[3]);
        Assert.False(Karar.BeceriSatiri(kartlar[3], "F3").Aktif);
        Assert.True(Karar.BeceriSatiri(kartlar[0], "4").Dovus);
        Assert.False(Karar.BeceriSatiri(kartlar[2], "1").Dovus);
    }

    [Fact]
    public void BilgiOkunamayanBecerPasifSayilmaz()
    {
        Assert.False(Karar.BilgiOkundu(new (string, string)[0]));
        Assert.False(Karar.BilgiOkundu(new[] { ("xx", "") }));
        Assert.True(Karar.BilgiOkundu(new[] { ("Hasar", "") }));
        var b = Karar.BeceriAyristir(new (string, string)[0], "A", "", "") with { Tur = "bilinmiyor" };
        Assert.Empty(Karar.YuvaPlani(new[] { b }));
        Assert.False(Karar.BeceriSatiri(b, "").Aktif);
    }

    [Fact]
    public void SolukYaziSatirlariBulunur()
    {
        var g = new Goruntu(180, 40);
        for (int y = 0; y < 40; y++) for (int x = 0; x < 180; x++)
            {
                bool yazi = (y is >= 5 and < 15 || y is >= 24 and < 34) && x % 6 < 3 && x > 10 && x < 150;
                int i = (y * 180 + x) * 4; byte v = (byte)(yazi ? 82 : 40); g.P[i] = g.P[i + 1] = g.P[i + 2] = v; g.P[i + 3] = 255;
            }
        Assert.Empty(Ocr.Satirlar(g));
        Assert.Equal(2, Ocr.Satirlar(g, 6, true).Count);
    }

    [Fact]
    public void BekciKalbiAnaExeKlasorundenOkur()
    {
        var k = Path.Combine(Path.GetTempPath(), "mbk" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(k);
        try
        {
            Bekci.AnaExe(Path.Combine(k, "MiSABoT.exe")); Bekci.Kalp(cikis: "normal");
            Assert.True(File.Exists(Path.Combine(k, "bekci", "kalp.json")));
            Assert.Equal("normal", Bekci.Oku()?.Cikis);
        }
        finally { Bekci.AnaExe(Guncelleme.Exe); try { Directory.Delete(k, true); } catch { } }
    }
}
