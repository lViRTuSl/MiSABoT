# MiSABoT 2.x — tam devir teslim (2026-12-18, sürüm 2.5.0)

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
- CI: `.github/workflows/bot.yml`, main'e her push'ta: test → derleme → `--arayuz-testi` (Windows'ta gerçek arayüz) → csproj `<Version>` yeni ise vX sürümü ve exe yayınlanır. Uygulama açılışta GitHub sürümünü denetleyip kendini günceller. Yani yayın = csproj sürümünü artır + push.
- Commit sonrası CI durumunu `gh api repos/lViRTuSl/MiSABoT/actions/runs?per_page=1` ile, sürümü `releases/latest` ile doğrulayın.
- Başka bir Claude oturumu da depoya yazabilir: değişiklikten önce `git pull --rebase` ve bu belgeleri okuyun.

## 5. Teşhis akışı (gerçek oyundan veri)
- Ayarlarda Teşhis açık ve GitHub token girili ise bot 5 dk'da bir `teshis` dalına tek commit ile yükler: `rapor/OZET.md`, `rapor/gunluk.txt`, `rapor/hatalar.txt`, `rapor/alan_olcum.txt`, `rapor/gemini_son.md`, `rapor/gemini_bilgi.json`, ayarlar (anahtarsız), `ornekler/beceri_*`, `ornekler/alan_*`, `ornekler/mini_*` (görüntü + sonuc.txt).
- Okuma: `gh api "repos/lViRTuSl/MiSABoT/contents/<yol>?ref=teshis" -H "Accept: application/vnd.github.raw"`.
- Erdem'in bot klasörü: `C:\Users\erdem\Downloads\MiSABoT_2.0`. Pencere 1920x1080; arayüz ikonları ~1.25 ölçekte; Alan Yarıçap 70, MiniBoyut 367x279.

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
- 2.5.0: Gemini otomatik model seçimi ve veri analizi.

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
