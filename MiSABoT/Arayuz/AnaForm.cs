using System.ComponentModel;
using System.Diagnostics;

namespace MiSABoT.Arayuz;

/// <summary>Ana pencere: solda menü (Genel, Beceriler, Yaratıklar, Verimlilik, Ad Sözlüğü, Öğrenilenler, Telefon, Ayarlar, Kılavuz. Tepsi simgesi ve oyun üstü panel.</summary>
public sealed partial class AnaForm : Form
{
    readonly Motor m; Ayar a => Ayarlar.A;
    readonly Gezgin tabs = new();
    readonly System.Windows.Forms.Timer zaman = new() { Interval = 250 };
    readonly NotifyIcon tepsi = new() { Text = "MiSABoT" };
    readonly Dictionary<string, Icon> simgeler = new(); string tepsiDurum;
    OyunPaneli panel; bool gizliBasla, kapaniyor;
    Label lBilgi; readonly System.Windows.Forms.Timer bilgiZ = new() { Interval = 15000 };
    /// <summary>Bilgi iletisi: pencereyi kilitleyen mesaj kutusu yerine alt şeritte gösterilir (tıklayınca kapanır).
    /// Pencere gizli ya da arkadaysa tepsi balonu da çıkar. Oyun öndeyken açılan kalıcı kutu pencereyi kilitliyordu.</summary>
    public void Bilgi(string s)
    {
        if (InvokeRequired) { try { BeginInvoke(() => Bilgi(s)); } catch { } return; }
        lBilgi.Text = s.Replace("\n", "  ·  ").Replace("\r", ""); lBilgi.Visible = true; bilgiZ.Stop(); bilgiZ.Start(); SonBilgi = s;
        if (!Onizlemede && (!Visible || !ContainsFocus)) try { tepsi.ShowBalloonTip(6000, "MiSABoT", s.Length > 250 ? s[..250] : s, ToolTipIcon.Info); } catch { }
    }
    public string SonBilgi = "";

