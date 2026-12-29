# MiSABoT 2.x — tam devir teslim (2026-12-18, sürüm 2.5.0)

Son güncelleme: 2026-12-30 · Yapay zekâ talimatları: `AGENTS.md` · Her iş, §12 **İş günlüğü** bölümüne aynı iş içinde yazılır.

## 0. Şu anki durum (2026-12-30)

- Son sürüm **2.5.0** (2026-12-18). O tarihten beri bu depoda geliştirme **yapılmadı**: sahibi işi ayrı, gizli bir depoda sürdürüyor. Burası herkese açık eski koldur.
- Bu kolun bilinen en büyük eksiği: oyunun 18-19 Aralık güncellemesinden sonra oyun yazılımla üretilen tuşları yok sayıyor; 2.5.0 ekranı okuyabilir ama **oyunda tuşa basamaz**. Bu depoda düzeltilmedi.
- Açık soru: dışarıdan bir kullanıcı issue #1'de (2026-12-19) oyun güncellemesinden sonra yeni sürüm çıkıp çıkmayacağını soruyor; yanıtlanmadı. Yanıtı ve deponun geleceğini (sürdürme, arşivleme, gizli yapma) sahibi belirler.
- Dallar: `main` (yayın), `teshis` (botun yüklediği teşhis dosyaları, herkese açık), `onizleme` (derlemede çizilen arayüz resimleri).
- Aşağıdaki bölümler 2.5.0'ın anlatımıdır ve o sürüm için geçerlidir.

Bu belge, projeyi sıfırdan devralacak bir Claude oturumu (ya da geliştirici) için tek giriş noktasıdır. Önce bunu, sonra `TASARIM.md`, `OZELLIKLER.md` ve `DEVIR_NOTU.md`'yi okuyun. Gizli anahtar bu depoda yoktur ve olmamalıdır (depo herkese açık).

## 1. Proje ve sahibi
- Sahip: Erdem (GitHub lViRTuSl). Türkçe, çok kısa yanıt ister; token tasarrufu; her aşama bitince kısa rapor; test ve derleme geçince sormadan yayınla.
- Oyun: Misa Online (Misa Games, Unreal Engine tabanlı MMORPG). Erdem Ninja oynar; bot sınıftan bağımsız olmalı.
- Amaç: eski botun (lViRTuSl/MisaYardimci, Python, 115 MB) yerine hafif, sağlam, arka planda bile çalışan "oyun asistanı". Önce ekran okuyan bot; geliştirme aşamasında pasif paket okuyan destek sistemi.
- Erdem'in beklentisi: "ilk sürüm bile önceki uygulamadan daha iyi olmalı"; eski botun tüm özellikleri eksiksiz taşınmalı.

## 2. Kesin kurallar (Erdem'in kendi sözleri)
- "Mevcut bota ya da çalışma sistemine hiçbir şekilde temas etmeyeceğiz." MisaYardimci deposu yalnız okunur (kaynak/kural referansı).
- "bellek okuma yok, paket gönderme/değiştirme yok, şifre anahtarı çıkarma yok." Ağ tarafı yalnız pasif dinleme (Npcap). Npcap kendiliğinden kurulmaz, kullanıcı kurar.
- "API anahtarları sohbete yazılmaz, uygulama ayarına girilir." GitHub token ve Gemini anahtarı yalnız uygulama ayarında durur; Teshis.cs ve Rapor.cs yüklemeden önce bunları siler (Gemini.Anahtar, Teshis.Anahtar, Uzak.Konu). Bunu bozan değişiklik yapmayın; TeshisTestleri bunu doğrular.
- Erdem'in onayı olmadan: para harcama, kullanıcının cihazına kurulum/ayar değişikliği, herkese açık paylaşım yok.
- Erdem depoyu ileride dışarıya kapatacak ("şimdilik mevcut depoya yükle, sonra depoyu dışarıya kapatırız"); güvenlik önlemlerini devirden sonra kendisi alacak.

