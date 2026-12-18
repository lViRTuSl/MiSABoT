using System.Collections.Concurrent;
using Microsoft.Data.Sqlite;
namespace MiSABoT;

/// <summary>SQLite kayıtları: olaylar, anlık görüntüler, karşılaşmalar, yaratık sözlüğü, oturumlar, saatlik/günlük özet.
/// Yazma tek iş parçacığından (kuyruk), okuma ayrı bağlantıyla.</summary>
public static class Vt
{
    public static string Dosya => Path.Combine(Ayarlar.Klasor, "misabot.db");
    static readonly BlockingCollection<(string sql, object[] p)> kuyruk = new(20000);
    public static long OturumId;
    public static readonly HashSet<string> KALICI = new() { "oldurme", "seviye", "seviye_duzeltme", "baglanti", "durum", "oyun_yard", "alan", "koy", "tp_c", "arac_pot", "sikisma", "uzak", "beceri_ogren", "binek_inemedi", "olum", "portal_oto" };
    const string SEMA = @"
PRAGMA journal_mode=WAL; PRAGMA auto_vacuum=INCREMENTAL;
CREATE TABLE IF NOT EXISTS yaratik(ad TEXT PRIMARY KEY, tur TEXT, element TEXT, notlar TEXT, seviye INTEGER, ilk REAL, son REAL, gorulme INTEGER DEFAULT 0, maks_hp INTEGER);
CREATE TABLE IF NOT EXISTS karsilasma(id INTEGER PRIMARY KEY, ad TEXT, bas REAL, sure REAL, hedef_hp0 REAL, hedef_hp1 REAL, oldu INTEGER, hiz REAL, alinan REAL, tp REAL, oy_sv INTEGER);
CREATE TABLE IF NOT EXISTS olay(id INTEGER PRIMARY KEY, t REAL, tur TEXT, deger TEXT, hp REAL, mp REAL, hedef INTEGER, hedef_ad TEXT, hedef_hp REAL, hedef_tur TEXT, kaynak TEXT, sv INTEGER, tp REAL, arac_acik INTEGER, mod TEXT);
CREATE INDEX IF NOT EXISTS olay_t ON olay(t); CREATE INDEX IF NOT EXISTS olay_tur ON olay(tur,t);
CREATE TABLE IF NOT EXISTS anlik(t REAL, hp REAL, mp REAL, hp_kaynak TEXT, hedef INTEGER, hedef_ad TEXT, hedef_hp REAL, sv INTEGER, tp REAL, acik INTEGER, oyunda INTEGER, sohbet INTEGER, kor INTEGER, mod TEXT);
CREATE INDEX IF NOT EXISTS anlik_t ON anlik(t);
CREATE TABLE IF NOT EXISTS oturum(id INTEGER PRIMARY KEY, bas REAL, bit REAL, surum TEXT, sv0 INTEGER, tp0 REAL, sv1 INTEGER, tp1 REAL, oldurme INTEGER, arac_sn REAL);
CREATE TABLE IF NOT EXISTS saatlik(key TEXT PRIMARY KEY, sn REAL DEFAULT 0, ol INTEGER DEFAULT 0, tp REAL DEFAULT 0, don INTEGER DEFAULT 0, kop INTEGER DEFAULT 0, atla INTEGER DEFAULT 0);
CREATE TABLE IF NOT EXISTS gunluk(key TEXT PRIMARY KEY, sn REAL DEFAULT 0, ol INTEGER DEFAULT 0, tp REAL DEFAULT 0, don INTEGER DEFAULT 0, kop INTEGER DEFAULT 0, atla INTEGER DEFAULT 0);
CREATE TABLE IF NOT EXISTS ocr_test(t REAL, alan TEXT, metin TEXT, guven REAL, dosya TEXT);";

    public static SqliteConnection Ac(string dosya = null)
    {
        var c = new SqliteConnection($"Data Source={dosya ?? Dosya};Cache=Shared"); c.Open();
        using var cmd = c.CreateCommand(); cmd.CommandText = "PRAGMA busy_timeout=5000"; cmd.ExecuteNonQuery(); return c;
    }
    public static void Hazirla(string dosya = null)
    {
        using var c = Ac(dosya); using var cmd = c.CreateCommand(); cmd.CommandText = SEMA; cmd.ExecuteNonQuery();
    }
    public static void Yaz(string sql, params object[] p) { if (!kuyruk.TryAdd((sql, p))) { } }
    public static void YaziciDongu()
    {
        using var c = Ac();
        while (true)
        {
            if (!kuyruk.TryTake(out var x, 1000)) { if (!D.Calis && kuyruk.Count == 0) break; continue; }
            using var tr = c.BeginTransaction();
            int n = 0;
            do
            {
                try { using var cmd = c.CreateCommand(); cmd.Transaction = tr; cmd.CommandText = x.sql; for (int i = 0; i < x.p.Length; i++) cmd.Parameters.AddWithValue("$" + i, x.p[i] ?? DBNull.Value); cmd.ExecuteNonQuery(); }
                catch (Exception e) { Gunluk.Yaz("VT: " + e.Message); }
            } while (++n < 500 && kuyruk.TryTake(out x));
            tr.Commit();
        }
    }
    public static void Bosalt() { var t = Zaman.Simdi; while (kuyruk.Count > 0 && Zaman.Simdi - t < 3) Zaman.Uyu(0.05); }