    public AnaForm(Motor m, Program.DevamBilgi devam)
    {
        this.m = m; Text = $"MiSABoT v{Guncelleme.Surum}"; Width = 1240; Height = 840; MinimumSize = new Size(1000, 680); StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tema.Bg; ForeColor = Tema.Yazi; Font = Tema.F; KeyPreview = true; Tema.KoyuBaslik(this);
        try { Icon = Icon.ExtractAssociatedIcon(Guncelleme.Exe); } catch { }
        lTeshis = new Label { Dock = DockStyle.Bottom, Height = 26, Font = Tema.FKucuk, ForeColor = Tema.Soluk, BackColor = Tema.Kenar, Padding = new Padding(16, 0, 16, 0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        lBilgi = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 34, Font = Tema.F, ForeColor = Tema.Yazi, BackColor = Color.FromArgb(40, 56, 96), Padding = new Padding(16, 0, 16, 0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Visible = false, Cursor = Cursors.Hand };
        lBilgi.Click += (_, _) => lBilgi.Visible = false; bilgiZ.Tick += (_, _) => { bilgiZ.Stop(); lBilgi.Visible = false; };
        Controls.Add(tabs); Controls.Add(lTeshis); Controls.Add(lBilgi); Controls.SetChildIndex(lBilgi, 1);
        lSurum = new Label { Dock = DockStyle.Top, Height = 40, Font = Tema.FKucuk, ForeColor = Tema.Soluk, BackColor = Tema.Kenar, AutoEllipsis = true };
        tabs.MenuAlt.Controls.Add(lSurum);
        AnaSayfa(); BecerilerSayfa(); YaratiklarSayfa(); VerimlilikSayfa(); SozlukSayfa(); OgrenilenSayfa(); TelefonSayfa(); AyarlarSayfa(); KilavuzSayfa();
        Tema.Uygula(this); Tema.Olcekle(this);
        if (!Onizlemede) { var e = Screen.FromPoint(Cursor.Position).WorkingArea; MinimumSize = new Size(Math.Min(MinimumSize.Width, e.Width), Math.Min(MinimumSize.Height, e.Height)); Size = new Size(Math.Min(Width, e.Width), Math.Min(Height, e.Height)); }
        TepsiKur(); PanelDegis();
        m.Degisti += () => { try { BeginInvoke(AnahtarlariYenile); } catch { } };
        Teshis.Arkada(30);
        m.BeceriBitti += s => { try { BeginInvoke(() => { IzgaralariBagla(); Bilgi(s); BeceriDurum(s); }); } catch { } };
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

    // ---------------- Genel ----------------
    Label lAg, lDurum, lMesaj, lYap, lAlan, lHedef, lHedef2, lUyari, lTeshis, lSurum, lHp, lMp, lTp, lHd; Kart kYap, kUyari; string yapBolum = "Başlarken";
    readonly Cubuk cHp = new() { Renk = Tema.Kirmizi }, cMp = new() { Renk = Tema.Mavi }, cTp = new() { Renk = Tema.Mor }, cHd = new() { Renk = Tema.Sari };
    readonly Dictionary<string, Label[]> ist = new(); YDugme bBas; readonly Dictionary<string, CheckBox> anahtar = new();
    Secici cbPortal, cbKoy, cbOy; NumericUpDown nUzak; Anahtar chPanel;
    static readonly (string k, string ad)[] PORTAL = { ("kapali", "Kapalı"), ("acik", "Açık"), ("oto", "Otomatik") }, KOY = { ("kapali", "Kapalı"), ("durdur", "Durdur"), ("don", "Alana dön") }, OYY = { ("kapali", "Kapalı"), ("oto", "Süre bitince"), ("acik", "Hep açık") };

    /// <summary>Alt alta dizilen (Dock=Top) denetimleri sırasıyla ekler.</summary>
    static T Yigin<T>(T p, params Control[] c) where T : Control { for (int i = c.Length - 1; i >= 0; i--) { c[i].Dock = DockStyle.Top; p.Controls.Add(c[i]); } return p; }
    static Panel Kutu(params Control[] c) => Yigin(new Panel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Tema.Kart }, c);
    /// <summary>Etiket · çubuk · değer satırı.</summary>
    static TableLayoutPanel CubukSatir(string ad, Cubuk c, Label deger)
    {
        var t = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Height = 30, BackColor = Tema.Kart, Margin = Padding.Empty }; t.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44)); t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        var l = Tema.Etiket(ad, Tema.FKalin, Tema.Soluk); l.Anchor = AnchorStyles.Left; c.Anchor = AnchorStyles.Left | AnchorStyles.Right; c.Margin = new Padding(0, 0, 14, 0);
        deger.AutoSize = false; deger.Dock = DockStyle.Fill; deger.TextAlign = ContentAlignment.MiddleRight; deger.Margin = Padding.Empty;
        t.Controls.Add(l, 0, 0); t.Controls.Add(c, 1, 0); t.Controls.Add(deger, 2, 0); return t;
    }
    /// <summary>Sayı kutusunu ve içindeki yazı kutusunu koyu yapar.</summary>
    static void Koyu(NumericUpDown n) { n.BorderStyle = BorderStyle.None; foreach (Control c in new Control[] { n }.Concat(n.Controls.Cast<Control>())) { c.BackColor = Tema.Kart2; c.ForeColor = Tema.Yazi; } }
    static Label Bosluk(int h) => new() { Height = h, BackColor = Color.Transparent };

    void AnaSayfa()
    {
        var sayfa = new Sayfa("Genel"); tabs.TabPages.Add(sayfa);
        var izgara = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1, BackColor = Tema.Bg };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60)); izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        var sol = new Panel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Tema.Bg, Margin = new Padding(0, 0, 8, 0) };
        var sag = new Panel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Tema.Bg, Margin = new Padding(8, 0, 0, 0) };
        izgara.Controls.Add(sol, 0, 0); izgara.Controls.Add(sag, 1, 0); sayfa.Controls.Add(izgara);

        // Durum: büyük yazı + başlat düğmesi
        lDurum = new Label { Font = Tema.FBuyuk, ForeColor = Tema.Yazi, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
        lMesaj = new Label { AutoSize = true, ForeColor = Tema.Soluk, Margin = Padding.Empty, Padding = new Padding(0, 6, 0, 0) };
        bBas = Tema.Dugme("Başlat  ·  F8", () => m.AcKapa(), 170, DugmeTur.Basari); bBas.Font = Tema.FKalin;
        var ust = new Panel { Height = 48, BackColor = Tema.Kart };
        var sarici = new Panel { Dock = DockStyle.Right, Width = 170, BackColor = Tema.Kart, Padding = new Padding(12, 1, 0, 1) }; sarici.Controls.Add(bBas); bBas.Dock = DockStyle.Fill;
        ust.Controls.Add(lDurum); ust.Controls.Add(sarici);
        var kDurum = new Kart(); Yigin(kDurum, ust, lMesaj);

        // Sıradaki adım: yazı sığdığı kadar satıra kayar, düğme sağda
        lYap = new Label { AutoSize = true, ForeColor = Tema.Yazi, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
        var bk = Tema.Dugme("Kılavuzda aç", () => KilavuzAc(yapBolum), 0, DugmeTur.Hayalet); bk.Anchor = AnchorStyles.Right; bk.Margin = new Padding(12, 0, 0, 0);
        var yp = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, BackColor = Tema.Kart, Margin = Padding.Empty };
        yp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); yp.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); yp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        yp.Controls.Add(lYap, 0, 0); yp.Controls.Add(bk, 1, 0);
        yp.Resize += (_, _) => lYap.MaximumSize = new Size(Math.Max(100, yp.Width - bk.Width - bk.Margin.Horizontal - 4), 0);
        kYap = new Kart { Baslik = "Sıradaki adım", Serit = Tema.Sari }; kYap.Controls.Add(yp); yp.Dock = DockStyle.Top;

        lUyari = new Label { AutoSize = true, ForeColor = Tema.Sari, MaximumSize = new Size(2000, 0) };
        kUyari = Tema.Kartla("Uyarılar", lUyari);

        // Karakter
        lHp = Tema.Etiket(""); lMp = Tema.Etiket(""); lTp = Tema.Etiket(""); lAlan = Tema.Etiket("", Tema.FKucuk, Tema.Soluk);
        var kKar = Tema.Kartla("Karakter", Kutu(CubukSatir("HP", cHp, lHp), CubukSatir("MP", cMp, lMp), CubukSatir("TP", cTp, lTp), Bosluk(6), lAlan));

        // Hedef
        lHedef = Tema.Etiket("", Tema.FKalin); lHd = Tema.Etiket(""); lHedef2 = Tema.Etiket("", Tema.FKucuk, Tema.Soluk);
        var kHed = Tema.Kartla("Hedef", Kutu(lHedef, CubukSatir("Can", cHd, lHd), lHedef2));

        // Bu oturum: eşit kutucuklar
        var ot = new TableLayoutPanel { ColumnCount = 5, RowCount = 1, AutoSize = true, BackColor = Tema.Kart }; ot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        foreach (var (k, ad) in new[] { ("sure", "Süre"), ("oldurme", "Öldürme"), ("hp", "HP pot"), ("mp", "MP pot"), ("tp", "TP kazanç") })
        {
            ot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            var l = new[] { Tema.Etiket(ad, Tema.FKucuk, Tema.Soluk), Tema.Etiket("-", Tema.FDeger), Tema.Etiket("", Tema.FKucuk, Tema.Soluk) }; ist[k] = l;
            foreach (var x in l) x.Margin = new Padding(0, 1, 0, 1);
            var kutu = Yigin(new Panel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Tema.Kart, Margin = new Padding(0, 0, 6, 0) }, l);
            Tema.Sar(l[0], kutu); Tema.Sar(l[2], kutu); ot.Controls.Add(kutu);
        }
        var kOt = Tema.Kartla("Bu oturum", ot);
        Yigin(sol, kDurum, kYap, kUyari, kKar, kHed, kOt);

        // Özellikler
        var oz = new List<Control>();
        foreach (var (k, ad) in new[] { ("hp_pot", "HP pot"), ("mp_pot", "MP pot"), ("rot", "Beceri rotasyonu  (F7)"), ("buff_aktif", "Bufflar"), ("oto", "Otomatik hedef"), ("alan", "Alan sınırı"),
                                         ("baglan", "Kopunca yeniden bağlan"), ("olunce_durdur", "Ölünce durdur"), ("gozlem_modu", "Gözlem: yalnız izle"), ("oyun_yard", "Oyunun yardımcısını kullan") })
        {
            var ch = new Anahtar { Text = ad, Checked = m.AnahtarOku(k), BackColor = Tema.Kart }; anahtar[k] = ch;
            ch.Click += (_, _) => { var s = m.AnahtarYaz(k, ch.Checked); if (ch.Checked != m.AnahtarOku(k)) { ch.Checked = m.AnahtarOku(k); Bilgi(s); } if (k == "gozlem_modu") D.Gozlem = a.GozlemModu; };
            oz.Add(ch);
        }
        var kOz = Tema.Kartla("Özellikler", Kutu(oz.ToArray()));

        // Davranış
        Secici Sec((string k, string ad)[] l, string deger, Action<string> yaz) { var s = new Secici(l) { Deger = deger }; s.Secildi += yaz; return s; }
        cbPortal = Sec(PORTAL, a.Otohedef.PortalMod, v => m.Komut("portal " + v, false));
        cbKoy = Sec(KOY, a.KoyMod, v => m.Komut("koymod " + v, false));
        cbOy = Sec(OYY, a.OyunYard ? a.OyunYardMod : "kapali", v => m.Komut("oyuny " + v, false));
        nUzak = new NumericUpDown { Width = 80, Maximum = 200, DecimalPlaces = 0, Value = (decimal)Uyum.Clamp(a.Otohedef.MaxMesafe, 0, 200), Dock = DockStyle.Right };
        Koyu(nUzak);
        nUzak.ValueChanged += (_, _) => { a.Otohedef.MaxMesafe = (double)nUzak.Value; Ayarlar.Kaydet(); };
        var uz = new Panel { Height = 32, BackColor = Tema.Kart }; var lu = new Label { Text = "En uzak hedef, metre", AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }; uz.Controls.Add(lu); uz.Controls.Add(nUzak);
        chPanel = new Anahtar { Text = "Oyun üstü panel", Checked = a.Panel.Aktif, BackColor = Tema.Kart }; chPanel.Click += (_, _) => { a.Panel.Aktif = chPanel.Checked; Ayarlar.Kaydet(); PanelDegis(); };
        Label Alt(string t) => Tema.Etiket(t, Tema.FKucuk, Tema.Soluk);
        var kDav = Tema.Kartla("Davranış", Kutu(Alt("Portal"), cbPortal, Bosluk(10), Alt("Köye düşünce"), cbKoy, Bosluk(10), Alt("Oyunun yardımcısı"), cbOy, Bosluk(12), uz, Alt("0: sınırsız"), Bosluk(6), chPanel));

        // Araçlar: iki sütunlu düğmeler
        var ar = new TableLayoutPanel { ColumnCount = 2, RowCount = 4, AutoSize = true, BackColor = Tema.Kart };
        ar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); ar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        foreach (var (t, f) in new (string, Action)[] { ("Barları bul", m.OtoSifirla), ("Elle kalibre (F9)", m.ElleKalibrasyonBaslat), ("Teşhis kaydet", () => D.Teshis = true),
                                                         ("İstatistik", IstatGoster), ("Gemini'ye sor", GeminiSor), ("Rapor paketi", () => Arka(() => "Masaüstüne kondu: " + Path.GetFileName(m.RaporPaketi()))),
                                                         ("Arşivi aktar", () => Arka(() => Arsiv.MasaustuneAktar())), ("Arşiv klasörü", ArsivAc) })
        { var b = Tema.Dugme(t, f, 0); b.AutoSize = false; b.Dock = DockStyle.Fill; b.Margin = new Padding(0, 0, 6, 6); ar.Controls.Add(b); }
        var kAr = Tema.Kartla("Araçlar", ar);
        var kis = new Label { AutoSize = true, MaximumSize = new Size(2000, 0), Font = Tema.FKucuk, ForeColor = Tema.Soluk, BackColor = Tema.Bg, Padding = new Padding(4, 0, 4, 0),
            Text = "F8 başlat/durdur  ·  F7 rotasyon  ·  F9 kalibre  ·  F12 alan merkezi  ·  F10 kapat  ·  Ctrl+F10 yeniden başlat" };
        lAg = new Label { AutoSize = true, MaximumSize = new Size(2000, 0), ForeColor = Tema.Yazi, BackColor = Tema.Kart };
        var kAg = Tema.Kartla("Ağ destek  ·  paket okuma", lAg);
        Yigin(sag, kOz, kDav, kAg, kAr, kis);
        sag.Resize += (_, _) => { kis.MaximumSize = new Size(Math.Max(100, sag.Width - Tema.S(8)), 0); lAg.MaximumSize = new Size(Math.Max(100, sag.Width - Tema.S(40)), 0); };
        sol.Resize += (_, _) => { lUyari.MaximumSize = new Size(Math.Max(100, sol.Width - Tema.S(40)), 0); lMesaj.MaximumSize = new Size(Math.Max(100, sol.Width - Tema.S(40)), 0); };
    }

    void ArsivAc() { try { Directory.CreateDirectory(Arsiv.Kok); System.Diagnostics.Process.Start("explorer.exe", "\"" + Arsiv.Kok + "\""); } catch (Exception e) { Bilgi("Arşiv: " + e.Message); } }

    void Arka(Func<string> is_)
    {
        Cursor = Cursors.WaitCursor;
        Task.Run(() => { string s; try { s = is_(); } catch (Exception e) { s = "Hata: " + e.Message; } try { BeginInvoke(() => { Cursor = Cursors.Default; Bilgi(s); }); } catch { } });
    }

    void GeminiSor()
    {
        if (!Gemini.Hazir) { Bilgi("Önce Telefon sekmesinde Gemini anahtarını girip açın."); tabs.SelectedIndex = 6; return; }
        var s = Tema.Sor(this, "Gemini'ye sor", "Soru (boş: ekranda ne oluyor, neden takıldı):"); if (s == null) return;
        Arka(() => m.Komut("sor " + s, false));
    }

    void AnahtarlariYenile()
    {
        foreach (var (k, ch) in anahtar) if (ch.Checked != m.AnahtarOku(k)) ch.Checked = m.AnahtarOku(k);
        cbPortal.Deger = a.Otohedef.PortalMod; cbKoy.Deger = a.KoyMod; cbOy.Deger = a.OyunYard ? a.OyunYardMod : "kapali";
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
        if (D.Hwnd == IntPtr.Zero) u.Add("⚠  Oyun penceresi bulunamadı"); else if (!D.Oyunda) u.Add(a.ArkaPlan ? "Oyun arka planda okunamıyor (simge durumunda olabilir), bot bekliyor" : "Oyun önde değil, bot bekliyor");
        if (D.Sohbet) u.Add("Sohbet açık, bot bekliyor");
        if (AgDestek.Kopuk) u.Add("Sunucudan 5 sn veri gelmiyor: bağlantı kopmuş olabilir");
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
            lDurum.Text = D.Gozlem ? "● Gözlemde" : D.Donus ? "● Merkeze dönüyor" : D.Acik ? "● Çalışıyor" : "● Durdu"; lDurum.ForeColor = renk;
            var ms = (D.Acik && !D.Onde && D.Oyunda ? "Oyun arka planda, pencereden okunuyor  ·  " : "") + D.Mesaj; lMesaj.Text = ms.Length > 110 ? ms[..110] : ms;
            cHp.Deger = D.Hp; cMp.Deger = D.Mp; cTp.Deger = D.Tp ?? 0;
            lHp.Text = $"{D.HpSayi}  ·  %{D.Hp:0}"; lMp.Text = $"{D.MpSayi}  ·  %{D.Mp:0}";
            var hiz = HudTpHiz(); lTp.Text = $"Sv {D.Seviye?.ToString() ?? "-"}  ·  %{(D.Tp is double tp ? tp.ToString("0.00") : "-")}" + (hiz is double h ? $"  ·  {h:0.00}/dk" : "");
            lAlan.Text = a.Alan.Aktif ? $"Alan: merkezden {(D.AlanKayip ? "eşleşmiyor" : D.AlanSapma is double sp ? $"%{sp:0}" : "-")} / sınır %{a.Alan.Yaricap:0}" + (D.Binek ? "  ·  binekte" : "") : "Alan sınırı kapalı" + (D.Binek ? "  ·  binekte" : "");
            var (hb, hc, hs) = HedefVeri(); lHedef.Text = hb; lHd.Text = hc; cHd.Deger = D.Hedef ? D.HedefHp : 0; lHedef2.Text = string.Join("\n", hs);
            var sure = Math.Max(Zaman.Simdi - D.Baslangic, 1); var sa = sure / 3600;
            void Is(string k, string v1, string v2) { ist[k][1].Text = v1; ist[k][2].Text = v2; }
            Is("sure", $"{(int)(sure / 3600)}:{(int)(sure % 3600 / 60):00}", "saat:dk"); Is("oldurme", D.Oldurme.ToString(), $"{D.Oldurme / sa:0} / saat");
            Is("hp", D.PotSay["hp"].ToString(), $"{D.PotSay["hp"] / sa:0} / saat"); Is("mp", D.PotSay["mp"].ToString(), $"{D.PotSay["mp"] / sa:0} / saat");
            Is("tp", $"%{D.TpKazanc:0.0}", $"%{D.TpKazanc / sa:0.0} / saat" + (hiz is double h2 && h2 > 0 && D.Tp is double t2 ? $" · seviyeye ~{(100 - t2) / h2:0} dk" : ""));
            var ag = !AgDestek.Dinliyor ? $"Durum: {AgDestek.Durum}" : $"Gecikme {(AgDestek.Gecikme >= 0 ? AgDestek.Gecikme.ToString("0") + " ms" : "-")}  ·  kayıp %{AgDestek.Kayip:0.0}  ·  {AgDestek.GelenHiz}/{AgDestek.GidenHiz} paket/sn"
                + (AgDestek.Harita != "" ? $"\nHarita: {AgDestek.Harita}" : "") + (AgDestek.SonMesaj != "" ? $"\nSon sunucu mesajı: {AgDestek.SonMesaj} ({Zaman.Simdi - AgDestek.SonMesajT:0} sn önce)" : "") + (AgDestek.Kopuk ? "\nSunucudan veri gelmiyor" : "")
                + (Ayarlar.A.AgKayit ? $"\nArşiv: {Arsiv.Durum}" + (Arsiv.Dusen > 0 ? $" · düşen {Arsiv.Dusen}" : "") : "");
            if (lAg.Text != ag) lAg.Text = ag;
            var uy = Uyarilar(); var ut = string.Join("\n", uy.Select(x => "•  " + x.Replace("⚠  ", ""))); if (lUyari.Text != ut) lUyari.Text = ut; kUyari.Visible = uy.Count > 0;
            var yp = Siradaki(); kYap.Visible = yp != null; if (yp is { } y) { lYap.Text = y.metin; yapBolum = y.bolum; }
            var oc = D.OcrSay; lSurum.Text = $"v{Guncelleme.Surum}\n{(Guncelleme.Hazir != null ? Guncelleme.Hazir + " hazır" : "güncel")}"; lTeshis.Text = $"OCR: {(Ocr.Hazir ? "hazır" : Ocr.Durum)} · hedef okuma {oc["hedef_ok"]}/{oc["hedef_ok"] + oc["hedef_yok"]} · {D.OcrMs:0} ms · HP kaynağı {D.HpKaynak} · reddedilen {D.RedSay} · son: {D.SonHedefMetin[..Math.Min(40, D.SonHedefMetin.Length)]} · {Guncelleme.Durum}";
            var bt = D.Acik ? "Durdur  ·  F8" : "Başlat  ·  F8"; if (bBas.Text != bt) { bBas.Text = bt; bBas.Tur = D.Acik ? DugmeTur.Tehlike : DugmeTur.Basari; }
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