## 3. Depo ve dosya haritası (github.com/lViRTuSl/MiSABoT)
- `MiSABoT/` ana uygulama (C# WinForms, hedefler net48 + net8.0-windows; Costura ile tek exe ~11 MB).
  - `Cekirdek/`: Ayarlar (tüm ayar sınıfları, Gunluk, Klasor), Durum (paylaşılan anlık durum D, Kuyruk<T>), Goruntu (Gri görüntü, şablon eşleştirme Eslestir/Adaylar), Ocr, Okuma, Metin, Karar (beceri adları, yuva kuralları, Bilinen liste), AlanOlcum (mini harita kayması ölçümü), Veritabani (SQLite: olay, karsilasma, saatlik, gunluk, oturum, anlik, yaratik), Guncelleme (GitHub sürümünden kendini günceller), Uzak (ntfy telefon bildirim/komut), Teshis (teşhis dalına yükleme), Gemini, Analiz, Platform/Uyum.
  - `Motor/`: Motor (ana döngü, komutlar), Okuyucu (ekran okuma), Savas (rotasyon, iksir, otohedef), Alan (alan sınırı, mini harita bulma/büyütme, merkeze dönüş), BeceriOgren (V sayfasından becerileri öğrenme), Baglanti, OyunY (oyun penceresi), Rapor (5 dk'da bir özet, teşhis, Gemini zamanlama), Komut (telefon komutları).
  - `Ag/`: AgDestek (pasif UDP dinleme: gecikme, kayıp, harita, kopma, sunucu mesajları), Arsiv.
  - `Windows/`: WinPlatform (PrintWindow ile arka plan ekran okuma, PostMessage ile tuş), KlavyeKanca.
  - `Arayuz/`: AnaForm, Sayfalar (tüm sekmeler), Tema, OyunPaneli, Onizleme, ArayuzTesti (`--arayuz-testi`: gerçek tıklamalı arayüz testi ve 100/125/150% çakışma denetimi).
  - `Kaynaklar/`: sablon (ikon şablonları), sesler, natif, kilavuz.md.
- `testler/MiSABoT.Testler/`: xUnit (52 test). Paralel çalışma kapalı (statik Ayarlar). SahteEkranTesti sahte oyun ekranıyla uçtan uca; AlanTestleri; KararTestleri; MetinTestleri; AgTestleri; ArsivTestleri; TeshisTestleri; GeminiTestleri.
- `MisaKayit` (ayrı araç, 0.1.0): ağ trafiği + ekran karesi eşzamanlı kayıt/analiz.
- `belgeler/`: TASARIM.md (hedef, sınırlar, mimari, eski bottan dersler, yol haritası), OZELLIKLER.md (özellik haritası, sürüm notları), DEVIR_NOTU.md (ağ analizi bulguları ve geçmiş), bu belge.

## 4. Derleme, test, yayın akışı
- Yerel derleme: `dotnet build MiSABoT -nologo -v q`. Test: `cd testler && dotnet test MiSABoT.Testler` (~50 sn).
- CI: `.github/workflows/bot.yml`, main'e `MiSABoT/**`, `testler/**` ya da iş akışı dosyası değişen push'ta: test → derleme → `--arayuz-testi` (Windows'ta gerçek arayüz) → csproj `<Version>` yeni ise vX sürümü ve exe yayınlanır. Uygulama açılışta GitHub sürümünü denetleyip kendini günceller. Yani yayın = csproj sürümünü artır + push.
- Commit sonrası CI durumunu `gh api repos/lViRTuSl/MiSABoT/actions/runs?per_page=1` ile, sürümü `releases/latest` ile doğrulayın.
- Başka bir Claude oturumu da depoya yazabilir: değişiklikten önce `git pull --rebase` ve bu belgeleri okuyun.

## 5. Teşhis akışı (gerçek oyundan veri)
- Ayarlarda Teşhis açık ve GitHub token girili ise bot 5 dk'da bir `teshis` dalına tek commit ile yükler: `rapor/OZET.md`, `rapor/gunluk.txt`, `rapor/hatalar.txt`, `rapor/alan_olcum.txt`, `rapor/gemini_son.md`, `rapor/gemini_bilgi.json`, ayarlar (anahtarsız), `ornekler/beceri_*`, `ornekler/alan_*`, `ornekler/mini_*` (görüntü + sonuc.txt).
- Okuma: `gh api "repos/lViRTuSl/MiSABoT/contents/<yol>?ref=teshis" -H "Accept: application/vnd.github.raw"`.
- Deneme ortamı: pencere 1920x1080; arayüz ikonları ~1.25 ölçekte; Alan Yarıçap 70, MiniBoyut 367x279.

## 6. Oyun kuralları (eski bottan alınan ve Erdem'in düzelttiği)
### Beceri yuvaları (Erdem'in kuralı, eski botun kuralını geçersiz kılar)
- Hedefli / tek hedef beceriler: 1-2-3 tuşları.
- Alan etkili beceriler: F1-5-4.
- Pasif beceri: F2.
- F4/F5: iksirler.
- Beceri adları bilinen Ninja listesine bulanık eşleşir (Karar.Bilinen); kayıtlı adlar yüklemede düzeltilir.
- "Bekleme sn" = gerçek bekleme süresi; "Tekrar sn" = bekleme/3.
- Beceri öğrenme V sayfasından OCR ile; teşhis görüntüleri ornekler/beceri_*'ye. Gerçek V sayfasında OCR doğruluğu hâlâ Erdem'in denemesine bağlı (Erdem öğrenmeyi kendisi yeniden çalıştıracak).
### Alan ve mini harita (2.4.1–2.4.2, eski botun mini_kutu_bul ve dönüş kurallarının birebir taşınması)
- MiniKutuBul: 0.7–1.4 ölçek; adaylar yarım ölçekte, tam ölçekte rafine; şablon sol-üst ofsetleri ayar +21/+19, boyut +2/+12, M +18; boyut ve ayar ikonlarının altı 6 px içinde hizalı; genişlik ≥ 120; üst = alt − w/1.30; M hizalı, M yoksa iki ikon ≥ 0.85.
- MiniBolge: boyut/konum değişikliği en az 10 sn sonra tekrar görülürse kabul.
- MiniEnBuyuk: sol tıkla döngü; kutu küçülene kadar tıkla, küçülmeden hemen önce büyüdüyse o genişlik en büyüktür; sonra o genişliğe kadar büyüt. Kayıtlı MiniBoyut'a güvenilmez.
- AlanOlcum: referans görüntüye 9 yamalı kabadan inceye eşleşme; boyut farklıysa ölçekli ve ölçeksiz denenir, daha çok yaması uyan seçilir. Sapma mini harita yarı boyunun %'si; sınır %Yaricap.
- Dönüşler: "dışarı" (sınır aşıldı), "devral" (eski bottaki gibi, misa_yardimci.py:3869 kuralı) gerçek ve doğru. Mini harita bir pencereyle örtülürse önceki kutu korunur.
- 18 Ara akşam testi: 900/900 ölçüm okundu, yanlış dönüş yok.

## 7. Paket (ağ) analizi bulguları (ayrıntı DEVIR_NOTU.md)
- Oyunun UDP trafiği şifresiz: sohbet, harita adı, sunucu mesajları, aktör doğma/kaybolma okunabiliyor; gecikme, kayıp, şehir/av durumu çıkarılabiliyor. Bir TCP bağlantısı ve web trafiği şifreli.
- Yaratıklar, HP, konum Unreal Iris replikasyon katmanında; çözülmedi (yol haritasında). Erdem: önce ekran okuyan uygulama, Iris sonra.
- AgDestek yalnız dinler; hiçbir paket gönderilmez/değiştirilmez.

## 8. Gemini (2.5.0)
- Anahtar: Telefon sayfası → Gemini → API anahtarı (yalnız yerel ayar dosyasında).
- Model: "otomatik" iken anahtarın listelediği modellerden sıra: adında hydrogen geçen (ör. gemini-4-hydrogen) > en yeni kararlı flash (ör. gemini-3.8-flash) > gemini-flash-latest > flash-lite > deneysel flash. Hata (kota, 404, sunucu) olursa sıradakine geçer; 401/403 anahtar hatasında durur. "hydrogen" Google'ın genel model sayfasında yok (2026-11 itibarıyla); üçüncü taraf listelerinde gemini-4-hydrogen geçiyor. Anahtarın listesinde yoksa flash kullanılır. "Modelleri getir" listeyi doldurur, elle seçim yapılabilir.
- Analiz (Cekirdek/Analiz.cs): bot verisi birkaç KB'lık özete çevrilip gönderilir; yanıt JSON (özet, bulgular, bilgi). Model eğitilmez (Gemini'de ince ayar yok): kalıcı bilgiler gemini_bilgi.json'da birikip bağlam olarak verilir. Ayar önerileri yalnız izinli listede ve sınırlı aralıkta; elle ya da "otomatik uygula" açıkken (varsayılan kapalı) uygulanır.

## 9. Sürüm geçmişi (özet)
- 2.0.0: ilk ekran okuyan bot (Erdem beğenmedi: 80 MB, tasarım).
- 2.1.0: C# net48 tek exe 11.2 MB, arka plan okuma + PostMessage, pasif Npcap, yeni arayüz.
- 2.2.x: veri arşivi; "zaten çalışıyor" penceresi düzeltmesi.
- 2.3.0: Beceriler sayfası düzeltildi (modal pencereler kaldırıldı, kutular çizildi), yuva kuralları, CI arayüz testi.
- 2.4.0: teşhis yükleme. 2.4.1: alan/mini harita düzeltmesi. 2.4.2: akıllı MiniEnBuyuk, Vt.OturumAc "Value must be set" düzeltmesi.
- 2.5.0: Gemini otomatik model seçimi ve veri analizi. (Bu depodaki son sürüm.)

## 10. Bilinen sorunlar ve açık işler
- OZET'te her yaratık için TP verimi "0 %/dk" görünüyor: incelenmedi, muhtemel hata.
- Beceri OCR'ı gerçek V sayfasında doğrulanmadı; Erdem yeniden öğretecek, teşhis beceri_* klasörüne bakın.
- 20 sn'lik "eşleşmiyor" dönemleri kendiliğinden düzeliyor; izlenmeli.
- Gemini analizi gerçek anahtarla henüz çalıştırılmadı: ilk analiz raporu teşhis dalında rapor/gemini_son.md'ye düşecek.
- Yol haritası: Iris katmanından yaratık/HP/konum okuma (pasif); Gemini'nin ekran görüntüsüyle tanı (Gemini.TANI hazır); depo gizliliği ve teşhis için ayrı özel depo; ücretsiz Gemini modellerini uygulama içi alt ajan olarak kullanma.

## 11. Yeni oturum için ilk adımlar
1. Bu belgeyi, TASARIM.md ve OZELLIKLER.md'yi oku; `git log --oneline -20`.
2. Teşhis dalındaki son rapor/OZET.md, gunluk.txt, hatalar.txt, gemini_son.md'ye bak.
3. Değişiklik → testler → csproj sürümünü artır → push → CI ve sürümü doğrula → Erdem'e kısa Türkçe rapor.

## 12. İş günlüğü

En yeni kayıt en üstte: tarih · istek · yapılan ve neden · deneme · denenmeyen · sürüm ve commit.

- **2026-12-30** · Sahibi her projede eksiksiz devir belgesi istedi. §0, §12, §13 eklendi, CI tetikleyicisi düzeltildi, `AGENTS.md` ve `CLAUDE.md` yazıldı. Kod ve iş akışı değişmedi, sürüm çıkmadı.
- **2026-12-18** · Proje tek günde kuruldu ve 2.5.0'a geldi (§9, §13).

## 13. Commit geçmişi (2026-12-30'a kadar tamamı)

- 2026-12-18 `2bc55ff` Belgeler: tam devir teslim (DEVIR_TESLIM.md)
- 2026-12-18 `52e6f61` 2.5.0: Gemini otomatik model seçimi (hydrogen > flash), model listesi, veri analizi ve raporlar
- 2026-12-18 `c0a0979` 2.4.2: mini harita en büyüğe getirme daha az tıkla, oturum kaydı hatası, mini harita sahte ekran testi
- 2026-12-18 `fb40d83` 2.4.1: mini harita tanıma eski bota göre, alan ölçümü ve dönüş kuralları, teşhise alan/mini kayıtları
- 2026-12-18 `fc0a849` v2.4.0: teşhis dosyalarını depodaki teshis dalına otomatik yükleme (beceri okumaları, özet, hata/günlük sonu, anahtarsız ayarlar)
- 2026-12-18 `b0bcf0d` v2.3.0: Beceriler sayfası (kilitleyen mesaj kutuları kaldırıldı, onay kutuları, Profil), yeni yuva kuralları (hedefli 1-2-3, alan F1-5-4, pasif F2), ad düzeltme, Bekleme/Tekrar, beceri teşhis görüntüleri, CI arayüz otomasyon testi
- 2026-12-18 `4c48733` v2.2.2: bekçi kalp yolu (zaten çalışıyor iletisi), beceri bilgi kutusu okuma, eski bot kuralları belgesi
- 2026-12-18 `46a2afb` v2.2.1: Arşivi aktar düğme adı kısaltıldı (1.25 ölçekte kesiliyordu)
- 2026-12-18 `1f2c1c2` v2.2.0: oyun trafiği veri arşivi (pasif, etiketli, oturumlu, sıkıştırılmış) + dışa aktarma
- 2026-12-18 `36aa65b` v2.1.0: Ayarlar alt satır hizası, sürüm 2.1.0
- 2026-12-18 `c0c9c0e` Arayüz: koyu kaydırma çubukları ve açılır listeler, ızgaralar satır sayısına göre uzar, bar satırları sabit yükseklik, mesafe notu ayrı satır
- 2026-12-18 `bdc8706` Önizleme ekrandan büyük pencereleri de çizer; Bu oturum kutucukları ve seçiciler dar alanda sığar
- 2026-12-18 `decdb8d` Devir notu ve README: net48, arka plan, ağ destek, ölçek, önizleme, sahte ekran testleri
- 2026-12-18 `758fc7a` Arayüz: durum ve sıradaki adım yazıları satıra kayar; açıklamalar pencere genişliğine uyar; önizleme raporu dalda, CI ekranı büyütüldü
- 2026-12-18 `ae33189` Uçtan uca sahte ekran testleri: bar bulma, HP potu (önde/arka plan), arka plan kapalıyken tuş yok, sürekli tuşlar
- 2026-12-18 `421fec7` Ekran ölçeğine uyum (%125/%150): sabit ölçüler ölçeklenir; önizleme 3 ölçek x 2 boyut ve otomatik kesilme/çakışma raporu
- 2026-12-18 `16b5e01` Arayüz düzeltmeleri: Beceriler/Verimlilik kartları, Türkçe ayar adları, koyu sayı kutuları
- 2026-12-18 `eee21fa` Arka planda okuma (PrintWindow) ve tuş iletme; paket okuyan ağ destek sistemi (pasif Npcap); önizleme dalı
- 2026-12-18 `15d6283` Arayüz: yan menü, kartlar, anahtarlar, seçiciler; derlemede önizleme görüntüleri
- 2026-12-18 `bb6634e` Boyut: .NET Framework 4.8 hedefi, gömülü kütüphaneler, sıkıştırılmış onnxruntime, ADPCM sesler (~80 MB → ~7 MB)
- 2026-12-18 `9751df8` Testler, derleme/yayın akışı, özellik eşlemesi ve belgeler
- 2026-12-18 `db04903` Arayüz: ana pencere, sekmeler, tepsi, oyun üstü panel, program girişi
- 2026-12-18 `8f90fae` Kılavuz, ad sözlüğü düzeltmeleri, Gemini'ye sor, ayar ızgarası
- 2026-12-18 `bc14e5d` Windows: pencere, ekran yakalama, SendInput, klavye dinleme
- 2026-12-18 `b97c176` Motor: rapor, istatistik, verimlilik, hata sayacı, uzak komutlar
- 2026-12-18 `8de6ad1` Motor: kopan bağlantıda otomatik yeniden giriş
- 2026-12-18 `93fc734` Motor: beceri öğrenme (V sayfası), oyun yardımcısı (Y), C paneli kesin TP
- 2026-12-18 `f848ba4` Motor: alan (mini harita, öğretme, dönüş, binek), köy, gözlem, iksir sayımı
- 2026-12-18 `ca63dde` Motor: algı, OCR okuyucu, kalibrasyon, takip, pot/beceri/sürekli/otohedef
- 2026-12-18 `9876456` MiSABoT 2.0: çekirdek (görüntü, metin, ayarlar, veritabanı, kararlar, OCR, ntfy, güncelleme, bekçi)
- 2026-12-18 `4cd592c` Devir notu: önce ekran okuyan bot, Iris sonra
- 2026-12-18 `b92f661` Ağ: UE paket çözücü ve 10 dakikalık kayıt bulguları
- 2026-12-18 `5ad94f6` Tasarım: Gemini yardımcısı maddesi
- 2026-12-18 `89b8db4` MisaKayit 0.2: etiketsiz kayıt, saniyede 1 oyun karesi, canlı Unreal ad taraması
- 2026-12-18 `29be39a` İlk ağ kaydı sonucu: şifresiz UE UDP akışı
- 2026-12-18 `b1d6cc8` MisaKayit: release main'e itmede açılır
- 2026-12-18 `95a6aa3` Tasarım notu, devir notu ve MisaKayit pasif ağ kaydı aracı