    public static void Olay(string tur, object deger = null, string kaynak = "arac")
    {
        Yaz("INSERT INTO olay(t,tur,deger,hp,mp,hedef,hedef_ad,hedef_hp,hedef_tur,kaynak,sv,tp,arac_acik,mod) VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12,$13)",
            Zaman.Simdi, tur, deger?.ToString(), D.Hp, D.Mp, D.Hedef ? 1 : 0, D.HedefAd, D.HedefHp, D.HedefTur, kaynak, D.Seviye, D.Tp, D.Acik ? 1 : 0, D.ModAdi());
        var tk = tur switch { "oldurme" => "ol", "donus" => "don", "baglanti" => "kop", "seviye" => "atla", _ => null };
        if (tk != null) Sayac(tk, 1);
    }
    public static void Sayac(string alan, double v)
    {
        var n = DateTime.Now; var s = n.ToString("yyyy-MM-dd HH"); var g = n.ToString("yyyy-MM-dd");
        foreach (var (tab, key) in new[] { ("saatlik", s), ("gunluk", g) })
            Yaz($"INSERT INTO {tab}(key,{alan}) VALUES($0,$1) ON CONFLICT(key) DO UPDATE SET {alan}={alan}+$1", key, v);
    }
    public static void Anlik()
    {
        Yaz("INSERT INTO anlik VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12,$13)", Zaman.Simdi, D.Hp, D.Mp, D.HpKaynak, D.Hedef ? 1 : 0, D.HedefAd, D.HedefHp, D.Seviye, D.Tp, D.Acik ? 1 : 0, D.Oyunda ? 1 : 0, D.Sohbet ? 1 : 0, D.KorAktif ? 1 : 0, D.ModAdi());
    }
    public static void Yaratik(string ad, string tur, int? sv, int? maksHp)
    {
        if (string.IsNullOrEmpty(ad)) return; var t = Zaman.Simdi;
        Yaz("INSERT INTO yaratik(ad,tur,seviye,ilk,son,gorulme,maks_hp) VALUES($0,$1,$2,$3,$3,1,$4) ON CONFLICT(ad) DO UPDATE SET son=$3, gorulme=gorulme+1, seviye=COALESCE($2,seviye), tur=COALESCE(tur,$1), maks_hp=MAX(COALESCE(maks_hp,0),COALESCE($4,0))", ad, tur, sv, t, maksHp);
    }
    public static void OturumAc(string surum)
    {
        using var c = Ac(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO oturum(bas,bit,surum,sv0,tp0,oldurme,arac_sn) VALUES($a,$a,$s,$v,$t,0,0); SELECT last_insert_rowid()";
        cmd.Parameters.AddWithValue("$a", Zaman.Simdi); cmd.Parameters.AddWithValue("$s", (object)surum ?? DBNull.Value); cmd.Parameters.AddWithValue("$v", (object)D.Seviye ?? DBNull.Value); cmd.Parameters.AddWithValue("$t", (object)D.Tp ?? DBNull.Value);
        OturumId = (long)cmd.ExecuteScalar();
    }
    public static void OturumGuncelle() => Yaz("UPDATE oturum SET bit=$0, sv1=$1, tp1=$2, oldurme=$3, arac_sn=$4, sv0=COALESCE(NULLIF(sv0,0),$1) WHERE id=$5", Zaman.Simdi, D.Seviye, D.Tp, D.Oldurme, D.AracSn, OturumId);

    public static List<object[]> Sorgu(string sql, params object[] p)
    {
        var r = new List<object[]>();
        try
        {
            using var c = Ac(); using var cmd = c.CreateCommand(); cmd.CommandText = sql;
            for (int i = 0; i < p.Length; i++) cmd.Parameters.AddWithValue("$" + i, p[i] ?? DBNull.Value);
            using var o = cmd.ExecuteReader();
            while (o.Read()) { var a = new object[o.FieldCount]; o.GetValues(a); for (int i = 0; i < a.Length; i++) if (a[i] is DBNull) a[i] = null; r.Add(a); }
        }
        catch (Exception e) { Gunluk.Yaz("VT okuma: " + e.Message); }
        return r;
    }
    public static double Sayi(object o) => o == null ? 0 : Convert.ToDouble(o);

    /// <summary>Günde bir: 3 günden eski anlık/kalıcı olmayan olay/ocr_test parça parça silinir.</summary>
    public static void Temizle()
    {
        var sinir = Zaman.Simdi - 3 * 86400; var kal = string.Join(",", KALICI.Select(x => $"'{x}'"));
        try
        {
            using var c = Ac();
            foreach (var sql in new[] { "DELETE FROM anlik WHERE rowid IN (SELECT rowid FROM anlik WHERE t<$0 LIMIT 20000)",
                                         $"DELETE FROM olay WHERE id IN (SELECT id FROM olay WHERE t<$0 AND tur NOT IN ({kal}) LIMIT 20000)",
                                         "DELETE FROM ocr_test WHERE rowid IN (SELECT rowid FROM ocr_test WHERE t<$0 LIMIT 20000)" })
                for (int i = 0; i < 100; i++)
                {
                    using var cmd = c.CreateCommand(); cmd.CommandText = sql; cmd.Parameters.AddWithValue("$0", sinir);
                    if (cmd.ExecuteNonQuery() == 0) break; Zaman.Uyu(0.05);
                }
            using var v = c.CreateCommand(); v.CommandText = "PRAGMA incremental_vacuum(2000)"; v.ExecuteNonQuery();
        }
        catch (Exception e) { Gunluk.Yaz("VT temizlik: " + e.Message); }
    }
}
