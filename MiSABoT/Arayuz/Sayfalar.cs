using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MiSABoT.Arayuz;

public sealed partial class AnaForm
{
    // ---------------- Beceriler ----------------
    readonly DataGridView gRot = new() { Dock = DockStyle.Fill }, gBuff = new() { Dock = DockStyle.Fill }, gSur = new() { Dock = DockStyle.Fill };
    object bagliBeceri; ComboBox cbProfil; NumericUpDown nMinHp; Label lBeceriDurum;
    void BeceriDurum(string t) { if (lBeceriDurum == null) return; lBeceriDurum.Text = t; lBeceriDurum.Visible = t.Length > 0; }
    void ProfilGoster() { if (cbProfil == null) return; var i = cbProfil.Items.IndexOf(a.Profil ?? ""); cbProfil.SelectedIndex = i >= 0 ? i : 0; }
    /// <summary>Evet/hayır hücreleri: koyu temada belirgin anahtar kutusu (işaretliyse dolu, ✓), tek tıkla değişir ve hemen kaydedilir.</summary>
    static void OnayHucreleri(DataGridView g)
    {
        g.CurrentCellDirtyStateChanged += (_, _) => { if (g.IsCurrentCellDirty && g.CurrentCell is DataGridViewCheckBoxCell) g.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        g.CellValueChanged += (_, e) => { if (e.RowIndex >= 0 && g.Columns[e.ColumnIndex] is DataGridViewCheckBoxColumn) Ayarlar.Kaydet(); };
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex] is not DataGridViewCheckBoxColumn) return;
            e.PaintBackground(e.ClipBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            bool ac = e.Value is true; int b = Tema.S(18); var r = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - b) / 2, e.CellBounds.Y + (e.CellBounds.Height - b) / 2, b, b);
            var gr = e.Graphics; gr.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (ac) Tema.Doldur(gr, Tema.Vurgu, r, Tema.S(4f)); else { using var yol = Tema.Yuvarlak(r, Tema.S(4f)); using var k = new Pen(Tema.Soluk, 1.5f); gr.DrawPath(k, yol); }
            if (ac) { using var k = new Pen(Color.White, Tema.S(2f)); gr.DrawLines(k, new[] { new PointF(r.X + b * 0.25f, r.Y + b * 0.52f), new PointF(r.X + b * 0.43f, r.Y + b * 0.7f), new PointF(r.X + b * 0.76f, r.Y + b * 0.32f) }); }
            e.Handled = true;
        };
    }
    static readonly Dictionary<string, string> BASLIK = new()
    {
        ["Aktif"] = "Aktif", ["Ad"] = "Ad", ["Tus"] = "Tuş", ["Bekleme"] = "Bekleme sn", ["Tekrar"] = "Tekrar sn", ["Cast"] = "Cast sn", ["Hedef"] = "Hedef türü", ["Mesafe"] = "En fazla m", ["Dovus"] = "Yalnız dövüşte",
        ["Sure"] = "Süre sn", ["Erken"] = "Erken sn", ["Mod"] = "Mod", ["Aralik"] = "Her kaç sn", ["Kosul"] = "Ne zaman", ["Parilti"] = "Parlıyorsa basma"
    };

    void Bagla<T>(DataGridView g, List<T> l)
    {
        var bl = new BindingList<T>(l) { AllowNew = true, AllowRemove = true }; bl.ListChanged += (_, _) => Ayarlar.Kaydet();
        g.DataSource = bl; foreach (DataGridViewColumn c in g.Columns) if (BASLIK.TryGetValue(c.DataPropertyName, out var b)) c.HeaderText = b;
    }

    void IzgaralariBagla()
    {
        bagliBeceri = a.Rotasyon.Beceriler; Bagla(gRot, a.Rotasyon.Beceriler); Bagla(gBuff, a.Buffler); Bagla(gSur, a.Surekli);
        if (cbProfil != null) { ProfilGoster(); nMinHp.Value = (decimal)Uyum.Clamp(a.Rotasyon.MinHp, 0, 100); }
    }

    void BecerilerSayfa()
    {
        var s = new Sayfa("Beceriler"); tabs.TabPages.Add(s);
        foreach (var g in new[] { gRot, gBuff, gSur }) { g.AllowUserToAddRows = true; g.DataError += (_, e) => e.ThrowException = false; g.CellEndEdit += (_, _) => Ayarlar.Kaydet(); g.UserDeletedRow += (_, _) => Ayarlar.Kaydet(); OnayHucreleri(g); }
        Tema.Uzat(gRot, 420); Tema.Uzat(gBuff, 300); Tema.Uzat(gSur, 300);
        FlowLayoutPanel Arac(params Control[] c) { var f = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = Tema.Kart, Padding = new Padding(0, 0, 0, 8) }; foreach (var x in c) { x.Margin = new Padding(0, 2, 8, 2); f.Controls.Add(x); } return f; }
        Label Not(string t) => new Label { AutoSize = true, Font = Tema.FKucuk, ForeColor = Tema.Soluk, BackColor = Tema.Kart, Padding = new Padding(0, 2, 0, 8) , Text = t };
        Label Orta(string t) { var l = Tema.Etiket(t); l.Padding = new Padding(0, 6, 0, 0); return l; }
        cbProfil = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, FlatStyle = FlatStyle.Flat }; cbProfil.Items.AddRange(new object[] { "Kendi ayarım", "Otomatik" }); ProfilGoster();
        cbProfil.SelectionChangeCommitted += (_, _) => { var t = $"{cbProfil.SelectedItem}"; if (t == (a.Profil ?? "")) return; var r = m.ProfilSec(t); IzgaralariBagla(); BeceriDurum(r); };
        nMinHp = new NumericUpDown { Width = 64, Maximum = 100, Value = (decimal)Uyum.Clamp(a.Rotasyon.MinHp, 0, 100) }; Koyu(nMinHp); nMinHp.ValueChanged += (_, _) => { a.Rotasyon.MinHp = (double)nMinHp.Value; Ayarlar.Kaydet(); };
        var bOgren = Tema.Dugme("Becerileri oyundan öğren", () => BeceriDurum(m.BeceriOgren() ? "Beceriler öğreniliyor: oyun öne alınıp V sayfası okunacak. Bu sırada fareye dokunmayın; F9 durdurur." : "Başka bir öğrenme ya da kalibrasyon sürüyor."), 0, DugmeTur.Birincil);
        var kRot = Tema.Kartla("Rotasyon  ·  hedef varken üstten alta", Kutu(
            Arac(Orta("Profil"), cbProfil, bOgren, Tema.Dugme("Yukarı", () => Tasi(-1), 80, DugmeTur.Hayalet), Tema.Dugme("Aşağı", () => Tasi(1), 80, DugmeTur.Hayalet), Orta("HP % altındaysa durdur"), nMinHp),
            lBeceriDurum = new Label { AutoSize = true, ForeColor = Tema.Yazi, BackColor = Tema.Kart, Padding = new Padding(0, 0, 0, 8), Visible = false }, gRot,
            Not("Bekleme: oyundaki bekleme süresi. Tekrar: bot o beceriye en erken kaç sn sonra yeniden basar (boşsa bekleme kadar).\nHedefli beceriler 1-2-3, alan becerileri F1-5-4, pasif beceri F2 yuvasına konur; F4-F5 HP/MP iksiri."),
            Not("Tuş: 1-9, 0, F1-F12, q, e, r, z, TAB, SPACE, ALT+1 gibi. Değişiklikler hemen kaydedilir.")));
        var kBuff = Tema.Kartla("Bufflar", Kutu(Not("Mod: her_zaman · hedef_varken · uyari"), gBuff));
        var kSur = Tema.Kartla("Sürekli tuşlar", Kutu(
            Arac(Tema.Dugme("Seçili tuşun simgesini öğret", () => { if (gSur.CurrentRow?.DataBoundItem is SurekliTus x) { m.SlotOgret(x.Tus); Bilgi("Bot durmuşken fareyi alttaki simgenin ortasına götürün, F9'a basın."); } else Bilgi("Önce Sürekli tuşlar tablosundan bir satır seçin."); }),
                 Tema.Dugme("Burası köy (öğret)", () => { m.KoyOgret(); Bilgi("Köyün mini haritası kaydedildi. Köyün 2-3 farklı yerinde tekrarlayın."); }),
                 Tema.Dugme("Alan merkezini öğret (F12)", m.AlanOgretBaslat)),
            Not("Ne zaman: her_zaman · hedef_varken · hedef_yokken"), gSur));
        Yigin(s, kRot, kBuff, kSur);
        IzgaralariBagla();
    }

    void Tasi(int y)
    {
        var l = a.Rotasyon.Beceriler; int i = gRot.CurrentRow?.Index ?? -1; int j = i + y;
        if (i < 0 || i >= l.Count || j < 0 || j >= l.Count) return;
        (l[i], l[j]) = (l[j], l[i]); Ayarlar.Kaydet(); IzgaralariBagla(); gRot.CurrentCell = gRot.Rows[j].Cells[0];
    }

    // ---------------- Yaratıklar ----------------
    readonly DataGridView gYar = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false };
    void YaratiklarSayfa()
    {
        var s = new Sayfa("Yaratıklar"); tabs.TabPages.Add(s);
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        ust.Controls.AddRange(new Control[] { Tema.Dugme("Yenile", YaratikYenile), Tema.Dugme("Not / element", YaratikDuzenle), Tema.Dugme("Sil", YaratikSil), Tema.Dugme("CSV", () => CsvAktar(gYar, "yaratiklar")),
            Tema.Etiket("Başlığa tıklayıp sıralayın · TP%/dk en yüksek = en verimli av", Tema.FKucuk, Tema.Soluk) });
        s.Controls.Add(gYar); s.Controls.Add(ust); tabs.SelectedIndexChanged += (_, _) => { if (tabs.SelectedTab == s) YaratikYenile(); };
    }
    void YaratikYenile()
    {
        var t = new System.Data.DataTable();
        foreach (var (c, tip) in new[] { ("Ad", typeof(string)), ("Tür", typeof(string)), ("Sv", typeof(long)), ("Görülme", typeof(long)), ("Dövüş", typeof(long)), ("Öldürme", typeof(long)), ("Ölüm sn", typeof(double)), ("Alınan hasar %", typeof(double)), ("TP%/dk", typeof(double)), ("Element / not", typeof(string)) })
            t.Columns.Add(c, tip);
        var q = Vt.Sorgu(@"SELECT y.ad, y.tur, y.seviye, y.gorulme, COUNT(k.id), SUM(k.oldu), ROUND(AVG(CASE WHEN k.oldu=1 THEN k.sure END),1), ROUND(AVG(k.alinan),1),
            ROUND(SUM(k.tp)*60.0/NULLIF(SUM(k.sure),0),3), TRIM(COALESCE(y.element,'')||' '||COALESCE(y.notlar,'')) FROM yaratik y LEFT JOIN karsilasma k ON k.ad=y.ad GROUP BY y.ad ORDER BY y.son DESC LIMIT 1000");
        foreach (var r in q) t.Rows.Add(r.Select(x => x ?? DBNull.Value).ToArray());
        gYar.DataSource = t;
    }
    void YaratikDuzenle()
    {
        if (gYar.CurrentRow?.Cells[0].Value is not string ad) return;
        var n = Tema.Sor(this, "Yaratık", $"'{ad}' için element / not:", gYar.CurrentRow.Cells[9].Value as string ?? ""); if (n == null) return;
        Vt.Yaz("UPDATE yaratik SET notlar=$1, element='' WHERE ad=$0", ad, n); Vt.Bosalt(); YaratikYenile();
    }
    void YaratikSil()
    {
        if (gYar.CurrentRow?.Cells[0].Value is not string ad || MessageBox.Show(this, $"'{ad}' ve dövüş kayıtları silinsin mi?", "Sil", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        Vt.Yaz("DELETE FROM yaratik WHERE ad=$0", ad); Vt.Yaz("DELETE FROM karsilasma WHERE ad=$0", ad); Vt.Bosalt(); YaratikYenile();
    }
    void CsvAktar(DataGridView g, string ad)
    {
        var sb = new StringBuilder(); var cols = g.Columns.Cast<DataGridViewColumn>().ToList();
        sb.AppendLine(string.Join(";", cols.Select(c => c.HeaderText)));
        foreach (DataGridViewRow r in g.Rows) sb.AppendLine(string.Join(";", cols.Select(c => $"{r.Cells[c.Index].Value}".Replace(';', ','))));
        var f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"misabot_{ad}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        File.WriteAllText(f, sb.ToString(), new UTF8Encoding(true)); Bilgi("Masaüstüne kaydedildi: " + Path.GetFileName(f));
    }

    // ---------------- Verimlilik ----------------
    readonly DataGridView gVerOt = new() { Dock = DockStyle.Top, Height = 250, ReadOnly = true, AllowUserToAddRows = false }, gVerYr = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false };
    void VerimlilikSayfa()
    {
        var s = new Sayfa("Verimlilik"); tabs.TabPages.Add(s);
        gVerOt.Height = 280; gVerYr.Height = 280;
        var not = Tema.Etiket("TP %/sa yalnız aynı seviyedeki oturumlar arasında karşılaştırılabilir. Oturum: en az 10 dk · yaratık: en az 20 dövüş.", Tema.FKucuk, Tema.Soluk); not.Padding = new Padding(0, 8, 0, 0);
        var ust = new FlowLayoutPanel { AutoSize = true, BackColor = Tema.Bg, Padding = new Padding(0, 0, 0, 12) }; ust.Controls.AddRange(new Control[] { Tema.Dugme("Yeniden hesapla", VerimYenile, 0, DugmeTur.Birincil), not });
        Yigin(s, ust, Tema.Kartla("Oturumlar", gVerOt), Tema.Kartla("Yaratıklar", gVerYr));
        tabs.SelectedIndexChanged += (_, _) => { if (tabs.SelectedTab == s && gVerOt.DataSource == null) VerimYenile(); };
    }
    static System.Data.DataTable Tablo(string[] basliklar, IEnumerable<string[]> satirlar)
    {
        var t = new System.Data.DataTable(); foreach (var b in basliklar) t.Columns.Add(b);
        foreach (var r in satirlar) t.Rows.Add(r.Take(basliklar.Length).Cast<object>().ToArray()); return t;
    }
    void VerimYenile()
    {
        var (ot, yr) = m.Verimlilik();
        gVerOt.DataSource = Tablo(new[] { "Tarih", "Seviye", "Aktif dk", "Öldürme/sa", "TP %/sa", "HP pot/sa", "MP pot/sa", "Baskın yaratıklar" }, ot);
        gVerYr.DataSource = Tablo(new[] { "Yaratık", "Dövüş", "Öldürme", "Öldürme sn", "Alınan hasar %", "Öldürülme oranı" }, yr);
    }

    // ---------------- Ad Sözlüğü ----------------
    readonly DataGridView gSoz = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false }; Label lSoz;
    void SozlukSayfa()
    {
        var s = new Sayfa("Ad Sözlüğü"); tabs.TabPages.Add(s);
        lSoz = Tema.Etiket("", null, Tema.Soluk);
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true }; ust.Controls.AddRange(new Control[] { Tema.Dugme("Yenile", SozYenile), Tema.Dugme("Seçili adı düzelt…", SozDuzelt), lSoz });
        var alt = Tema.Etiket("Yaratık adları hedef panelindeki yazıdan OCR ile okunur; aynı yaratığın farklı okunuşları tek ada bağlanır. Türkçe harfi eksik bir adı (Kilicci → Kılıççı) seçip bir kez doğru yazın: o adın bütün okunuşları bundan sonra doğru adla kaydedilir.", Tema.FKucuk, Tema.Soluk);
        alt.Dock = DockStyle.Bottom; Tema.Sar(alt, s, 20);
        s.Controls.Add(gSoz); s.Controls.Add(ust); s.Controls.Add(alt);
        tabs.SelectedIndexChanged += (_, _) => { if (tabs.SelectedTab == s) SozYenile(); };
    }
    void SozYenile()
    {
        var say = D.AdSayac.Select(x => (x.Key, x.Value)).ToList(); var es = Karar.AdKumele(say, duzelt: Karar.Duzelt);
        var gr = es.GroupBy(x => x.Value).Select(g => new[] { g.Key, g.Sum(x => D.AdSayac.GetValueOrDefault(x.Key)).ToString(), string.Join(" · ", g.Select(x => x.Key).OrderByDescending(x => D.AdSayac.GetValueOrDefault(x)).Take(5)), Karar.Duzelt.Values.Contains(g.Key) ? "evet" : "" })
            .OrderByDescending(r => int.Parse(r[1])).ToList();
        gSoz.DataSource = Tablo(new[] { "Gösterilen ad", "Okunma", "Farklı okunuşlar", "Elle düzeltildi" }, gr);
        lSoz.Text = $"OCR: {(Ocr.Hazir ? "hazır" : Ocr.Durum)} · {gr.Count} yaratık adı · {Karar.Duzelt.Values.Distinct().Count()} elle düzeltildi (bu oturumda okunanlar)";
    }
    void SozDuzelt()
    {
        if (gSoz.CurrentRow?.Cells[0].Value is not string ad) { Bilgi("Önce tablodan bir satır seçin."); return; }
        var d = Tema.Sor(this, "Ad düzelt", $"'{ad}' için doğru yazım (Türkçe harflerle):", ad); if (string.IsNullOrWhiteSpace(d)) return;
        Karar.DuzeltEkle(ad, d); SozYenile();
    }

    // ---------------- Öğrenilenler ----------------
    readonly DataGridView gOg = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false };
    void OgrenilenSayfa()
    {
        var s = new Sayfa("Öğrenilenler"); tabs.TabPages.Add(s);
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        ust.Controls.AddRange(new Control[] { Tema.Dugme("Analiz et", OgYenile), Tema.Dugme("Rapor yaz", () => Arka(() => { m.RaporYaz(); return "misabot_rapor.json ve misabot_ozet.md yazıldı."; })),
            Tema.Dugme("Klasörü aç", () => Process.Start(new ProcessStartInfo(Ayarlar.Klasor) { UseShellExecute = true })) });
        var alt = Tema.Etiket("Siz oynarken yalnız oyun tuşlarınız kaydedilir (0-9, Q/E/R, F1-F5, Z, Tab, Space; sohbette hiçbiri). Her tuş için en az 5 basış gerekir. Öğrenilenler yalnız bilgi içindir; ayarlarınıza yazılmaz.", Tema.FKucuk, Tema.Soluk);
        alt.Dock = DockStyle.Bottom; Tema.Sar(alt, s, 20);
        s.Controls.Add(gOg); s.Controls.Add(ust); s.Controls.Add(alt);
    }
    void OgYenile()
    {
        var og = Motor.Ogren(); var l = new List<string[]>();
        string S(Dictionary<string, object> x, string k) => x.TryGetValue(k, out var v) ? $"{v}" : "";
        foreach (var (tip, liste) in og) foreach (var x in liste)
        {
            var oneri = tip switch { "beceri" => $"bekleme ~{S(x, "bekleme_oneri")} sn", "pot" => $"{S(x, "tip")} eşik %{S(x, "esik_oneri")}", "buff" => $"~{S(x, "sure_oneri")} sn", _ => S(x, "not") };
            l.Add(new[] { tip, S(x, "tus"), S(x, "kullanim"), S(x, "savas_orani"), oneri, S(x, "sira_ort"), S(x, "hp_medyan"), S(x, "mp_medyan") });
        }
        gOg.DataSource = Tablo(new[] { "Tür", "Tuş", "Kullanım", "Savaşta", "Öneri", "Sıra", "HP med", "MP med" }, l);
    }

    // ---------------- Telefon (ntfy) ve Gemini ----------------
    void TelefonSayfa()
    {
        var s = new Sayfa("Telefon"); tabs.TabPages.Add(s);
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        var u = a.Uzak;
        f.Controls.Add(Tema.Etiket("TELEFONDAN İZLEME VE KONTROL (ntfy)", Tema.FBaslik, Tema.Soluk));
        f.Controls.Add(Tema.Etiket("1) Telefona ücretsiz 'ntfy' uygulamasını kurun.  2) Uygulamada + ile aşağıdaki bildirim konusuna abone olun.  3) Komut için komut konusuna mesaj yazın (yardim)."));
        var tKonu = new TextBox { Width = 330, ReadOnly = true, Text = u.Konu }; var tKomut = new TextBox { Width = 330, ReadOnly = true, Text = Uzak.KomutKonu }; var tSun = new TextBox { Width = 330, Text = u.Sunucu };
        tSun.Leave += (_, _) => { u.Sunucu = tSun.Text.Trim().TrimEnd('/'); Ayarlar.Kaydet(); };
        f.Controls.Add(Satir2("Sunucu", tSun)); f.Controls.Add(Satir2("Bildirim konusu", tKonu, Tema.Dugme("Kopyala", () => Clipboard.SetText(Uzak.Link))));
        f.Controls.Add(Satir2("Komut konusu", tKomut, Tema.Dugme("Kopyala", () => Clipboard.SetText(Uzak.KomutKonu))));
        var chA = new Anahtar { Text = "Telefon bağlantısı açık", Checked = u.Aktif, AutoSize = true }; chA.Click += (_, _) => { u.Aktif = chA.Checked; Ayarlar.Kaydet(); };
        var chB = new Anahtar { Text = "Bildirim gönder", Checked = u.Bildirim, AutoSize = true }; chB.Click += (_, _) => { u.Bildirim = chB.Checked; Ayarlar.Kaydet(); };
        f.Controls.Add(chA); f.Controls.Add(chB);
        f.Controls.Add(Satir2("", Tema.Dugme("Deneme bildirimi", () => Arka(() => Uzak.Test() ? "Gönderildi, telefona bakın." : "Gönderilemedi: " + Uzak.SonHata)),
            Tema.Dugme("Yeni konu", () =>
            {
                if (MessageBox.Show(this, "Yeni rastgele konu oluşturulsun mu? Telefonda yeniden abone olmanız gerekir.", "Yeni konu", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                u.Konu = "misabot-" + Uyum.RastHex(8); Ayarlar.Kaydet(); tKonu.Text = u.Konu; tKomut.Text = Uzak.KomutKonu;
            })));
        f.Controls.Add(Tema.Etiket("Konu adını bilen herkes bildirimleri görebilir ve komut gönderebilir: kimseyle paylaşmayın.", Tema.FKucuk, Tema.Sari));
        f.Controls.Add(Tema.Etiket(Motor.YARDIM, Tema.FKucuk, Tema.Soluk));

        f.Controls.Add(Tema.Etiket(" ")); f.Controls.Add(Tema.Etiket("GEMINI (İSTEĞE BAĞLI)", Tema.FBaslik, Tema.Soluk));
        var g = a.Gemini;
        var chG = new Anahtar { Text = "Gemini yardımcısı açık", Checked = g.Aktif, AutoSize = true }; chG.Click += (_, _) => { g.Aktif = chG.Checked; Ayarlar.Kaydet(); };
        var tAn = new TextBox { Width = 330, UseSystemPasswordChar = true, Text = g.Anahtar }; tAn.Leave += (_, _) => { g.Anahtar = tAn.Text.Trim(); Ayarlar.Kaydet(); };
        var cMo = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        void MoDoldur() { cMo.Items.Clear(); cMo.Items.Add("otomatik"); foreach (var m in g.Modeller) cMo.Items.Add(m); if (!cMo.Items.Contains(g.Model)) cMo.Items.Add(g.Model); cMo.SelectedItem = g.Model; }
        MoDoldur(); cMo.SelectedIndexChanged += (_, _) => { if (cMo.SelectedItem is string m && m != g.Model) { g.Model = m; Ayarlar.Kaydet(); } };
        var lKu = Tema.Etiket("Kullanılan: " + (string.IsNullOrEmpty(g.Kullanilan) ? "henüz yok" : g.Kullanilan), Tema.FKucuk, Tema.Soluk);
        void AnAl() { g.Anahtar = tAn.Text.Trim(); Ayarlar.Kaydet(); }
        f.Controls.Add(chG); f.Controls.Add(Satir2("API anahtarı", tAn, Tema.Dugme("Göster", () => tAn.UseSystemPasswordChar = !tAn.UseSystemPasswordChar)));
        f.Controls.Add(Satir2("Model", cMo, Tema.Dugme("Modelleri getir", () => { AnAl(); Arka(() => { var l = Gemini.Modeller(); try { BeginInvoke(MoDoldur); } catch { } return l.Count == 0 ? "Modeller alınamadı: " + Gemini.SonHata : $"{l.Count} model bulundu. Otomatik seçim sırası: " + string.Join(", ", Gemini.Sirala(l).Take(3)); }); })));
        f.Controls.Add(lKu);
        f.Controls.Add(Satir2("", Tema.Dugme("Dene", () => { AnAl(); Arka(() => { var r = Gemini.Sor("Tek kelimeyle cevap ver: merhaba"); try { BeginInvoke(() => lKu.Text = "Kullanılan: " + g.Kullanilan); } catch { } return r; }); })));
        f.Controls.Add(Tema.Etiket("Otomatik: anahtarınızın listelediği modellerden hydrogen varsa o, yoksa ya da hata verirse en yeni flash seçilir.", Tema.FKucuk, Tema.Soluk));

        f.Controls.Add(Tema.Etiket(" ")); f.Controls.Add(Tema.Etiket("GEMINI ANALİZİ", Tema.FBaslik, Tema.Soluk));
        f.Controls.Add(Tema.Etiket("Botun özeti, alan ölçümleri, ağ dinleme, olaylar ve hatalar kısaltılıp Gemini'ye yorumlatılır. Model eğitilmez; önceki analizlerden öğrenilenler her seferinde bağlam olarak verilir. Raporlar: gemini klasörü.", Tema.FKucuk, Tema.Soluk));
        var nDk = new NumericUpDown { Width = 70, Minimum = 0, Maximum = 1440, Value = (decimal)Math.Max(0, Math.Min(1440, g.AnalizDk)) }; nDk.ValueChanged += (_, _) => { g.AnalizDk = (double)nDk.Value; Ayarlar.Kaydet(); };
        var chO = new Anahtar { Text = "Ayar önerilerini otomatik uygula", Checked = g.OtoUygula, AutoSize = true }; chO.Click += (_, _) => { g.OtoUygula = chO.Checked; Ayarlar.Kaydet(); };
        var lb = new ListBox { Width = 560, Height = 150, HorizontalScrollbar = true };
        var lOz = Tema.Etiket(Analiz.Son?.Ozet ?? "Henüz analiz yok.", Tema.FKucuk); lOz.MaximumSize = new Size(560, 0);
        void BuDoldur() { lb.Items.Clear(); if (Analiz.Son == null) return; foreach (var b in Analiz.Son.Bulgular.OrderByDescending(b => b.Onem)) lb.Items.Add(b); lOz.Text = Analiz.Son.Ozet; lKu.Text = "Kullanılan: " + g.Kullanilan; }
        lb.DoubleClick += (_, _) => { if (lb.SelectedItem is Analiz.Bulgu b) Bilgi(b.Baslik + ": " + b.Aciklama); };
        f.Controls.Add(Satir2("Her (dk, 0=kapalı)", nDk, Tema.Dugme("Şimdi analiz et", () => { AnAl(); Arka(() => { var r = Analiz.Calistir("elle"); try { BeginInvoke(BuDoldur); } catch { } return r; }); })));
        f.Controls.Add(chO); f.Controls.Add(lOz); f.Controls.Add(lb);
        f.Controls.Add(Satir2("", Tema.Dugme("Seçili öneriyi uygula", () => { if (lb.SelectedItem is Analiz.Bulgu b) { Bilgi(Analiz.Uygula(b)); lb.Items[lb.SelectedIndex] = b; } else Bilgi("Önce listeden ayar önerisi olan bir bulgu seçin."); }),
            Tema.Dugme("Raporu aç", () => { var d = Analiz.SonDosya ?? Path.Combine(Ayarlar.Klasor, "gemini_son.md"); if (File.Exists(d)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(d) { UseShellExecute = true }); else Bilgi("Henüz rapor yok."); })));
        BuDoldur();
        f.Controls.Add(Tema.Etiket("Anahtar yalnız bu bilgisayardaki ayar dosyasında durur; raporlara ve rapor paketine yazılmaz. Anahtarı sohbete yazmayın.", Tema.FKucuk, Tema.Soluk));

        f.Controls.Add(Tema.Etiket(" ")); f.Controls.Add(Tema.Etiket("TEŞHİS YÜKLEME (GITHUB)", Tema.FBaslik, Tema.Soluk));
        var te = a.Teshis;
        var chT = new Anahtar { Text = "Teşhis dosyalarını depoya yükle", Checked = te.Aktif, AutoSize = true }; chT.Click += (_, _) => { te.Aktif = chT.Checked; Ayarlar.Kaydet(); };
        var tDe = new TextBox { Width = 200, Text = te.Depo }; tDe.Leave += (_, _) => { te.Depo = tDe.Text.Trim().Trim('/'); Ayarlar.Kaydet(); };
        var tDa = new TextBox { Width = 90, Text = te.Dal }; tDa.Leave += (_, _) => { te.Dal = tDa.Text.Trim(); Ayarlar.Kaydet(); };
        var tTo = new TextBox { Width = 330, UseSystemPasswordChar = true, Text = te.Anahtar }; tTo.Leave += (_, _) => { te.Anahtar = tTo.Text.Trim(); Ayarlar.Kaydet(); };
        void TeAl() { te.Depo = tDe.Text.Trim().Trim('/'); te.Dal = tDa.Text.Trim(); te.Anahtar = tTo.Text.Trim(); Ayarlar.Kaydet(); }
        f.Controls.Add(chT); f.Controls.Add(Satir2("Depo / dal", tDe, tDa));
        f.Controls.Add(Satir2("Erişim anahtarı", tTo, Tema.Dugme("Göster", () => tTo.UseSystemPasswordChar = !tTo.UseSystemPasswordChar)));
        f.Controls.Add(Satir2("", Tema.Dugme("Bağlantıyı dene", () => { TeAl(); Arka(Teshis.Dene); }), Tema.Dugme("Şimdi yükle", () => { TeAl(); Arka(Teshis.Yukle); })));
        f.Controls.Add(Tema.Etiket("Beceri okumaları (ornekler/beceri_*), özet, hata ve günlük sonu, anahtarsız ayarlar depodaki ayrı \"teshis\" dalına yüklenir: öğrenme bitince ve 5 dakikada bir. " +
            "Anahtar: GitHub > Settings > Developer settings > Fine-grained tokens > Generate; yalnız bu depo, Contents: Read and write. Anahtarı sohbete yazmayın.", Tema.FKucuk, Tema.Soluk));
        foreach (var x in f.Controls.OfType<Label>().ToList()) Tema.Sar(x, f); s.Controls.Add(f);
    }
    static FlowLayoutPanel Satir2(string ad, params Control[] c)
    {
        var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
        p.Controls.Add(new Label { Text = ad, Width = 130, Margin = new Padding(3, 7, 3, 3) }); p.Controls.AddRange(c); return p;
    }

    // ---------------- Ayarlar ----------------
    void AyarlarSayfa()
    {
        var s = new Sayfa("Ayarlar"); tabs.TabPages.Add(s);
        TypeDescriptor.AddAttributes(typeof(bool), new TypeConverterAttribute(typeof(EvetHayir)));
        foreach (var p in typeof(Ayar).GetProperties()) if (p.PropertyType.IsClass && p.PropertyType != typeof(string) && !typeof(System.Collections.IEnumerable).IsAssignableFrom(p.PropertyType))
            TypeDescriptor.AddAttributes(p.PropertyType, new TypeConverterAttribute(typeof(Acilir)));
        var pg = new PropertyGrid { Dock = DockStyle.Fill, SelectedObject = Ayarlar.A, ToolbarVisible = false, HelpVisible = true, PropertySort = PropertySort.Categorized,
            ViewBackColor = Tema.Kart, ViewForeColor = Tema.Yazi, LineColor = Tema.Kart2, CategoryForeColor = Tema.Soluk, HelpBackColor = Tema.Kart, HelpForeColor = Tema.Yazi, CategorySplitterColor = Tema.Kart2 };
        pg.PropertyValueChanged += (_, _) => { Ayarlar.Kaydet(); D.Gozlem = a.GozlemModu; D.SeviyeElle = a.SeviyeElle; AnahtarlariYenile(); };
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true }; var lG = Tema.Etiket(Guncelleme.Durum == "" ? $"Kurulu sürüm v{Guncelleme.Surum}" : Guncelleme.Durum, null, Tema.Soluk); lG.AutoSize = false; lG.TextAlign = ContentAlignment.MiddleLeft; lG.Width = 200; lG.Height = 40; lG.AutoEllipsis = true;
        alt.Controls.AddRange(new Control[] { Tema.Dugme("Güncellemeyi şimdi kontrol et", () => Task.Run(() => { Guncelleme.Kontrol(true); BeginInvoke(() => lG.Text = Guncelleme.Durum); })), lG,
            Tema.Dugme("Sesi dene", () => Ses.Soyle("Merhaba. Sesli bildirimler açık.", 900, 0)), Tema.Dugme("Ayar dosyasını aç", () => Process.Start(new ProcessStartInfo(Ayarlar.Klasor) { UseShellExecute = true })) });
        s.Controls.Add(pg); s.Controls.Add(alt);
        tabs.SelectedIndexChanged += (_, _) => { if (tabs.SelectedTab == s) { pg.SelectedObject = Ayarlar.A; lG.Text = Guncelleme.Durum == "" ? $"Kurulu sürüm v{Guncelleme.Surum}" : Guncelleme.Durum; } };
    }

    // ---------------- Kılavuz ----------------
    readonly ListBox kilListe = new() { Dock = DockStyle.Left, Width = 230, BorderStyle = BorderStyle.None };
    readonly RichTextBox kilMetin = new() { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None };
    List<(string b, string m)> kilavuz;
    void KilavuzSayfa()
    {
        var s = new Sayfa("Kılavuz"); tabs.TabPages.Add(s);
        kilavuz = new(); string metin = "";
        try { using var st = typeof(AnaForm).Assembly.GetManifestResourceStream("kilavuz.md"); if (st != null) metin = new StreamReader(st).ReadToEnd(); } catch { }
        foreach (var p in metin.Split("## ", StringSplitOptions.RemoveEmptyEntries)) { var i = p.IndexOf('\n'); if (i > 0) kilavuz.Add((p[..i].Trim(), p[(i + 1)..].Trim())); }
        foreach (var (b, _) in kilavuz) kilListe.Items.Add("  " + b);
        kilListe.SelectedIndexChanged += (_, _) => { if (kilListe.SelectedIndex >= 0) { var (b, mm) = kilavuz[kilListe.SelectedIndex]; kilMetin.Text = b + "\n\n" + mm; kilMetin.Select(0, b.Length); kilMetin.SelectionFont = Tema.FBuyuk; kilMetin.SelectionColor = Tema.Vurgu; kilMetin.Select(0, 0); } };
        s.Controls.Add(kilMetin); s.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10 }); s.Controls.Add(kilListe);
        if (kilavuz.Count > 0) kilListe.SelectedIndex = 0;
    }
    void KilavuzAc(string bolum)
    {
        Goster(); tabs.SelectedIndex = tabs.TabPages.Count - 1; var i = kilavuz.FindIndex(x => x.b == bolum); if (i >= 0) kilListe.SelectedIndex = i;
    }

    // ---------------- İstatistik grafiği ----------------
    public byte[] IstatPng()
    {
        using var b = IstatCiz(); using var ms = new MemoryStream(); b.Save(ms, System.Drawing.Imaging.ImageFormat.Png); return ms.ToArray();
    }
    public static Bitmap IstatCiz(int w = 640, int h = 360)
    {
        var bmp = new Bitmap(w, h); using var g = Graphics.FromImage(bmp); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.Clear(Tema.Bg);
        var gun = Vt.Sorgu("SELECT key, sn, ol, tp, don, kop FROM gunluk ORDER BY key DESC LIMIT 7").AsEnumerable().Reverse().ToList();
        var saat = Vt.Sorgu("SELECT key, sn, ol, tp FROM saatlik WHERE key LIKE $0 ORDER BY key", DateTime.Now.ToString("yyyy-MM-dd") + "%");
        using var yf = new Font("Segoe UI", 9); using var bf = new Font("Segoe UI Semibold", 10); using var sb = new SolidBrush(Tema.Soluk); using var yb = new SolidBrush(Tema.Yazi);
        g.DrawString("Son 7 gün: öldürme (çubuk) · TP % (sayı)", bf, yb, 10, 6);
        void Cubuklar(List<object[]> l, int y0, int y1, Func<object[], string> etiket, Color r)
        {
            if (l.Count == 0) { g.DrawString("Henüz veri yok", yf, sb, 12, y0 + 20); return; }
            double mx = Math.Max(1, l.Max(x => Vt.Sayi(x[2]))); float bw = (w - 20f) / l.Count; using var rb = new SolidBrush(r);
            for (int i = 0; i < l.Count; i++)
            {
                var v = Vt.Sayi(l[i][2]); float hh = (float)((y1 - y0 - 34) * v / mx), x = 10 + i * bw;
                g.FillRectangle(rb, x + 4, y1 - 18 - hh, bw - 8, hh);
                g.DrawString($"{v:0}", yf, yb, x + 4, y1 - 34 - hh); g.DrawString(etiket(l[i]), yf, sb, x + 4, y1 - 16);
                g.DrawString($"%{Vt.Sayi(l[i][3]):0.#}", yf, new SolidBrush(Tema.Mor), x + bw - 44, y1 - 34 - hh);
            }
        }
        Cubuklar(gun, 26, h / 2 + 10, x => $"{x[0]}"[5..], Tema.Yesil);
        g.DrawString("Bugün saat saat", bf, yb, 10, h / 2 + 14);
        Cubuklar(saat, h / 2 + 34, h - 4, x => $"{x[0]}"[^2..], Tema.Mavi);
        return bmp;
    }
    Form istatForm;
    void IstatGoster()
    {
        istatForm?.Close();
        istatForm = new Form { Text = "MiSABoT istatistik", Width = 680, Height = 420, StartPosition = FormStartPosition.CenterParent, BackColor = Tema.Bg, FormBorderStyle = FormBorderStyle.FixedToolWindow };
        istatForm.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = IstatCiz(), SizeMode = PictureBoxSizeMode.CenterImage });
        Tema.Olcekle(istatForm); istatForm.Show(this);
    }
}
