## Başlarken
1) Oyunu 'Pencereli tam ekran' modunda açın (1920x1080 önerilir).
2) Aracı yönetici olarak çalıştırın (MiSABoT.exe kendisi ister).
3) Oyuna geçin: araç HP/MP barlarını kendisi bulur ve sayılarla doğrular. Genel'daki 'Sıradaki adım' kartı
   bu sırada ne beklediğini söyler. Barlar bulunamazsa: Araçlar → Elle kalibre (F9).
4) Ayarlar'dan tuşlarınızı kontrol edin (Potlar ve Hedef, Beceriler ve Bufflar, Sürekli Tuşlar ve Alan).
5) Oyundayken F8 ile başlatın / durdurun.

Araç oyunun belleğine dokunmaz: yalnız ekranı okur ve insan hızında tuşa basar.
Oyun simge durumundayken, sohbet açıkken (Enter) ve gözlem modundayken hiçbir tuşa basılmaz.
Oyun arka planda (üstü başka pencereyle kapalı) olsa da okur ve tuşları doğrudan oyuna iletir; bkz. 'Arka planda çalışma'.

## Genel
Durum: ÇALIŞIYOR (yeşil) · DURDU (gri) · GÖZLEM (sarı, araç tuşa basmaz).
Karakter: HP / MP / TP çubukları, seviye ve TP hızı; alan sınırı açıksa merkezden uzaklık.
Hedef: ad, seviye, tür, mesafe, can; bu yaratıkla geçmiş dövüş bilgisi.
Bu oturum: süre, öldürme, HP/MP pot ve TP kazancı (saatlik ortalamalarla).
Sarı satırlar uyarıdır (oyun önde değil, sohbet açık, köyde, oto portal kapalı...).
En alttaki küçük satır teşhis içindir (OCR motoru, okuma başarısı).

## Potlar
Ayarlar → Potlar ve Hedef.
HP/MP 'Eşik %' altına inince pot tuşuna basılır; 'Bekleme sn' iki pot arası en kısa süredir.
'İkisi birden gerekirse aynı anda bas' açıksa iki pot birlikte basılır.
Genel'daki 'HP pot' / 'MP pot' anahtarlarıyla açılıp kapanır.
Pot her zaman en öncelikli tuştur; kuyrukta beklemez. Alan dönüşü sırasında pot basılmaz
(harita barları kapatır) — oyunun kendi yedek pot sistemi çalışır.

## Beceri rotasyonu ve bufflar
Ayarlar → Beceriler ve Bufflar.
Rotasyon: listedeki beceriler sırayla, 'Beceri tuşları arası sn' (varsayılan 1 sn) arayla basılır.
Her becerinin 'Bekleme sn' değeri o beceriye tekrar basmadan önce beklenecek süredir.
'Hedef türü' ve 'En fazla m' ile bir beceriyi yalnız belirli hedeflerde / mesafede kullanabilirsiniz.
'Yalnız dövüşte' işaretli beceri hedefe koşarken basılmaz; hedefin canı azalmaya başlayınca (dövüş başlayınca) basılır.
'HP bu yüzdenin altındaysa rotasyonu durdur': canınız azken saldırmayı bırakır.
Bufflar: 'Süre sn' dolmadan 'Erken sn' kadar önce yeniden basılır. Genel → 'Bufflar' ile açılır.
F7: rotasyonu hızlıca aç/kapat.

