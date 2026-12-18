# Eski bot → MiSABoT 2.0 özellik eşlemesi

Eski bot (lViRTuSl/MisaYardimci, Python) ve Android uygulamasındaki her özelliğin yeni yerdeki karşılığı.

| Eski özellik | MiSABoT 2.0 | Yer |
|---|---|---|
| Pencere bulma, ön plana alma, ekran yakalama | P/Invoke, DPI farkında, istemci alanı | Windows/WinPlatform.cs |
| Tuş/fare gönderme (pydirectinput) | SendInput, tarama kodu, kendi tuşunu işaretler | Windows/WinPlatform.cs |
| Kullanıcı tuşlarını izleme, sohbet algılama | Alt düzey klavye kancası | Windows/KlavyeKanca.cs |
| OCR (Windows OCR + EasyOCR) | PP-OCR Latin ONNX, exe içine gömülü | Cekirdek/Ocr.cs |
| HP/MP/TP çubukları, sayı okuma, sahte okuma eleme | Çubuk adayları + sayı oyu + maks oyu | Cekirdek/Okuma.cs, Karar.cs, Motor/Okuyucu.cs |
| Seviye, hedef adı/seviyesi/mesafesi, portal | Aynı kurallar (3/2/30 ardışık oy) | Cekirdek/Metin.cs, Karar.cs |
| Otomatik hedef, uzaklık sınırı, takılma/kaçma | Av döngüsü | Motor/Savas.cs |
| Beceri rotasyonu, bekleme, hazırlık, buff, sürekli | Rotasyon + profiller | Motor/Savas.cs, Cekirdek/Ayarlar.cs |
| Beceri öğrenme (V sayfası), yuva planı | Kart okuma + yuva planı | Motor/BeceriOgren.cs, Karar.cs |
| HP/MP pot, eşikler | Öncelikli tuş kuyruğu | Motor/Savas.cs |
| Ölünce durma, köye dönüş, merkez | Dönüş akışı | Motor/Savas.cs, Baglanti.cs |
| Bağlantı kopması, yeniden bağlanma | Teşhis + bağlan | Motor/Baglanti.cs |
| Oyun içi Misa Yardımcısı kutusu (süre, TP) | Ayrıştırma + otomatik aç/kapat | Motor/OyunY.cs |
| Alan öğretme (mini harita / harita) | Şablon eşleme | Motor/Alan.cs |
| Kalibrasyon (oto/elle) | Aynı | Motor/Motor.cs |
| Gözlem modu | Aynı | Motor/Motor.cs |
| Yaratık veritabanı, karşılaşma, istatistik | SQLite (misabot.db) | Cekirdek/Veritabani.cs |
| Ad sözlüğü, OCR ad düzeltme | Kümeleme + ad_duzelt.json | Cekirdek/Karar.cs, Arayuz/Sayfalar.cs |
| Verimlilik tabloları, öğrenilenler, rapor paketi | Aynı | Motor/Rapor.cs |
| Sesli uyarılar | Gömülü wav, yoksa bip | Cekirdek/Karar.cs (Ses) |
| Arayüz sekmeleri, tepsi, oyun üstü panel | WinForms, koyu tema | Arayuz/*.cs |
| Kısayollar F7–F12, Ctrl+F10 | Aynı | Motor/Motor.cs |
| Kılavuz | Gömülü kilavuz.md | Kaynaklar/kilavuz.md |
| Otomatik güncelleme + bekçi (geri alma) | GitHub release + sha256, bekçi kopyası | Cekirdek/Guncelleme.cs |
| Android uygulaması (bildirim, uzaktan komut, ekran, istatistik) | ntfy (telefona ntfy uygulaması) | Cekirdek/Uzak.cs, Motor/Komut.cs |
| — (yeni) | Gemini'ye sor (anahtar yalnız ayarda) | Cekirdek/Gemini.cs |

Ağ trafiği (Iris) okuma bu sürümde yok; sonraki aşama.

## Eski botun kuralları (misa_yardimci.py + DEVIR_NOTU, 17–18 Ara; MiSABoT'ta aynen)

### Beceri öğrenme (V sayfası)
- Her şey V sayfasından okunur; ad/sınıf listesi yok (yeni beceriler ve diğer sınıflar aynı kuralla). AKTİF sekmesi, en çok 7 kart (x = 370 + 121,5·i, y = 826; 1920×1080'e göre, pencereye oranlanır). Simge doygunluğu < 40 = kart yok.
- Bilgi kutusundaki 8 hücre ETİKETE göre okunur (sıra beceriye göre değişir; ör. Hançer Girdabı'nda Hedef satırı yok): Bekleme, Hazırlık, Hedef, Alan, Hasar, Menzil.
- Tür:
  - **hedefli**: "Hasar" var ve Hedef "Gerekli" (ya da Hedef yok, Alan "Tek hedef").
  - **alan**: "Hasar" var, Hedef "Gerektirmez" ya da Alan "Alan hasarı".
  - **pasif (kapalı)**: "Hasar" yok, ya da ad/etiket/açıklamada görünmez·kaybol·gizlen·saklan geçiyor ve hedef gerektirmiyor. Hedefli + hasarlı ışınlanma (Geri Adım: "gözden kaybol, arkasında belir, sapla") hedefli sayılır.
  - **bilinmiyor** (MiSABoT ek güvenliği): bilgi kutusundan hiçbir etiket okunamadıysa pasif SAYILMAZ; bara konmaz, uyarı verilir. Kartların yarısı ya da fazlası okunamazsa tablo ve bar hiç değişmez.
- Yuvalar (bar her öğrenmede baştan kurulur, dolu olsa da):
  - hedefliler kart sırasıyla **1-2-3-4** (taşarsa 5, F1, F2),
  - alanlar kalanlardan **4-5-F1-F2** (taşarsa 3, 2, 1),
  - pasifler **F3 → F2 → F1** (sonra 5…1); hedefli/alan F3'e konmaz.
  - **F4 = MP iksiri, F5 = HP iksiri**, beceri konmaz.
- Sürükleme kartın V sayfasındaki gerçek sırasından tutar (okunamayan kart atlanınca kayma olmaz); bırakınca simge eşleşmesi ≥ 0,72 ile doğrulanır, tutmazsa bir kez yavaş sürüklenir, yine tutmazsa tuş yazılmaz + uyarı.
- Tabloya: basma aralığı = bekleme / 3 (en az 1 sn, okunamazsa 3 sn), hazırlama = hazırlık + 0,3 (en çok 3). Pasifler tuşuyla ama kapalı (⛔) girer, kullanıcı açabilir.
- Hedefli: mesafe 0, "yalnız dövüşte" işaretsiz (Z/R zaten hedefe yürür). Yakın alan: yalnız dövüşte. Uzak (menzil > 3 m ya da etikette uzak/büyü/menzil/ok): mesafe = menzil, dövüş şartı yok.
- Öğrenme sırasında bot durur, F9 durdurur; sonuç "Otomatik" profiline yazılır, eski liste "Kendi ayarım"da saklanır.

### Rotasyon
- Sıradaki beceriden başlanır (1,2,3,4,5,F1,F2,1,…); kapalı, tuşu geçersiz ya da hedef türü uymayan atlanır.
- Yakın alan (dövüş) becerisi: hedef ≤ 2 m ise her zaman; hedefin canı < %99,5 ve ≤ 3 m ise bas; mesafe okunamazsa yalnız can azaldıysa.
- Diğerleri: mesafe sınırı > 0 ve hedef daha uzaksa basılmaz ("yaklaşılıyor"); mesafe okunamazsa engellenmez.
- HP, rotasyonun "en az HP" değerinin altındaysa beceri basılmaz (pot eşiği becerileri durdurmaz). Oyuncu hedefe saldırma kapalıysa oyuncuya beceri yok.
- Tuş kuyruğu önceliği: alan dönüşü > pot > hedef > sürekli > beceri. Kuyruğa girmeyen basış sayılmaz.

### Pot
- Kaynak önce bar üstündeki sayılar (1,5 sn tazeyse); yoksa renk. Renk düşüşünde kısa titremeye basılmaz: genişlik doğruysa 0,6 sn, değilse 1,2 sn bekler, potu asla kesmez.

### Hedef ve sürekli tuşlar
- Z ile hedef seçilir (R yaklaşıp vurur, düz vuruş yok); can azalmazsa TAB. Hedef paneli okunamazsa körlemesine kip (Z sonrası beceriler).
- "En uzak hedef" (0 = sınırsız) yalnız taze ve dokunulmamış (can ≥ %99) hedefe uygulanır; alan sınırına yaklaşınca ≤ 15 m.
- Sürekli tuşlar insan gibi küçük sapmayla basılır; makro halkası dönüyorsa tekrar basılmaz. Uzak hedefe R ile yürünmez.
- Portal: açık = hep saldır, kapalı = hep TAB, otomatik = portal HP'si 30 sn'de %10 düşmüyorsa 5 dk kapat; atlama serisi Z R TAB TAB ×2.

### Alan, köy, binek
- Alan dışına çıkınca merkeze döner; vurulan hedef (can < %99) en çok 20 sn bitirilir. Ani büyük sıçrama tek ölçümle kabul edilmez.
- Merkeze dönüş av gerçekten durduysa: 3 takılma + 30 sn kıpırdamama (sıkışma), 8 uzak hedef + 120 sn boş, ya da 180 sn av yok.
- Yeniden bağlandıktan sonra merkeze zorla dönülmez, doğrudan saldırılır.
- Binekteyken beceriler pasifse H ile inilir; 2 basışta inilemezse 20 sn sonra yeniden. Oyunun yardımcısı çalışırken binek ve alan bizim işimiz değil.
- Köye düşünce: kapalı / durdur / alana dön (kayıtlı merkeze koş).
