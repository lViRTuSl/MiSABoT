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

## Eski botun kuralları (misa_yardimci.py + DEVIR_NOTU, 17–18 Ara) ve Erdem'in 18 Ara düzeltmeleri

### Beceri öğrenme (V sayfası)
- Her şey V sayfasından okunur (yeni beceriler ve diğer sınıflar aynı kuralla). **Yeni (2.3.0):** okunan ad bilinen 7 Ninja becerisinden birine ≥ %75 benziyorsa (Katla+TrSade, ikinciden en az 8 puan önde) doğru yazımı ve türü kullanılır (ör. "Colgedekaybol" → Gölgede Kaybol, pasif). Bekleme/hazırlık yine ekrandan. AKTİF sekmesi, en çok 7 kart (x = 370 + 121,5·i, y = 826; 1920×1080'e göre, pencereye oranlanır). Simge doygunluğu < 40 = kart yok.
- Bilgi kutusundaki 8 hücre ETİKETE göre okunur (sıra beceriye göre değişir; ör. Hançer Girdabı'nda Hedef satırı yok): Bekleme, Hazırlık, Hedef, Alan, Hasar, Menzil.
- Tür:
  - **hedefli** (Erdem 18 Ara: hedef gerektiren ya da tek hedefli): Hedef "Gerekli" ya da Alan "Tek hedef".
  - **alan**: Alan "Alan hasarı" ya da Hedef "Gerektirmez".
  - **pasif (kapalı)**: en az 3 etiket okunduğu halde "Hasar" yok (okunamayan hücre yüzünden pasif sayılmaz), ya da ad/etiket/açıklamada görünmez·kaybol·gizlen·saklan geçiyor ve hedef gerektirmiyor. Hedefli + hasarlı ışınlanma (Geri Adım: "gözden kaybol, arkasında belir, sapla") hedefli sayılır.
  - **bilinmiyor** (MiSABoT ek güvenliği): bilgi kutusundan hiçbir etiket okunamadıysa pasif SAYILMAZ; bara konmaz, uyarı verilir. Kartların yarısı ya da fazlası okunamazsa tablo ve bar hiç değişmez.
- Yuvalar (bar her öğrenmede baştan kurulur, dolu olsa da):
  - **Erdem 18 Ara (eski 1-4 / 4-5-F1-F2 / F3 kuralının yerine):** hedefliler kart sırasıyla **1 → 2 → 3**, alanlar **F1 → 5 → 4**, pasif **F2**.
  - Bölge dolarsa önce F3, sonra öteki bölgelerin boş yuvaları (hedefli: 4, 5, F1, F2; alan: 3, 2, 1, F2; pasif: F1, 5, 4…).
  - Tablo (rotasyon) sırası yuvaya göre: 1, 2, 3, F1, 5, 4, F2, F3.
  - **F4 = MP iksiri, F5 = HP iksiri**, beceri konmaz.
- Sürükleme kartın V sayfasındaki gerçek sırasından tutar (okunamayan kart atlanınca kayma olmaz); bırakınca simge eşleşmesi ≥ 0,72 ile doğrulanır, tutmazsa bir kez yavaş sürüklenir, yine tutmazsa tuş yazılmaz + uyarı.
- Tabloya: **Bekleme sn = oyundaki bekleme süresi** (okunamazsa 0 + uyarı), **Tekrar sn** = bekleme / 3 (en az 1, okunamazsa 3; bot o beceriye en erken bu kadar sonra yeniden basar, eski botun basma aralığı), Cast = hazırlık + 0,3 (en çok 3). Eski ayarlarda Tekrar boşsa Bekleme kullanılır. Pasifler tuşuyla ama kapalı (⛔) girer, kullanıcı açabilir.
- Hedefli: mesafe 0, "yalnız dövüşte" işaretsiz (Z/R zaten hedefe yürür). Yakın alan: yalnız dövüşte. Uzak (menzil > 3 m ya da etikette uzak/büyü/menzil/ok): mesafe = menzil, dövüş şartı yok.
- Öğrenme sırasında bot durur, F9 durdurur; sonuç "Otomatik" profiline yazılır, eski liste "Kendi ayarım"da saklanır.
- Teşhis: her öğrenmede V sayfası, her kartın bilgi kutusu/adı ve okunanlar `ornekler/beceri_<zaman>/` altına yazılır (son 5 tutulur, rapor paketine girer).
- Arayüz (2.3.0): sonuç ve uyarılar pencereyi kilitleyen mesaj kutusuyla değil, sayfadaki durum satırı + alt bilgi şeridiyle (pencere arkadaysa tepsi balonu) gösterilir. Eskiden oyun öndeyken açılan kutu pencerenin arkasında kalıp tüm düğmeleri kilitliyordu.
- Derleme sunucusu her sürümde arayüz otomasyon testi çalıştırır (`--arayuz-testi`): her sayfadaki her düğme/kutu/tablo fareyle ulaşılabilir ve etkin mi; Beceriler'de Aktif/Yalnız dövüşte kutuları, Yukarı/Aşağı, HP durdur, Profil, Becerileri öğren ve Simge öğret gerçek tıklamayla denenir. Hata varsa sürüm yayınlanmaz.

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

## Alan ve mini harita (2.4.1)
- Mini harita kutusu eski botun yöntemiyle bulunur: ayar/boyut/M simgeleri birkaç ölçekte aday olarak aranır, geometrisi tutan üçlü seçilir. Yeni yer/boy ancak 10 sn sonra tekrar görülünce kabul edilir.
- En büyüğe getirme eski bot gibi sol tıkla döngüyle yapılır (önce en küçük, sonra büyüt; başa dönerse bir öncekine). 2.4.2: küçülmeden hemen önceki boy en büyük sayılır, kayıtlı boya güvenilmez.
- 2.4.2: oturum kaydındaki "Value must be set" hatası (seviye okunmadan açılış) giderildi.
- Alan ölçümü 9 parçalı eşleştirmeyle (en az 2 parça uyuşmalı); sapma birimi mini harita yarı boyunun yüzdesi (eski botla aynı).
- Dönüş kuralları eski botla aynı: dışarıda ≥2 sn ve dövüş yok; boşta süresi son öldürme/hasar/dönüşten sayılır; sıkışma yalnız hareketsizken.
- Teşhise alan_olcum.txt, ornekler/alan_* (dönüş anı) ve ornekler/mini_* (tanıma bölgesi + simge adayları) eklenir.
- Eski sürümde yanlış okunmuş beceri adları açılışta bilinen listeyle düzeltilir.

## Teşhis yükleme (2.4.0)
- Erdem 18 Ara: "şimdilik mevcut depoya yükle. sonra depoyu dışarıya kapatırız." Bot, Telefon sekmesindeki "Teşhis yükleme" ayarıyla (depo, dal, ince ayarlı GitHub anahtarı: yalnız bu depo, Contents okuma-yazma) dosyaları `teshis` dalına tek commit'te yükler: açılıştan 30 sn sonra, beceri öğrenme bitince ve 5 dk'da bir.
- Yüklenenler: `beceri/beceri_*/` (V sayfası jpg, kart kesitleri, okunan.json; her klasör bir kez), `rapor/OZET.md`, `rapor/hatalar.txt` ve `rapor/gunluk.txt` (son 300 satır), `rapor/ayarlar.json` (anahtarlar ve ntfy konusu silinmiş), `rapor/surum.txt`. Paket arşivi ve veritabanı yüklenmez. main/onizleme dalına yazmayı reddeder; dal derleme tetiklemez.
- Okuma: `gh api "repos/lViRTuSl/MiSABoT/contents/rapor/OZET.md?ref=teshis" -H "Accept: application/vnd.github.raw"`.

## Gemini (2.5.0)
- Telefon sayfası → Gemini: anahtar ayarda durur (teşhis/rapor yüklemelerinde silinir). "Modelleri getir" anahtarın metin üretebildiği modelleri listeler; Model "otomatik" ise sıra: adında hydrogen geçen model > en yeni kararlı flash > gemini-flash-latest > flash-lite > deneysel flash. Model hata verirse (kota, bulunamadı, sunucu) sıradakine geçilir; elle seçilen model de hata verirse flash'a düşülür. Anahtar geçersizse diğer modeller denenmez.
- Analiz (Cekirdek/Analiz.cs): her N dakikada (varsayılan 60, bot en az 10 dk çalıştıysa) ya da "Şimdi analiz et" ile; bot özeti, alan ölçüm istatistiği, ağ dinleme durumu, son 24 saat olay sayıları, karşılaşmalar, hatalar, günlük sonu ve ayarlar birkaç KB'lık özete çevrilip gönderilir. Yanıt JSON: özet, bulgular (önem 1-3, isteğe bağlı ayar önerisi), kalıcı bilgiler.
- Model eğitilmez: kalıcı bilgiler gemini_bilgi.json'da birikir (en çok 60) ve sonraki analizlere bağlam olarak verilir. Raporlar gemini/analiz_*.md ve gemini_son.md (teşhis dalına da yüklenir). Önem 3 bulgular telefona bildirilir.
- Ayar önerileri yalnız izinli ayarlar için ve sınırlı aralıkta: Hp.Esik 20-85, Mp.Esik 5-70, TusAraligi 0.3-3, Alan.Yaricap 20-95, Otohedef.TakilmaSn 2-15, AtilmaAralik 3-30, KorSure 2-20. Elle "Seçili öneriyi uygula" ile ya da "otomatik uygula" açıksa (varsayılan kapalı) uygulanır; her değişiklik günlüğe yazılır.