## Sürekli tuşlar (Z, R, E)
Ayarlar → Sürekli Tuşlar ve Alan → Sürekli basılan tuşlar.
Beceri öğren düğmesi: V beceri sayfasını açıp becerileri okur, tabloyu doldurur (hedef gerekli → 1-4, alan → yalnız yakın dövüşte, en fazla 2 m; görünmezlik/hasarsız → tuşsuz), boş yuvalara sürükler. Profil: 'Kendi ayarım' ile 'Otomatik' arasında geçiş; eski liste silinmez.
Her satır 'Her kaç sn' aralıkla basılır. 'Ne zaman': her_zaman ya da hedef_varken.
Önerilen: Z (en yakın hedef) her 1 sn · R (oyunun ASİSTAN'ı: yaklaşır ve vurur) her 1 sn · E (kalkan) her 2 sn.
Tüm tuşlar tek sırada, insan hızında (saniyede en çok ~5) basılır; hiçbiri üst üste binmez.
Öncelik: pot → hedef/portal → Z, R, E, Q → beceriler. Çok bekleyen tuş atılır.

## Otomatik hedef
Genel → 'Takılınca TAB'.
Hedefin canı 'Takılma sn' (varsayılan 4) boyunca azalmazsa bir kez TAB basılır.
Oyuncu seçilirse ('Oyunculara saldırma' açıksa) TAB ile geçilir.
Hedef paneli hiç okunamıyorsa 'körlemesine' kip: Z'den sonra beceriler yine kullanılır.

## Portal modu
Genel → Portal: Açık / Kapalı / Oto.
Açık: portallara saldırılır. Kapalı: portal seçilince Z R TAB TAB Z R TAB TAB serisiyle atlanır.
Oto: portala saldırılır; portalın canı 30 sn'de %10 düşmezse portal saldırısı 5 dk kapanır, sonra kendiliğinden açılır.
Atlama serisinden sonra Z/R kısa süre çift basılmasın diye bekletilir.

## En uzak hedef
Genel → 'En uzak hedef (m)'. 0 = sınırsız.
Seçilen hedef bu mesafeden uzaksa ve henüz vurulmamışsa (can %99+) TAB ile geçilir;
bu sırada R basılmaz (ASİSTAN uzağa yürümesin) ve Q ile atılmaz. Sürüklenmeyi azaltır.
Mesafe hedef panelindeki 'xx m' yazısından okunur; okunamazsa kural uygulanmaz.
Alan sınırı açıksa ve karakter sınırın %75'ini geçtiyse bu değer geçici olarak 15 m'ye iner (dışarı sürüklenmeyi azaltır).
Öneri: 15-25 m.

## Alan sınırı — kurulum
Karakteri belirli bir alanda tutar. Bir kez öğretmek gerekir:
1) Oyunda alanın ORTASINDA durup F12'ye basın (ya da Ayarlar → Sürekli Tuşlar ve Alan → 'Merkezi öğret').
2) 1 sn kıpırdamadan bekleyin: mini harita kaydedilir.
3) M ile haritayı açın, haritada KENDİ KONUMUNUZA SAĞ tıklayın: haritanın o bölgesi kaydedilir.
4) Sol altta çıkan 'OTOMATİK KOŞ' düğmesine tıklayın: düğmenin yeri kaydedilir.
5) Haritayı kapatın. Genel → Özellikler → 'Alan sınırı'nı açın.
Her adımda Genel'daki mesaj satırı bir sonrakini söyler. Başka bir alana geçince yeniden öğretin.
Önemli: haritayı her açtığınızda yakınlaştırma aynı kalsın (±%25 tolere edilir).
Mini harita ve dünya haritası 'kuzey yukarıda' olmalı.

## Alan sınırı — nasıl çalışır
Araç her 0,5 sn'de mini haritayı merkezdeki görüntüyle karşılaştırır ve uzaklığı ölçer
(%100 = mini haritanın yarı genişliği). Karakter kartında 'merkezden %23 / sınır %45' görünür.
Sınır 2 sn aşılınca:
 • Vurulan hedef varsa önce o bitirilir (en çok 20 sn).
 • Tüm tuşlar durur; M açılır, haritada merkez bulunur, sağ tık + OTOMATİK KOŞ; 2 sn sonra M ile harita kapanır,
   5 sn saldırmadan koşulur.
 • Araç hemen saldırıya döner. Hâlâ dışarıdaysa 20 sn sonra yeniden döner.
