using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MiSABoT.Arayuz;

/// <summary>Koyu, sade tema: renkler, yazı tipleri ve kendi çizdiğimiz denetimler (kart, çubuk, düğme, anahtar, seçici, yan menü).</summary>
static class Tema
{
    public static readonly Color Bg = Color.FromArgb(17, 19, 24), Kenar = Color.FromArgb(12, 14, 18), Kart = Color.FromArgb(26, 29, 36), Kart2 = Color.FromArgb(38, 42, 52),
        Cizgi = Color.FromArgb(48, 53, 66), Yazi = Color.FromArgb(232, 234, 240), Soluk = Color.FromArgb(139, 147, 163), Vurgu = Color.FromArgb(99, 140, 255),
        Yesil = Color.FromArgb(52, 199, 120), Sari = Color.FromArgb(245, 183, 64), Kirmizi = Color.FromArgb(239, 83, 80), Mavi = Color.FromArgb(66, 133, 244), Mor = Color.FromArgb(156, 110, 255);
    public static Font F, FKucuk, FKalin, FBuyuk, FBaslik, FDeger, FSayfa, FIkon, FLogo;
    /// <summary>Ekran ölçeği (125% = 1.25). Windows yazıları kendisi büyütür; sabit piksel ölçüleri S() ve Olcekle() ile büyütülür.</summary>
    public static float O = 1f; static float Y = 1f;
    public static int S(int v) => (int)Math.Round(v * O);
    public static float S(float v) => v * O;
    static Tema() => Yazilar();
    static void Yazilar()
    {
        Font N(string a, float b) => new(a, b * Y);
        F = N("Segoe UI", 9.75f); FKucuk = N("Segoe UI", 8.25f); FKalin = N("Segoe UI Semibold", 10f); FBuyuk = N("Segoe UI Semibold", 18f);
        FBaslik = N("Segoe UI Semibold", 8.25f); FDeger = N("Segoe UI Semibold", 15f); FSayfa = N("Segoe UI Semibold", 17f); FIkon = N("Segoe MDL2 Assets", 12f); FLogo = N("Segoe UI Semibold", 15f);
    }
    /// <summary>Ölçeği ayarlar; denetimler kurulmadan önce çağrılmalı. yaziDa: önizlemede yazıları da büyüt (gerçek ekranda Windows büyütür).</summary>
    public static void Olcek(float o, bool yaziDa) { O = Math.Max(1f, o); Y = yaziDa ? O : 1f; Yazilar(); }
    /// <summary>Kurulmuş bir pencerenin sabit ölçülerini (boyut, boşluk, tablo sütunları, ızgara satırları) ölçeğe göre büyütür.</summary>
    public static void Olcekle(Control k)
    {
        if (O == 1f) return;
        k.SuspendLayout(); Ol(k); k.ResumeLayout(true);
    }
    /// <summary>Etiketi kabın genişliğine göre satıra kaydırır (sabit genişlik yerine).</summary>
    public static T Sar<T>(T l, Control kap, int pay = 0) where T : Label
    {
        l.AutoSize = true; void Ayar() => l.MaximumSize = new Size(Math.Max(40, kap.ClientSize.Width - kap.Padding.Horizontal - l.Margin.Horizontal - S(pay) - (kap is ScrollableControl { AutoScroll: true } ? SystemInformation.VerticalScrollBarWidth : 0)), 0);
        kap.Resize += (_, _) => Ayar(); Ayar(); return l;
    }
    /// <summary>Izgara yüksekliği satır sayısına göre (en çok enCok): az satırda boşluk ve kaydırma çubuğu olmaz.</summary>
    public static void Uzat(DataGridView g, int enCok)
    {
        g.Tag = "uzat"; enCok = S(enCok);
        void H() { int h = g.ColumnHeadersHeight + 2; foreach (DataGridViewRow r in g.Rows) if (r.Visible) h += r.Height; g.Height = Math.Min(enCok, Math.Max(h, g.ColumnHeadersHeight + g.RowTemplate.Height + 2)); }
        g.RowsAdded += (_, _) => H(); g.RowsRemoved += (_, _) => H(); g.DataBindingComplete += (_, _) => H(); g.ColumnHeadersHeightChanged += (_, _) => H(); g.RowHeightChanged += (_, _) => H(); H();
    }
    static Padding P(Padding p) => new(S(p.Left), S(p.Top), S(p.Right), S(p.Bottom));
    static Size Z(Size z) => new(S(z.Width), S(z.Height));
    static void Ol(Control c)
    {
        if (c is not Form && c.Parent is not (FlowLayoutPanel or TableLayoutPanel) && c.Dock == DockStyle.None) c.Location = new Point(S(c.Left), S(c.Top));
        c.Size = c.Tag as string == "uzat" ? new Size(S(c.Width), c.Height) : Z(c.Size);
        c.MinimumSize = Z(c.MinimumSize); c.MaximumSize = Z(c.MaximumSize); c.Margin = P(c.Margin); if (c is not Arayuz.Kart) c.Padding = P(c.Padding);
        if (c is TableLayoutPanel t)
        {
            foreach (ColumnStyle x in t.ColumnStyles) if (x.SizeType == SizeType.Absolute) x.Width = S(x.Width);
            foreach (RowStyle x in t.RowStyles) if (x.SizeType == SizeType.Absolute) x.Height = S(x.Height);
        }
        if (c is DataGridView g)
        {
            g.ColumnHeadersHeight = S(g.ColumnHeadersHeight); g.RowTemplate.Height = S(g.RowTemplate.Height);
            foreach (DataGridViewRow r in g.Rows) r.Height = g.RowTemplate.Height;
        }
        if (c is ListBox lb && lb.DrawMode != DrawMode.Normal) lb.ItemHeight = S(lb.ItemHeight);
        foreach (Control x in c.Controls) Ol(x);
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
    /// <summary>Başlık çubuğunu koyu yapar (Windows 10 20H1+ / 11).</summary>
    public static void KoyuBaslik(Form f)
    {
        f.HandleCreated += (_, _) => { try { int v = 1; if (DwmSetWindowAttribute(f.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref v, 4); } catch { } };
    }
    static void KoyuKaydirma(Control c)
    {
        if (c.IsHandleCreated) try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { }
        else c.HandleCreated += (_, _) => { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } };
    }

    public static void Uygula(Control c)
    {
        if (c is not (Arayuz.Kart or YDugme or Anahtar or Secici or Cubuk or Gezgin or NavOge))
            c.BackColor = c is TextBox or ComboBox or NumericUpDown or ListBox or RichTextBox ? Kart2 : c.Parent is Arayuz.Kart || c.Parent?.BackColor == Kart ? Kart : c.Parent?.BackColor ?? Bg;
        if (c is not (NavOge or YDugme)) c.ForeColor = c.ForeColor == Control.DefaultForeColor || c.ForeColor == SystemColors.WindowText || c.ForeColor == SystemColors.ControlText ? Yazi : c.ForeColor;
        if (c.Font == Control.DefaultFont) c.Font = F;
        if (c is TextBox t) t.BorderStyle = BorderStyle.FixedSingle;
        if (c is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
        if (c is NumericUpDown n) n.BorderStyle = BorderStyle.None;
        if (c is ComboBox or ScrollBar or ListBox or RichTextBox or TextBox { Multiline: true } or UpDownBase or DataGridView or PropertyGrid || c is ScrollableControl { AutoScroll: true } || c.GetType().Name is "UpDownButtons" or "PropertyGridView")
        {
            var ad = c is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer"; void K() { try { SetWindowTheme(c.Handle, ad, null); } catch { } }
            if (c.IsHandleCreated) K(); else c.HandleCreated += (_, _) => K();
        }
        if (c is DataGridView g) Izgara(g);
        if (c is PropertyGrid pg)
        {
            pg.BackColor = Bg; pg.ViewBackColor = Kart; pg.ViewForeColor = Yazi; pg.LineColor = Kart2; pg.CategoryForeColor = Soluk; pg.HelpBackColor = Kart; pg.HelpForeColor = Soluk;
            pg.ViewBorderColor = Cizgi; pg.HelpBorderColor = Cizgi; pg.CategorySplitterColor = Kart2; pg.SelectedItemWithFocusBackColor = Color.FromArgb(50, 70, 120);
        }
        if (c is ScrollableControl { AutoScroll: true } or ListBox or RichTextBox or DataGridView or TextBox { Multiline: true }) KoyuKaydirma(c);
        foreach (Control x in c.Controls) Uygula(x);
    }

    public static void Izgara(DataGridView g)
    {
        g.BackgroundColor = Kart; g.GridColor = Cizgi; g.BorderStyle = BorderStyle.None; g.EnableHeadersVisualStyles = false;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal; g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Kart, ForeColor = Soluk, Font = FBaslik, SelectionBackColor = Kart, Padding = new Padding(6, 0, 0, 0) };
        g.ColumnHeadersHeight = 34; g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; g.RowTemplate.Height = 30;
        g.DefaultCellStyle = new DataGridViewCellStyle { BackColor = Kart, ForeColor = Yazi, SelectionBackColor = Color.FromArgb(40, 56, 96), SelectionForeColor = Yazi, Padding = new Padding(6, 0, 0, 0) };
        g.RowHeadersVisible = false; g.AllowUserToResizeRows = false; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
    }

    public static Label Etiket(string t, Font f = null, Color? r = null) => new() { Text = t, AutoSize = true, Font = f ?? F, ForeColor = r ?? Yazi, Margin = new Padding(3, 4, 3, 4) };
    public static YDugme Dugme(string t, Action a, int w = 0, DugmeTur tur = DugmeTur.Ikincil)
    {
        var b = new YDugme { Text = t, Tur = tur, AutoSize = w == 0, Width = w > 0 ? w : 90, Height = 34, Margin = new Padding(0, 4, 8, 4) }; if (a != null) b.Click += (_, _) => a(); return b;
    }
    public static Kart Kartla(string baslik, Control icerik)
    {
        var p = new Arayuz.Kart { Baslik = baslik }; icerik.Dock = DockStyle.Top; p.Controls.Add(icerik); return p;
    }

    public static GraphicsPath Yuvarlak(RectangleF r, float y)
    {
        var p = new GraphicsPath(); y = Math.Min(y, Math.Min(r.Width, r.Height) / 2); if (y <= 0.5f) { p.AddRectangle(r); return p; }
        float d = y * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    public static void Doldur(Graphics g, Color r, RectangleF a, float y) { g.SmoothingMode = SmoothingMode.AntiAlias; using var b = new SolidBrush(r); using var p = Yuvarlak(a, y); g.FillPath(b, p); }
    public static Color Ac(Color c, int d) => Color.FromArgb(c.A, Uyum.Clamp(c.R + d, 0, 255), Uyum.Clamp(c.G + d, 0, 255), Uyum.Clamp(c.B + d, 0, 255));

    public static string Sor(IWin32Window sahip, string baslik, string soru, string deger = "")
    {
        using var f = new Form { Text = baslik, Width = 480, Height = 190, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, BackColor = Bg, Font = F };
        KoyuBaslik(f);
        var l = new Label { Text = soru, Left = 16, Top = 16, Width = 440, ForeColor = Yazi }; var t = new TextBox { Left = 16, Top = 46, Width = 440, Text = deger };
        var ok = Dugme("Tamam", null, 90, DugmeTur.Birincil); ok.DialogResult = DialogResult.OK; ok.SetBounds(270, 90, 90, 34);
        var ip = Dugme("Vazgeç", null, 90); ip.DialogResult = DialogResult.Cancel; ip.SetBounds(366, 90, 90, 34);
        f.Controls.AddRange(new Control[] { l, t, ok, ip }); f.AcceptButton = ok; f.CancelButton = ip; Uygula(f); Olcekle(f);
        return f.ShowDialog(sahip) == DialogResult.OK ? t.Text.Trim() : null;
    }
}

/// <summary>Yuvarlak köşeli kart: üstte küçük başlık, altta boşluk bırakır (kartlar üst üste dizilince ara oluşur).</summary>
sealed class Kart : Panel
{
    public const int ARA = 12; string baslik;
    public string Baslik { get => baslik; set { baslik = value; Padding = new Padding(Tema.S(18), Tema.S(string.IsNullOrEmpty(value) ? 14 : 40), Tema.S(18), Tema.S(16 + ARA)); Invalidate(); } }
    public Color Renk = Tema.Kart; public Color? Serit;
    public Kart()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Baslik = null; BackColor = Tema.Kart;
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Bg);
        var r = new RectangleF(0, 0, Width - 1, Height - 1 - Tema.S(ARA)); Tema.Doldur(e.Graphics, Renk, r, Tema.S(12f));
        if (Serit is Color s) { using var b = new SolidBrush(s); e.Graphics.FillRectangle(b, 0, Tema.S(12f), Tema.S(3f), r.Height - Tema.S(24f)); }
        if (!string.IsNullOrEmpty(baslik)) TextRenderer.DrawText(e.Graphics, baslik.ToUpper(new System.Globalization.CultureInfo("tr-TR")), Tema.FBaslik, new Point(Tema.S(18), Tema.S(16)), Tema.Soluk);
    }
}

