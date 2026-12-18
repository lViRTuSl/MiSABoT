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
        Assert.Equal(6, s.Bekleme);
        Assert.Equal(2, s.Tekrar);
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
        Assert.Equal("F1", d[0]);
        Assert.Equal("F2", d[2]);
    }

    /// <summary>Bölge dolunca taşma: 4. hedefli F3'e, 4. alan da kalan boş yuvaya gider; F4/F5 asla kullanılmaz.</summary>
    [Fact]
    public void YuvaTasmasi()
    {
        var d = Karar.YuvaPlani(new[] { B("hedefli"), B("hedefli"), B("hedefli"), B("hedefli"), B("alan"), B("alan"), B("alan"), B("alan") }).ToDictionary(x => x.kart, x => x.tus);
        Assert.Equal(new[] { "1", "2", "3", "F3" }, new[] { d[0], d[1], d[2], d[3] });
        Assert.Equal(new[] { "F1", "5", "4", "F2" }, new[] { d[4], d[5], d[6], d[7] });
        Assert.DoesNotContain("F4", d.Values); Assert.DoesNotContain("F5", d.Values);
    }

    /// <summary>Erdem'in 18 Ara ekranındaki bozuk okumalar bilinen adlara düzelir, türü de gelir. Bilinmeyen ad olduğu gibi kalır.</summary>
    [Fact]
    public void BozukAdlarDuzelir()
    {
        foreach (var (o, d, t) in new[] { ("Colgedekaybol", "Gölgede Kaybol", "kapali"), ("Hancer Gırdabı", "Hançer Girdabı", "alan"), ("Olumsarmalı", "Ölüm Sarmalı", "alan"),
                                           ("Colgeyukselısı", "Gölge Yükselişi", "hedefli"), ("Gerl Adım", "Geri Adım", "hedefli"), ("Colge Akını", "Gölge Akını", "hedefli"), ("Hayaletdarbe", "Hayalet Darbe", "alan") })
        {
            var b = Karar.BeceriAyristir(new (string, string)[0], o, "", "");
            Assert.Equal((d, t), (b.Ad, b.Tur));
        }
        Assert.Null(Karar.Bilinen("Ateş Topu"));
        Assert.Equal("Ateş Topu", Karar.BeceriAyristir(new[] { ("Hedef", "Gerekli"), ("Hasar", "%50") }, "ATEŞ TOPU", "", "").Ad);
    }

    /// <summary>Tablo (rotasyon) sırası yuvaya göre: 1, 2, 3, F1, 5, 4, F2.</summary>
    [Fact]
    public void TabloSirasi() => Assert.Equal(new[] { "1", "2", "3", "F1", "5", "4", "F2", "F3" }, Karar.TABLO_SIRA);

    /// <summary>Erdem 18 Ara: hedefli (hedef gerekli / tek hedef) 1-2-3, alan F1-5-4, pasif F2. "Hepsi pasif" dizilimi çıkmamalı.</summary>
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
        Assert.Equal(("F1", "5", "4"), (d[0], d[1], d[5]));
        Assert.Equal("F2", d[3]);
        Assert.False(Karar.BeceriSatiri(kartlar[3], "F2").Aktif);
        Assert.Equal(12, Karar.BeceriSatiri(kartlar[0], "F1").Bekleme);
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
