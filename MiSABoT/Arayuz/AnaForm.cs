using System.ComponentModel;
using System.Diagnostics;

namespace MiSABoT.Arayuz;

/// <summary>Ana pencere: Ana Sayfa, Beceriler, Yaratıklar, Verimlilik, Ad Sözlüğü, Öğrenilenler, Telefon, Ayarlar, Kılavuz. Tepsi simgesi ve oyun üstü panel.</summary>
public sealed partial class AnaForm : Form
{
    readonly Motor m; Ayar a => Ayarlar.A;
    readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    readonly System.Windows.Forms.Timer zaman = new() { Interval = 250 };
    readonly NotifyIcon tepsi = new() { Text = "MiSABoT" };
    readonly Dictionary<string, Icon> simgeler = new(); string tepsiDurum;
    OyunPaneli panel; bool gizliBasla, kapaniyor;

    public AnaForm(Motor m, Program.DevamBilgi devam)
    {
        this.m = m; Text = $"MiSABoT v{Guncelleme.Surum}"; Width = 1080; Height = 780; MinimumSize = new Size(940, 700); StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tema.Bg; ForeColor = Tema.Yazi; Font = Tema.F; KeyPreview = true;
        try { Icon = Icon.ExtractAssociatedIcon(Guncelleme.Exe); } catch { }
        Controls.Add(tabs);
        AnaSayfa(); BecerilerSayfa(); YaratiklarSayfa(); VerimlilikSayfa(); SozlukSayfa(); OgrenilenSayfa(); TelefonSayfa(); AyarlarSayfa(); KilavuzSayfa();
        Tema.Uygula(this);
        TepsiKur(); PanelDegis();
        m.Degisti += () => { try { BeginInvoke(AnahtarlariYenile); } catch { } };
        m.BeceriBitti += s => { try { BeginInvoke(() => { IzgaralariBagla(); MessageBox.Show(this, s, "Beceri öğrenme"); }); } catch { } };
        m.IstatResim = () => { try { return (byte[])Invoke(() => IstatPng()); } catch { return null; } };
        zaman.Tick += (_, _) => Guncelle(); zaman.Start();
        gizliBasla = devam?.Gizli ?? a.Arayuz.GizliBasla;
        if (devam?.Acik == true) m.AcKapa(true, false);
        if (!gizliBasla) Ses.Soyle("MiSABoT hazır.", 900, 1);
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized && a.Arayuz.TepsiyeKucult) Hide(); };
    }

    protected override void SetVisibleCore(bool value)
    {
        if (gizliBasla && !IsHandleCreated) { CreateHandle(); value = false; gizliBasla = false; }
        base.SetVisibleCore(value);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!kapaniyor && e.CloseReason == CloseReason.UserClosing && a.Arayuz.TepsiyeKucult && MessageBox.Show(this, "MiSABoT kapatılsın mı?\n(Hayır: bildirim alanında çalışmaya devam eder)", "MiSABoT", MessageBoxButtons.YesNo) == DialogResult.No)
        { e.Cancel = true; Hide(); return; }
        kapaniyor = true; zaman.Stop(); tepsi.Visible = false; panel?.Close(); D.Calis = false; base.OnFormClosing(e);
    }

    // ---------------- Ana Sayfa ----------------
    Label lDurum, lMesaj, lYap, lAlan, lHedef, lHedef2, lUyari, lTeshis, lHp, lMp, lTp, lHd; Panel pYap; string yapBolum = "Başlarken";
    readonly Cubuk cHp = new() { Renk = Tema.Kirmizi }, cMp = new() { Renk = Tema.Mavi }, cTp = new() { Renk = Tema.Mor }, cHd = new() { Renk = Tema.Sari };
    readonly Dictionary<string, Label[]> ist = new(); Button bBas; readonly Dictionary<string, CheckBox> anahtar = new();
    ComboBox cbPortal, cbKoy, cbOy; NumericUpDown nUzak; CheckBox chPanel;
    static readonly (string k, string ad)[] PORTAL = { ("kapali", "Kapalı"), ("acik", "Açık"), ("oto", "Otomatik") }, KOY = { ("kapali", "Kapalı"), ("durdur", "Durdur"), ("don", "Alana dön") }, OYY = { ("kapali", "Kapalı"), ("oto", "Süre bitince devral"), ("acik", "Hep açık") };

    TableLayoutPanel Satir(params Control[] c)
    {
        var t = new TableLayoutPanel { ColumnCount = c.Length, AutoSize = true, Dock = DockStyle.Top, BackColor = Tema.Kart };
        for (int i = 0; i < c.Length; i++) { t.ColumnStyles.Add(c[i] is Cubuk ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize)); c[i].Anchor = AnchorStyles.Left | AnchorStyles.Right; t.Controls.Add(c[i], i, 0); }
        return t;
    }
    FlowLayoutPanel Akis(FlowDirection y = FlowDirection.TopDown) => new() { FlowDirection = y, AutoSize = true, WrapContents = false, Dock = DockStyle.Top, BackColor = Tema.Kart };

    void AnaSayfa()
    {
        var sayfa = new TabPage("Ana Sayfa") { Padding = new Padding(10) }; tabs.TabPages.Add(sayfa);
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 270, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(10, 0, 0, 0) };
        var sol = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        sayfa.Controls.Add(sol); sayfa.Controls.Add(sag);
        var kartlar = new List<Control>();
        var dk = Akis(); lDurum = Tema.Etiket("", Tema.FBuyuk); lMesaj = Tema.Etiket("", null, Tema.Soluk); dk.Controls.AddRange(new Control[] { lDurum, lMesaj }); kartlar.Add(Tema.Kartla(null, dk));
        pYap = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.FromArgb(52, 44, 22), Padding = new Padding(10, 6, 10, 6), Margin = new Padding(0, 0, 0, 8) };
        lYap = new Label { Dock = DockStyle.Fill, ForeColor = Tema.Sari }; var bk = Tema.Dugme("Kılavuz", () => KilavuzAc(yapBolum)); bk.Dock = DockStyle.Right;
        pYap.Controls.Add(lYap); pYap.Controls.Add(bk); kartlar.Add(pYap);
        lHp = Tema.Etiket(""); lMp = Tema.Etiket(""); lTp = Tema.Etiket(""); lAlan = Tema.Etiket("", null, Tema.Soluk);
        var kk = Akis(); foreach (var (ad, c, l) in new[] { ("HP", cHp, lHp), ("MP", cMp, lMp), ("TP", cTp, lTp) }) { c.Width = 300; kk.Controls.Add(Satir(Tema.Etiket(ad, null, Tema.Soluk), c, l)); }
        kk.Controls.Add(lAlan); kartlar.Add(Tema.Kartla("Karakter", kk));
        lHedef = Tema.Etiket("", Tema.FKalin); lHd = Tema.Etiket(""); lHedef2 = Tema.Etiket("", null, Tema.Soluk); cHd.Width = 300;
        var hk = Akis(); hk.Controls.Add(lHedef); hk.Controls.Add(Satir(Tema.Etiket("Can", null, Tema.Soluk), cHd, lHd)); hk.Controls.Add(lHedef2); kartlar.Add(Tema.Kartla("Hedef", hk));
        var ot = new TableLayoutPanel { ColumnCount = 5, RowCount = 3, AutoSize = true, BackColor = Tema.Kart };
        int c_ = 0; foreach (var (k, ad) in new[] { ("sure", "Süre"), ("oldurme", "Öldürme"), ("hp", "HP pot"), ("mp", "MP pot"), ("tp", "TP kazanç") })
        {
            var l = new[] { Tema.Etiket(ad, null, Tema.Soluk), Tema.Etiket("-", Tema.FKalin), Tema.Etiket("", Tema.FKucuk, Tema.Soluk) }; ist[k] = l;
            for (int r = 0; r < 3; r++) { l[r].Margin = new Padding(0, 0, 22, 0); ot.Controls.Add(l[r], c_, r); }
            c_++;
        }
        kartlar.Add(Tema.Kartla("Bu oturum", ot));
        lUyari = Tema.Etiket("", null, Tema.Sari); lUyari.Dock = DockStyle.Top; kartlar.Add(lUyari);
        lTeshis = Tema.Etiket("", Tema.FKucuk, Tema.Soluk); lTeshis.Dock = DockStyle.Bottom; sol.Controls.Add(lTeshis);
        for (int i = kartlar.Count - 1; i >= 0; i--) sol.Controls.Add(kartlar[i]);

        bBas = Tema.Dugme("▶  BAŞLAT   F8", () => m.AcKapa(), 250); bBas.Height = 44; bBas.Font = Tema.FKalin; sag.Controls.Add(bBas);
        sag.Controls.Add(Tema.Dugme("⚙  Ayarlar", () => tabs.SelectedIndex = 7, 250));
        var oz = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Width = 250, BackColor = Tema.Kart, Padding = new Padding(8), Margin = new Padding(3, 8, 3, 3) };
        oz.Controls.Add(Tema.Etiket("ÖZELLİKLER", Tema.FBaslik, Tema.Soluk));
        foreach (var (k, ad) in new[] { ("hp_pot", "HP pot"), ("mp_pot", "MP pot"), ("rot", "Beceri rotasyonu (F7)"), ("buff_aktif", "Bufflar"), ("oto", "Otomatik hedef (Z / TAB)"), ("alan", "Alan sınırı"),
                                         ("baglan", "Kopunca yeniden bağlan"), ("olunce_durdur", "Ölünce durdur"), ("gozlem_modu", "Gözlem (yalnız izle)"), ("oyun_yard", "Oyunun yardımcısını kullan (Y)") })
        {
            var ch = new CheckBox { Text = ad, AutoSize = true, BackColor = Tema.Kart, Checked = m.AnahtarOku(k) }; anahtar[k] = ch;
            ch.Click += (_, _) => { var s = m.AnahtarYaz(k, ch.Checked); if (ch.Checked != m.AnahtarOku(k)) { ch.Checked = m.AnahtarOku(k); MessageBox.Show(this, s, "MiSABoT"); } if (k == "gozlem_modu") D.Gozlem = a.GozlemModu; };
            oz.Controls.Add(ch);
        }
        ComboBox Secim((string k, string ad)[] l, string deger, Action<string> yaz, string baslik)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 }; cb.Items.AddRange(l.Select(x => x.ad).ToArray());
            cb.SelectedIndex = Math.Max(0, Array.FindIndex(l, x => x.k == deger)); cb.SelectionChangeCommitted += (_, _) => yaz(l[cb.SelectedIndex].k);
            oz.Controls.Add(Satir(Tema.Etiket(baslik), cb)); return cb;
        }
        cbPortal = Secim(PORTAL, a.Otohedef.PortalMod, v => m.Komut("portal " + v, false), "Portal");
        cbKoy = Secim(KOY, a.KoyMod, v => m.Komut("koymod " + v, false), "Köyde");
        cbOy = Secim(OYY, a.OyunYard ? a.OyunYardMod : "kapali", v => m.Komut("oyuny " + v, false), "Oyun yard.");
        nUzak = new NumericUpDown { Width = 70, Maximum = 200, DecimalPlaces = 0, Value = (decimal)Uyum.Clamp(a.Otohedef.MaxMesafe, 0, 200) };
        nUzak.ValueChanged += (_, _) => { a.Otohedef.MaxMesafe = (double)nUzak.Value; Ayarlar.Kaydet(); };
        oz.Controls.Add(Satir(Tema.Etiket("En uzak hedef m (0=sınırsız)"), nUzak));
        chPanel = new CheckBox { Text = "Oyun üstü panel", AutoSize = true, BackColor = Tema.Kart, Checked = a.Panel.Aktif }; chPanel.Click += (_, _) => { a.Panel.Aktif = chPanel.Checked; Ayarlar.Kaydet(); PanelDegis(); };
        oz.Controls.Add(chPanel); sag.Controls.Add(oz);
        var ar = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Width = 250, BackColor = Tema.Kart, Padding = new Padding(8), Margin = new Padding(3, 8, 3, 3) };
        ar.Controls.Add(Tema.Etiket("ARAÇLAR", Tema.FBaslik, Tema.Soluk));
        foreach (var (t, f) in new (string, Action)[] { ("Barları yeniden bul", m.OtoSifirla), ("Elle kalibre  (F9)", m.ElleKalibrasyonBaslat), ("Teşhis kaydet", () => D.Teshis = true),
                                                         ("İstatistik grafiği", IstatGoster), ("Gemini'ye sor", GeminiSor), ("Rapor paketi (Masaüstü)", () => Arka(() => "Masaüstüne kondu: " + Path.GetFileName(m.RaporPaketi()))) })
            ar.Controls.Add(Tema.Dugme(t, f, 230));
        sag.Controls.Add(ar);
        sag.Controls.Add(Tema.Etiket("Oyunda: F8 başlat/durdur · F7 rotasyon · F9 kalibre · F12 alan merkezi · F10 kapat · Ctrl+F10 yeniden başlat", Tema.FKucuk, Tema.Soluk));
        ((Label)sag.Controls[^1]).MaximumSize = new Size(250, 0);
    }

    void Arka(Func<string> is_)
    {
        Cursor = Cursors.WaitCursor;
        Task.Run(() => { string s; try { s = is_(); } catch (Exception e) { s = "Hata: " + e.Message; } try { BeginInvoke(() => { Cursor = Cursors.Default; MessageBox.Show(this, s, "MiSABoT"); }); } catch { } });
    }

    void GeminiSor()
    {
        if (!Gemini.Hazir) { MessageBox.Show(this, "Önce Telefon sekmesinde Gemini anahtarını girip açın.", "Gemini"); tabs.SelectedIndex = 6; return; }
        var s = Tema.Sor(this, "Gemini'ye sor", "Soru (boş: ekranda ne oluyor, neden takıldı):"); if (s == null) return;
        Arka(() => m.Komut("sor " + s, false));
    }

    void AnahtarlariYenile()
    {
        foreach (var (k, ch) in anahtar) if (ch.Checked != m.AnahtarOku(k)) ch.Checked = m.AnahtarOku(k);
        cbPortal.SelectedIndex = Math.Max(0, Array.FindIndex(PORTAL, x => x.k == a.Otohedef.PortalMod));
        cbKoy.SelectedIndex = Math.Max(0, Array.FindIndex(KOY, x => x.k == a.KoyMod));
        cbOy.SelectedIndex = Math.Max(0, Array.FindIndex(OYY, x => x.k == (a.OyunYard ? a.OyunYardMod : "kapali")));
    }

    (string metin, string bolum)? Siradaki()
    {
        var k = a.Kalibrasyon;
        if (D.AlanOgret > 0) return ("Alan merkezi öğretiliyor: " + D.Mesaj, "Alan sınırı — kurulum");
        if (D.Hwnd == IntPtr.Zero) return ($"Oyunu açın ('Pencereli tam ekran'). Pencere başlığı Ayarlar'daki ile aynı olmalı: {a.PencereBasligi}", "Başlarken");
        if (k.Hp == null || k.Mp == null)
            return D.Oyunda ? ("Oyuna geçin: HP/MP barları aranıyor. Karakter çerçevesi görünür olsun. Bulunamazsa Araçlar → Elle kalibre (F9).", "Başlarken") : ("Oyun penceresine geçin; barlar oyun öndeyken aranır.", "Başlarken");
        if (!k.Hp.Dogrulandi || !k.Mp.Dogrulandi) return ("Bar genişlikleri doğrulanıyor: oyunda birkaç saniye bekleyin (HP/MP sayıları görünür olsun).", "Sorun giderme");
        if (a.Rotasyon.Beceriler.Count == 0 && a.Surekli.Count == 0) return ("Henüz beceri yok: Beceriler sekmesinden ekleyin ya da 'Beceri öğren' ile V sayfasından okutun.", "Beceri rotasyonu ve bufflar");
        if (a.Alan.Aktif && (a.Alan.Dugme == null || !File.Exists(Path.Combine(Ayarlar.Klasor, "alan_harita.png")))) return ("Alan sınırı açık ama merkez öğretilmemiş: oyunda alanın ortasında F12'ye basın.", "Alan sınırı — kurulum");
        if (D.Gozlem) return ("Gözlem modu açık: tuşa basılmaz, yalnız izlenir. Oynatmak için Gözlem'i kapatın.", "Gözlem modu");
        if (D.Sohbet) return ("Sohbet açık görünüyor: oyunda Enter ya da Esc ile kapatın.", "Sorun giderme");
        if (!D.Acik) return ("Hazır. Oyuna geçip F8'e basın (ya da BAŞLAT).", "Başlarken");
        return null;
    }

    List<string> Uyarilar()
    {
        var u = new List<string>(); var k = a.Kalibrasyon;
        if (D.Hwnd == IntPtr.Zero) u.Add("⚠  Oyun penceresi bulunamadı"); else if (!D.Oyunda) u.Add("Oyun önde değil, bot bekliyor");
        if (D.Sohbet) u.Add("Sohbet açık, bot bekliyor");
        if (D.Koyde) u.Add($"Köydesiniz (benzerlik {D.KoyBenzerlik:0.00})");
        if (D.PortalKapaliT > 0) u.Add($"Oto portal kapalı, {Math.Max(0, 300 - (Zaman.Simdi - D.PortalKapaliT)) / 60:0.0} dk sonra açılır");
        if (D.GirisEkrani != null) u.Add("Giriş ekranı: " + D.GirisEkrani);
        if (!D.Acik && D.DurmaSebebi != "") u.Add("Son durma: " + D.DurmaSebebi);
        if (k.Hp == null || k.Mp == null) u.Add("⚠  HP/MP barları aranıyor (oyuna geçin)");
        if (Guncelleme.Hazir != null) u.Add($"Güncelleme {Guncelleme.Hazir} hazır, uygun anda yüklenecek");
        return u;
    }

    public static double? HudTpHiz()
    {
        var g = D.TpGecmis.Liste(); if (g.Count < 2) return null; var son = g[^1];
        var l = g.Where(x => x.sv == son.sv && son.t - x.t <= 600).ToList(); if (l.Count < 2) return null;
        var dk = (son.t - l[0].t) / 60; return dk < 2 ? null : (son.p - l[0].p) / dk;
    }

    public (string bas, string can, List<string> sat) HedefVeri()
    {
        if (!(D.Hedef && D.HedefAd != "")) return ("Hedef yok" + (D.Portal ? "  ·  portal" : ""), "", new());
        var x = Vt.Sorgu("SELECT COUNT(*), ROUND(AVG(CASE WHEN oldu=1 THEN sure END),1), ROUND(AVG(alinan),1), SUM(oldu) FROM karsilasma WHERE ad=$0", D.HedefAd).FirstOrDefault();
        var can = D.HedefHpSayi is { } s ? $"{s.a:N0} / {s.b:N0}  (%{D.HedefHp:0})" : $"%{D.HedefHp:0}";
        var mes = D.HedefMesafe is double hm && Zaman.Simdi - D.MesafeT < 2 ? $"  ·  {hm:0} m" : "";
        var bas = $"Sv{D.HedefSv?.ToString() ?? "-"}  {D.HedefAd[..Math.Min(28, D.HedefAd.Length)]}  ·  {D.HedefTur}{mes}" + (D.Portal ? "  ·  PORTAL" : "");
        var sat = new List<string>(); if (x != null) sat.Add($"Dövüş {x[0]}  ·  öldürülen {x[3] ?? 0}  ·  ölüm süresi {x[1] ?? "-"} sn  ·  alınan hasar %{x[2] ?? "-"}");
        return (bas, can, sat);
    }

    public List<string> OturumBilgi()
    {
        var sure = Math.Max(Zaman.Simdi - D.Baslangic, 1); var sa = sure / 3600; int hp = D.PotSay["hp"], mp = D.PotSay["mp"];
        var tk = Motor.TpKesinMetin();
        return new() { $"Süre {(int)(sure / 3600)}:{(int)(sure % 3600 / 60):00}   Öldürme {D.Oldurme} ({D.Oldurme / sa:0}/sa)", $"HP pot {hp} ({hp / sa:0}/sa)   MP pot {mp} ({mp / sa:0}/sa)",
                       string.IsNullOrEmpty(tk) ? $"TP +%{D.TpKazanc:0.0} (%{D.TpKazanc / sa:0.0}/sa)" : tk };
    }

    void Guncelle()
    {
        if (!D.Calis) { kapaniyor = true; Close(); return; }
        while (m.Istek.TryDequeue(out var x)) { IstekIsle(x); if (kapaniyor) return; }
        try
        {
            var renk = D.Gozlem ? Tema.Sari : D.Donus ? Tema.Mavi : D.Acik ? Tema.Yesil : Tema.Soluk;
            lDurum.Text = D.Gozlem ? "◉  GÖZLEM: tuşa basılmaz" : D.Donus ? "◆  MERKEZE DÖNÜYOR" : D.Acik ? "●  ÇALIŞIYOR" : "○  DURDU"; lDurum.ForeColor = renk;
            lMesaj.Text = D.Mesaj.Length > 100 ? D.Mesaj[..100] : D.Mesaj;
            cHp.Deger = D.Hp; cMp.Deger = D.Mp; cTp.Deger = D.Tp ?? 0;
            lHp.Text = $"{D.HpSayi}   %{D.Hp:0}"; lMp.Text = $"{D.MpSayi}   %{D.Mp:0}";
            var hiz = HudTpHiz(); lTp.Text = $"Sv{D.Seviye?.ToString() ?? "-"}   %{(D.Tp is double tp ? tp.ToString("0.00") : "-")}" + (hiz is double h ? $"  ·  {h:0.00}%/dk" : "");
            lAlan.Text = a.Alan.Aktif ? $"Alan: merkezden {(D.AlanKayip ? "eşleşmiyor" : D.AlanSapma is double sp ? $"%{sp:0}" : "-")} / sınır %{a.Alan.Yaricap:0}" + (D.Binek ? "  ·  binekte" : "") : "Alan sınırı kapalı" + (D.Binek ? "  ·  binekte" : "");
            var (hb, hc, hs) = HedefVeri(); lHedef.Text = hb; lHd.Text = hc; cHd.Deger = D.Hedef ? D.HedefHp : 0; lHedef2.Text = string.Join("\n", hs);
            var sure = Math.Max(Zaman.Simdi - D.Baslangic, 1); var sa = sure / 3600;
            void Is(string k, string v1, string v2) { ist[k][1].Text = v1; ist[k][2].Text = v2; }
            Is("sure", $"{(int)(sure / 3600)}:{(int)(sure % 3600 / 60):00}", "saat:dk"); Is("oldurme", D.Oldurme.ToString(), $"{D.Oldurme / sa:0} / saat");
            Is("hp", D.PotSay["hp"].ToString(), $"{D.PotSay["hp"] / sa:0} / saat"); Is("mp", D.PotSay["mp"].ToString(), $"{D.PotSay["mp"] / sa:0} / saat");
            Is("tp", $"%{D.TpKazanc:0.0}", $"%{D.TpKazanc / sa:0.0} / saat" + (hiz is double h2 && h2 > 0 && D.Tp is double t2 ? $" · seviyeye ~{(100 - t2) / h2:0} dk" : ""));
            var uy = Uyarilar(); lUyari.Text = string.Join("\n", uy);
            var yp = Siradaki(); pYap.Visible = yp != null; if (yp is { } y) { lYap.Text = "YAPILACAK  ·  " + y.metin; yapBolum = y.bolum; }
            var oc = D.OcrSay; lTeshis.Text = $"v{Guncelleme.Surum} · OCR: {(Ocr.Hazir ? "hazır" : Ocr.Durum)} · hedef okuma {oc["hedef_ok"]}/{oc["hedef_ok"] + oc["hedef_yok"]} · {D.OcrMs:0} ms · HP kaynağı {D.HpKaynak} · reddedilen {D.RedSay} · son: {D.SonHedefMetin[..Math.Min(40, D.SonHedefMetin.Length)]} · {Guncelleme.Durum}";
            bBas.Text = D.Acik ? "■  DURDUR   F8" : "▶  BAŞLAT   F8"; bBas.BackColor = D.Acik ? Color.FromArgb(110, 40, 40) : Color.FromArgb(30, 90, 60);
            if (anahtar["rot"].Checked != a.Rotasyon.Aktif) anahtar["rot"].Checked = a.Rotasyon.Aktif;
            if (!ReferenceEquals(bagliBeceri, a.Rotasyon.Beceriler)) IzgaralariBagla();
            panel?.Yenile(this, uy);
            var td = D.Gozlem ? "gozlem" : D.Donus ? "donus" : D.Acik ? "acik" : "kapali";
            if (td != tepsiDurum) { tepsiDurum = td; tepsi.Icon = simgeler[td]; }
            var tt = $"MiSABoT v{Guncelleme.Surum}: {(D.Acik ? "ÇALIŞIYOR" : "DURDU")} · HP %{D.Hp:0} · {D.Oldurme} öldürme"; tepsi.Text = tt.Length > 63 ? tt[..63] : tt;
        }
        catch (Exception e) { Motor.Hata("arayuz", e); }
    }

    void IstekIsle(string x)
    {
        switch (x)
        {
            case "cikis": kapaniyor = true; Close(); break;
            case "goster": Goster(); break;
            case "yeniden":
                Program.DevamYaz(!Visible); Program.CikisSebebi = "yeniden";
                if (!Mutex.TryOpenExisting("Global\\MiSABoT-bekci", out _)) try { Process.Start(new ProcessStartInfo("cmd", $"/c timeout /t 4 /nobreak >nul & start \"\" \"{Guncelleme.Exe}\" --yeniden") { CreateNoWindow = true, UseShellExecute = false }); Program.CikisSebebi = "normal"; } catch { }
                Ses.Soyle("Yeniden başlatılıyor.", 700, 1); kapaniyor = true; Close(); break;
            case "guncelle":
                Program.DevamYaz(!Visible);
                if (Guncelleme.Uygula()) { Program.CikisSebebi = "guncelleme"; kapaniyor = true; Close(); }
                break;
        }
    }

    void Goster() { Show(); WindowState = FormWindowState.Normal; Activate(); BringToFront(); }

    // ---------------- Tepsi ----------------
    void TepsiKur()
    {
        foreach (var (k, r) in new[] { ("acik", Tema.Yesil), ("kapali", Tema.Soluk), ("gozlem", Tema.Sari), ("donus", Tema.Mavi) })
        {
            var b = new Bitmap(32, 32); using (var g = Graphics.FromImage(b)) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using var f = new SolidBrush(r); g.FillEllipse(f, 2, 2, 28, 28); using var y = new Font("Segoe UI", 14, FontStyle.Bold); g.DrawString("M", y, Brushes.Black, 4, 2); }
            simgeler[k] = Icon.FromHandle(b.GetHicon());
        }
        var mn = new ContextMenuStrip();
        mn.Items.Add("Göster", null, (_, _) => Goster()); mn.Items.Add("Başlat / Durdur", null, (_, _) => m.AcKapa());
        mn.Items.Add("Yeniden başlat", null, (_, _) => m.Istek.Enqueue("yeniden")); mn.Items.Add("Çık", null, (_, _) => m.Istek.Enqueue("cikis"));
        tepsi.ContextMenuStrip = mn; tepsi.DoubleClick += (_, _) => Goster(); tepsi.Icon = simgeler["kapali"]; tepsi.Visible = true;
    }

    void PanelDegis()
    {
        if (a.Panel.Aktif && panel == null) { panel = new OyunPaneli(m); panel.Show(); }
        else if (!a.Panel.Aktif && panel != null) { panel.Close(); panel = null; }
    }
}