/// <summary>Yuvarlak ilerleme çubuğu.</summary>
sealed class Cubuk : Control
{
    double deger; public Color Renk = Tema.Vurgu;
    public double Deger { get => deger; set { var v = Uyum.Clamp(value, 0, 100); if (Math.Abs(v - deger) > 0.05) { deger = v; Invalidate(); } } }
    public Cubuk() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); Height = 8; Margin = new Padding(0, 9, 12, 0); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Kart);
        var r = new RectangleF(0, 0, Width - 1, Height - 1); Tema.Doldur(e.Graphics, Tema.Kart2, r, Height / 2f);
        if (deger > 0) Tema.Doldur(e.Graphics, Renk, new RectangleF(0, 0, Math.Max(Height, (float)((Width - 1) * deger / 100)), Height - 1), Height / 2f);
    }
}

enum DugmeTur { Birincil, Ikincil, Hayalet, Tehlike, Basari }

/// <summary>Yuvarlak, düz düğme.</summary>
sealed class YDugme : Button
{
    bool ust, bas; DugmeTur tur;
    public DugmeTur Tur { get => tur; set { tur = value; Invalidate(); } }
    public YDugme()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand; Font = Tema.F; Padding = new Padding(14, 0, 14, 0);
    }
    Color Zemin => tur switch { DugmeTur.Birincil => Tema.Vurgu, DugmeTur.Tehlike => Color.FromArgb(178, 58, 58), DugmeTur.Basari => Color.FromArgb(34, 150, 90), DugmeTur.Hayalet => Parent?.BackColor ?? Tema.Kart, _ => Tema.Kart2 };
    public override Size GetPreferredSize(Size s) { var t = TextRenderer.MeasureText(Text, Font); return new Size(t.Width + Padding.Horizontal, Math.Max(Tema.S(34), t.Height + Tema.S(14))); }
    protected override void OnMouseEnter(EventArgs e) { ust = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { ust = false; bas = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { bas = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { bas = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Bg);
        var z = Zemin; if (tur == DugmeTur.Hayalet && ust) z = Tema.Kart2; else if (bas) z = Tema.Ac(z, -12); else if (ust) z = Tema.Ac(z, 16);
        if (!Enabled) z = Tema.Kart2;
        Tema.Doldur(e.Graphics, z, new RectangleF(0, 0, Width - 1, Height - 1), Tema.S(8f));
        if (tur == DugmeTur.Hayalet) { using var p = new Pen(Tema.Cizgi); using var yol = Tema.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), Tema.S(8f)); e.Graphics.DrawPath(p, yol); }
        var yr = Enabled ? tur is DugmeTur.Birincil or DugmeTur.Tehlike or DugmeTur.Basari ? Color.White : Tema.Yazi : Tema.Soluk;
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(Tema.S(4), 0, Width - Tema.S(8), Height), yr, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Aç/kapa anahtarı (CheckBox yerine): yazı solda, anahtar sağda.</summary>
sealed class Anahtar : CheckBox
{
    public Anahtar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand; Height = 34; Margin = new Padding(0, 2, 0, 2);
    }
    public override Size GetPreferredSize(Size s) { var t = TextRenderer.MeasureText(Text, Font); return new Size(t.Width + Tema.S(64), Tema.S(34)); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent?.BackColor ?? Tema.Kart);
        int w = Tema.S(38), h = Tema.S(20), x = Width - w - 2, y = (Height - h) / 2, i = Tema.S(3);
        Tema.Doldur(g, Checked ? Tema.Vurgu : Tema.Kart2, new RectangleF(x, y, w, h), h / 2f);
        var d = h - 2 * i; Tema.Doldur(g, Checked ? Color.White : Tema.Soluk, new RectangleF(Checked ? x + w - d - i : x + i, y + i, d, d), d / 2f);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, x - Tema.S(8), Height), Enabled ? ForeColor : Tema.Soluk, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Parçalı seçici: birkaç seçenekten biri (açılır liste yerine).</summary>
