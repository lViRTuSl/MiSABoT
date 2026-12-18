# MiSABoT (yeni) — tasarım notu

Sıfırdan yazılan Misa Online botu. Eski bot (lViRTuSl/MisaYardimci) yalnız **okunan** bilgi kaynağıdır; ona, güncelleme sistemine ve Android uygulamasına dokunulmaz.

## Hedef
Kullanıcı hiç müdahale etmeden saatlerce doğru çalışan, hafif, tek parça bir bot. Sorun çıkınca kendini toparlar, gerekirse haber verir.

## Kesin sınırlar
- Oyun belleği okunmaz, şifre anahtarı çıkarılmaz, oyuna paket gönderilmez/değiştirilmez (hesap riski + koruma aşımı).
- Ağ yalnız **pasif** dinlenir (Npcap). Girdi yalnız insan hızında tuş/fare.

## Mimari
- **Dil:** C# .NET 8, tek exe (self-contained, single-file). Hızlı açılır; arka plandaki pencereden görüntü (Windows Graphics Capture); tuşlar oyunun tanıdığı yolla (SendInput / tarama kodu).
- **Okuma:** Genel OCR yok. Oyunun yazı tipinden öğrenilmiş rakam/harf kalıpları (şablon eşleme); can/mana/bar doluluğu piksel renginden. Yalnız V sayfası gibi nadir ekranlarda küçük ONNX modeli (~10 MB).
- **Ağdan okuma (pasif):** İlk kayıt: oyun UDP trafiği ŞİFRESİZ Unreal Engine bit akışı (bkz. DEVIR_NOTU). Önce paket/bunch başlıkları çözülür (aktör doğdu/yok oldu, harita, sunucu mesajları, bağlantı sağlığı); HP vb. özellikler sonraki aşama. Ekran okuma yalnız ağdan gelmeyen bilgiler için.
- **Durum makinesi:** Bot her an tek bir durumdadır (giriş ekranı, yükleniyor, avda, hedef arıyor, takıldı, öldü, çanta dolu, bağlantı koptu, panel açık…). Her durumun algılanması ve çözüm adımları ayrı; bilinmeyen durumda güvenli bekleme + ekran görüntüsüyle bildirim.
- **Bekçi süreç:** Ayrı küçük süreç; bot ya da oyun donarsa/kapanırsa yeniden açar, tek kopya kuralını uygular.
- **Kalibrasyon:** Sabit koordinat yok. Açılışta ekrandaki işaretler (bar çerçeveleri, simgeler) bulunur; çözünürlük/ölçek değişince yeniden. Seviye atlayınca ya da yeni beceri gelince V sayfası yeniden öğrenilir.
- **Gemini yardımcısı (sonraki aşama):** Ücretsiz Gemini modelleri alt ajan gibi kullanılır (ör. tanınmayan ekran/durum yorumu, olağandışı paket deseni özeti); asıl işi bot kendisi yapar, Gemini yoksa da çalışır. API anahtarını Erdem uygulamanın ayar ekranına kendisi girer, yalnız yerelde saklanır; sohbete ya da depoya girmez. Ücretsiz kota ve hız sınırına göre seyrek ve toplu çağrı, sınır aşılınca sessizce atlanır.
- **Uzaktan:** ntfy ile anında komut ve bildirim; telefonda bildirim butonlarıyla yönetim (ayrı uygulama şart değil).
- **Yayın:** Biriken gerçek oyun görüntüleri her sürümden önce CI'da test edilir; okuyamayan sürüm yayınlanmaz. Yeni sürüm ~60 sn sağlıklı çalışmazsa kendiliğinden eskiye döner. Kütüphane sürümleri sabit.
- **Geçiş:** Yeni bot önce eski botun yanında yalnız izleyerek çalışır; aynı kararları verdiği görülünce yerini alır.

## Eski bottan dersler (belgeler/DEVIR_NOTU.md, MisaYardimci)
- Ayar dosyası atomik yazılmalı (geçici dosya + replace, tek yazıcı, yedek).
- Tek kopya şart; güncelleme sonrası eski süreç kalınca klavye/fare kilitlendi.
- Sessiz hata yok: her hata türü ilk seferde günlüğe + rapora sağlık satırı.
- Kuyruklar sınırlı olmalı. Pencere seçiminde kendi süreçlerimiz hariç tutulmalı.
- OCR sorunlarının çoğu oyun grafik ayarı (bulanık yazı) ve açık FPS satırından çıktı → okuma bölgeleri FPS satırını dışlamalı, kalite düşünce kullanıcıya ayar uyarısı.
- Sahte "bağlantı koptu": açık paneller/imleç okuma bölgesini örtüyordu → durum algısı birden çok işarete dayanmalı.
- "Sıkıştım" yanlış alarmları: av yokluğu ile takılma ayrı durumlar.
- İndirme kesilmeleri kullanıcının DPI aracı (YeniKapı) yüzündendi; indirme sürdürülebilir olmalı.
- Windows konsolunda Türkçe print derlemeyi düşürdü → CI betikleri ASCII.
- Oyunun kendi oto potu ve Oto Av'ı var; bot onlarla çakışmamalı.

## Yol haritası
1. Ağ kaydı aracı (arac/MisaKayit) → trafik şifreli mi? (şu an)
2. Ekran yakalama + kalıp okuma çekirdeği, gerçek görüntü test seti.
3. Durum makinesi + bekçi.
4. Av/beceri mantığı, ntfy uzaktan kontrol.
5. Gölge mod (eski botla yan yana izleme) → geçiş.