Binek: 1-5 beceri simgelerinin hepsi gri / pasifse — her koşulda — renk dönene kadar 1,5 sn arayla H'ye basılır.
Siz haritayı elle açarsanız mini harita görünmez; dönüş yalnız zaten sınıra yakınsanız başlar.
Yarıçap: Ayarlar'da 'Yarıçap (mini haritanın %'si)', varsayılan 50. 80'e kadar güvenilir; 100 üstü önerilmez.

## Atılma (Q)
Ayarlar → Sürekli Tuşlar ve Alan → Uzak hedefe atılma.
Hedef iki ardışık okumada 'Hedef şu m'den uzaksa' değerinden uzaksa Q basılır (en sık 'her kaç sn'de bir).
Hedef arkanızdaysa ya da 'En uzak hedef' sınırını aşıyorsa atılmaz.

## Durdurma kuralları
Ölünce durdur (Genel): HP sayısı '0/maks' VE renkli bar boş, 5 sn kesintisiz sürerse araç durur.
Köy algılanınca (Ayarlar ya da paneldeki 'Köy' düğmesi): Kapalı / Durdur / Kayıtlı yere dön. Önce köyün 2-3 farklı
yerinde 'Burası köy (öğret)' deyin; mini harita köye benzerse köyde sayılır.
'Kayıtlı yere dön': haritadan alan merkezine OTOMATİK KOŞ başlatılır; yaratıklar saldırıp HP düşünce (varıldı) ya da
en çok 20 sn sonra saldırıya geçilir, binekteyse H ile inilir. Alan merkezi öğretilmemişse araç durur.

## Gözlem modu
Genel → 'Gözlem (yalnız izle)'. Araç HİÇBİR tuşa basmaz; oyunun kendi oto avını izler:
hangi beceri ne zaman kullanıldı, bekleme süreleri, iksir kullanımı. Sonuçlar Öğrenilenler sekmesinde
ve claude_ozet.md raporunda görünür; ayarlarınıza yazılmaz.

## Oyun üstü panel ve kısayollar
Oyun üstü panel: oyun öndeyken köşede durum özeti (Genel'dan açılıp kapanır; sürükleyerek taşıyın).
Kısayollar (oyun öndeyken): F8 başlat/durdur (sesli) · F7 rotasyon aç/kapat · F9 elle kalibrasyon · F10 aracı kapat ·
Ctrl+F10 yeniden başlat (güncellemeyi yükler) ·
F12 alan merkezini öğret (yeniden basınca iptal; Ayarlar'dan değiştirilebilir).

## Verimlilik
Verimlilik sekmesi → 'Hesapla'.
Oturumlar: her oturumun aktif süresi, seviyesi, saatlik öldürme, TP %, HP/MP pot ve en çok öldürülen yaratıklar.
En yüksek TP hızlı oturum üstte özetlenir. TP %/sa yalnız aynı seviyedeki oturumlar arasında karşılaştırılmalı
(seviye arttıkça aynı av daha az % verir).
Yaratıklar: OCR'ın farklı okuduğu aynı adlar benzerliğe göre birleştirilir; dövüş, öldürme, öldürme süresi, alınan hasar.

## Ad Sözlüğü (yaratık adı okuma)
Yaratık adları hedef panelindeki SARI ad yazısından okunur: yalnız ad kırpılır (seviye, mesafe
kutuları ve simgeler dışarıda kalır), Latin alfabesi (Türkçe dahil) PP-OCRv5 modeliyle okunur, ardından ad sözlüğü aynı
yaratığın farklı okunuşlarını (Engerek Okcu / Enger ek Okçu) tek ada bağlar.
Küçük yazı yüzünden bazı Türkçe harfler eksik okunabilir: Ad Sözlüğü sekmesinde satırı seçip 'Seçili adı düzelt' ile
bir kez doğru yazın (Kılıççı); o yaratığın bütün okunuşları artık bu adla kaydedilir.
Model dosyaları exe_yap.bat ile 'modeller' klasörüne indirilir; yoksa aynı yol mevcut modelle çalışır.
Sözlük araç klasöründe ad_sozlugu.json dosyasında tutulur.

## Bağlantı koparsa
Genel → 'Kopunca yeniden bağlan' (varsayılan açık). Araç çalışırken oyun giriş ekranına düşerse:
Tekrar hoş geldin → OYUNA GİR · Sunucu seçimi → BAĞLAN · Karakter seç → OYUNA GİR · yükleme beklenir.
HP yeniden okununca oyuna girilmiş sayılır (iki bip). Alan sınırı açıksa önce merkeze koşulur, sonra kaldığı yerden devam.
Şifre yazılmaz: oyunun 'Beni hatırla' ile kaydettiği hesap kullanılır. 20 denemede giremezse araç durur.
Araç durdurulmuşsa (F8) ya da oyun önde değilse giriş ekranlarında hiçbir şeye tıklamaz.

## Arka planda çalışma ve güncelleme
Oyun arka plandayken: araç oyun penceresinin kendi görüntüsünü okur (üstünde başka pencere olsa da) ve tuşları odağı çalmadan
oyun penceresine iletir; siz başka programda çalışmaya devam edebilirsiniz. Oyunu simge durumuna küçültmeyin: küçültülen oyun
çizilmez ve okunamaz. Fare gereken nadir işlerde (yeniden bağlanma, alana dönüş tıklaması) oyun bir an öne alınır, sonra önceki
pencere ve imleç geri gelir. Ayarlar → Genel → 'Arka planda çalış' ile kapatılabilir. Genel sayfasında 'Oyun arka planda,
pencereden okunuyor' yazısı bu modu gösterir.

## Paket okuyan destek
Npcap kuruluysa araç oyunun şifresiz UDP trafiğini YALNIZ DİNLER (paket göndermez, değiştirmez, belleğe dokunmaz).
Genel → 'Ağ destek' kartı: gecikme (ms), paket kaybı, paket/sn, harita adı ve son sunucu mesajı. Sunucudan 5 sn veri
gelmezse 'bağlantı kopmuş olabilir' uyarısı çıkar. Geliştirme için trafik kayitlar/ag klasörüne yazılır (en çok 200 MB, eskiler
silinir; bilgisayardan dışarı gönderilmez). Ayarlar → Ağ destek ile ikisi de kapatılabilir. Npcap yoksa bot ekrandan okumaya devam eder.

Pencereyi simge durumuna küçültünce araç bildirim alanına (saat yanındaki simgeler) gizlenir ve çalışmaya devam eder.
Simge rengi: yeşil çalışıyor · gri durdu · sarı gözlem · mavi merkeze dönüyor. Üzerine gelince HP ve öldürme sayısı görünür.
Simgeye çift tık: pencereyi göster. Sağ tık: Başlat/Durdur, Yeniden başlat, Çık.
Ayarlar → Genel: 'Açılışta gizli başla' ile araç hiç pencere açmadan başlar.
Sesli bildirimler: başlatıldı / durduruldu, rotasyon, alan dönüşü, bağlantı koptu / yeniden bağlanıldı, güncelleme bulundu /
indirildi / tamamlandı, portal, binek ve durma sebepleri Türkçe söylenir. Sesler uygulamanın içine gömülüdür; Windows ses paketi
ya da internet gerekmez. Ayarlar → Genel → 'Sesi dene' ile kontrol edin.
Güncelleme: MiSABoT 5 dk'da bir GitHub'daki son sürüme bakar (anahtar gerekmez). Yeniyse exe'yi indirir, sha256 ile doğrular,
dövüş ve alan dönüşü bitince kendini değiştirir, yeniden açılır ve kaldığı durumla (çalışıyor/durdu, gizli/açık) devam eder.
Yeni sürüm açılamazsa bekçi eskisine geri döner. Ayarlar → Güncelleme → Otomatik kapalıysa bu sürümde kalır.
Ayarlar, veritabanı ve öğretilen görüntüler olduğu gibi kalır. İki bip = güncelleme yüklendi.

## Telefondan kontrol
Eski Android uygulamasının yerini ntfy aldı. Telefona ücretsiz 'ntfy' uygulamasını kurun, Telefon sekmesindeki konu adına abone olun.
Bildirimler: başladı/durdu, ölüm, köy, kopma, yeniden bağlanma, güncelleme. Bildirimdeki düğmelerle Başlat/Durdur/Ekran/Durum.
Komut göndermek için Telefon sekmesindeki 'komut konusu'na mesaj yazın: baslat, dur, durum, istat, ekran, merkez, yeniden,
ac/kapat <hp_pot|mp_pot|rot|buff_aktif|oto|alan|baglan|olunce_durdur|gozlem_modu|oyun_yard>, portal kapali|acik|oto,
koymod kapali|durdur|don, oyuny kapali|oto|acik, beceri ogren, beceri profil kendi|otomatik, guncelleme acik|kapali|kontrol, rapor.
Konu adı rastgeledir; bilen herkes komut gönderebilir, kimseyle paylaşmayın. 'Yeni konu' ile değiştirilebilir.

## Gemini (isteğe bağlı)
Telefon sekmesinde Gemini API anahtarı girilirse (yalnız bu bilgisayarda saklanır, raporlara yazılmaz) ekranı yorumlatmak için kullanılır: Araçlar → 'Gemini'ye sor' ya da telefondan 'sor <soru>' komutu, oyun ekranını ve botun
durumunu gönderip ne olduğunu, neden takıldığını sorar. Anahtarı kimseyle, sohbette de paylaşmayın.

## Sorun giderme
• 'Oyun penceresi bulunamadı': Ayarlar → Oyun pencere başlığı 'Misa Online' olmalı.
• HP/MP yanlış: Araçlar → 'Barları yeniden bul'; olmazsa 'Elle kalibre (F9)'.
• Seviye yanlış okunuyorsa: Ayarlar → Karakter seviyesi alanına gerçek seviyeyi yazın.
• Hedef okunamıyor: teşhis satırındaki 'hedef okuma' oranına bakın; 'Teşhis kaydet' ile örnek kaydedin.
• Tuşlar basılmıyor: sohbet açık kalmış olabilir (Enter/Esc), ya da gözlem modu açık.
• Alan: 'haritada merkez bulunamadı' → harita yakınlaştırmasını öğretimdeki gibi yapın ya da merkezi yeniden öğretin.
Tüm veriler araç klasöründe: misabot.db, misabot_ozet.md, misabot_rapor.json, hatalar.txt, gunluk.txt. 'Rapor paketi' hepsini Masaüstüne zip'ler.