sealed class Secici : Control
{
    readonly (string k, string ad)[] l; int sec, ust = -1;
    public string[] Adlar => l.Select(x => x.ad).ToArray();
    public event Action<string> Secildi;
    public string Deger { get => l[sec].k; set { var i = Array.FindIndex(l, x => x.k == value); if (i >= 0 && i != sec) { sec = i; Invalidate(); } } }
    public Secici(params (string k, string ad)[] l)
    {
        this.l = l; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 32; Cursor = Cursors.Hand; Font = Tema.F; Margin = new Padding(0, 2, 0, 6);
    }
    int Bul(int x) => Uyum.Clamp(x * l.Length / Math.Max(1, Width), 0, l.Length - 1);
    protected override void OnMouseMove(MouseEventArgs e) { var i = Bul(e.X); if (i != ust) { ust = i; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { ust = -1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e) { var i = Bul(e.X); if (i != sec) { sec = i; Invalidate(); Secildi?.Invoke(l[i].k); } }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent?.BackColor ?? Tema.Kart);
        Tema.Doldur(g, Tema.Kart2, new RectangleF(0, 0, Width - 1, Height - 1), Tema.S(8f));
        float k = Tema.S(3f), w = (Width - 2 * k) / l.Length;
        for (int i = 0; i < l.Length; i++)
        {
            var r = new RectangleF(k + i * w, k, w, Height - 2 * k - 1);
            if (i == sec) Tema.Doldur(g, Tema.Vurgu, r, Tema.S(6f)); else if (i == ust) Tema.Doldur(g, Tema.Ac(Tema.Kart2, 12), r, Tema.S(6f));
            var f = TextRenderer.MeasureText(l[i].ad, Font).Width > r.Width - 6 ? Tema.FKucuk : Font;
            TextRenderer.DrawText(g, l[i].ad, f, Rectangle.Round(r), i == sec ? Color.White : Tema.Soluk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

/// <summary>Sayfa: yan menüde bir öğe. Başlığı Gezgin ekler.</summary>
class Sayfa : Panel
{
    public readonly string Baslik; public string Ikon;
    public Sayfa(string baslik) { Baslik = baslik; Dock = DockStyle.Fill; AutoScroll = true; Visible = false; }
}

sealed class NavOge : Control
{
    public string Ikon; public bool Secili; bool ust;
    public NavOge() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); Height = 40; Dock = DockStyle.Top; Cursor = Cursors.Hand; Font = Tema.F; }
    protected override void OnMouseEnter(EventArgs e) { ust = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { ust = false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Tema.Kenar);
        if (Secili || ust) Tema.Doldur(g, Secili ? Tema.Kart2 : Tema.Kart, new RectangleF(Tema.S(10f), Tema.S(3f), Width - Tema.S(20f), Height - Tema.S(6f)), Tema.S(8f));
        if (Secili) Tema.Doldur(g, Tema.Vurgu, new RectangleF(Tema.S(10f), Tema.S(12f), Tema.S(3f), Height - Tema.S(24f)), Tema.S(1.5f));
        TextRenderer.DrawText(g, Ikon ?? "", Tema.FIkon, new Rectangle(Tema.S(24), 0, Tema.S(24), Height), Secili ? Tema.Vurgu : Tema.Soluk, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(Tema.S(58), 0, Width - Tema.S(62), Height), Secili ? Tema.Yazi : Tema.Soluk, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Sekme denetimi yerine: solda menü, sağda sayfa. TabControl'ün kullandığımız kısmıyla aynı arayüz.</summary>
sealed class Gezgin : Control
{
    static readonly Dictionary<string, string> IKON = new()
    {
        ["Genel"] = "\uE80F", ["Beceriler"] = "\uE945", ["Yaratıklar"] = "\uE7FC", ["Verimlilik"] = "\uE9D2", ["Ad Sözlüğü"] = "\uE82D", ["Öğrenilenler"] = "\uEA80",
        ["Telefon"] = "\uE8EA", ["Ayarlar"] = "\uE713", ["Kılavuz"] = "\uE897"
    };
    public sealed class Liste
    {
        readonly Gezgin g; readonly List<Sayfa> l = new(); public Liste(Gezgin g) => this.g = g;
        public int Count => l.Count; public Sayfa this[int i] => l[i]; public int IndexOf(Sayfa s) => l.IndexOf(s);
        public void Add(Sayfa s) { l.Add(s); g.Ekle(s); }
    }
    public readonly Liste TabPages; readonly Panel menu = new() { Dock = DockStyle.Left, Width = 216, BackColor = Tema.Kenar, Padding = new Padding(0, 0, 0, 12) };
    readonly Panel icerik = new() { Dock = DockStyle.Fill, BackColor = Tema.Bg }; readonly Panel ogeler = new() { Dock = DockStyle.Fill, BackColor = Tema.Kenar };
    readonly List<NavOge> nav = new(); int sec = -1;
    public readonly Panel MenuAlt = new() { Dock = DockStyle.Bottom, AutoSize = true, BackColor = Tema.Kenar, Padding = new Padding(16, 8, 16, 0) };
    public event EventHandler SelectedIndexChanged;
    public Gezgin()
    {
        TabPages = new Liste(this); Dock = DockStyle.Fill; BackColor = Tema.Bg;
        var logo = new Label { Dock = DockStyle.Top, Height = 76, Text = "MiSABoT", Font = Tema.FLogo, ForeColor = Tema.Yazi, Padding = new Padding(22, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.Kenar };
        menu.Controls.Add(ogeler); menu.Controls.Add(MenuAlt); menu.Controls.Add(logo);
        Controls.Add(icerik); Controls.Add(menu);
    }
    void Ekle(Sayfa s)
    {
        s.Ikon ??= IKON.TryGetValue(s.Baslik, out var i) ? i : "\uE8A5"; s.BackColor = Tema.Bg; s.Padding = new Padding(28, 8, 28, 16);
        var b = new Label { Text = s.Baslik, Font = Tema.FSayfa, ForeColor = Tema.Yazi, Dock = DockStyle.Top, Height = 64, TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.Bg };
        s.ControlAdded += (_, e) => { if (e.Control != b && s.Controls.Contains(b)) b.SendToBack(); };
        s.Controls.Add(b); icerik.Controls.Add(s);
        var n = new NavOge { Text = s.Baslik, Ikon = s.Ikon }; int k = nav.Count; n.Click += (_, _) => SelectedIndex = k; nav.Add(n);
        ogeler.Controls.Add(n); n.BringToFront();
        if (sec < 0) SelectedIndex = 0;
    }
    public int SelectedIndex
    {
        get => sec;
        set
        {
            if (value < 0 || value >= nav.Count || value == sec) return; sec = value;
            for (int i = 0; i < nav.Count; i++) { nav[i].Secili = i == sec; nav[i].Invalidate(); TabPages[i].Visible = i == sec; }
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public Sayfa SelectedTab => sec >= 0 ? TabPages[sec] : null;
}

/// <summary>Ayar ızgarasında True/False yerine Açık/Kapalı.</summary>
public sealed class EvetHayir : System.ComponentModel.BooleanConverter
{
    public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext c, System.Globalization.CultureInfo k, object v, Type t) => t == typeof(string) && v is bool b ? (b ? "Açık" : "Kapalı") : base.ConvertTo(c, k, v, t);
    public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext c, System.Globalization.CultureInfo k, object v) => v is string s ? s == "Açık" || s.Equals("true", StringComparison.OrdinalIgnoreCase) : base.ConvertFrom(c, k, v);
    public override StandardValuesCollection GetStandardValues(System.ComponentModel.ITypeDescriptorContext c) => new(new[] { true, false });
}

/// <summary>Alt ayar grupları: tür adı yerine boş görünür, tıklayınca açılır.</summary>
public sealed class Acilir : System.ComponentModel.ExpandableObjectConverter
{
    public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext c, System.Globalization.CultureInfo k, object v, Type t) => t == typeof(string) ? "" : base.ConvertTo(c, k, v, t);
}
