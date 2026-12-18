# Devir notu (yeni MiSABoT)

> Tam devir teslim: belgeler/DEVIR_TESLIM.md (önce onu okuyun).

Sonraki Claude oturumu için. Başka bir oturum da bu depoya yazabilir: yazmadan önce `git pull`, küçük commit.

## Kurallar (Erdem)
- Türkçe, kısa; token tasarrufu; subagent yok.
- Eski depo lViRTuSl/MisaYardimci, çalışan eski bot, güncelleme sistemi ve Android uygulaması: **yalnız okunur**, hiçbir yazma/push/release yok.
- Oyun belleği okuma / şifre anahtarı çıkarma / paket gönderme yok (kullanıcı istedi, reddedildi).

## Durum (2026-12-18)
- `belgeler/TASARIM.md`: plan ve eski bottan dersler.
- `arac/MisaKayit`: bottan bağımsız pasif ağ kaydı aracı (C# .NET 8, tek exe, P/Invoke ile Npcap `wpcap.dll`, SharpPcap yok).
  - Oyun süreçleri: adı `misa` ile başlayan (misabot/misayardimci/misakayit hariç) + başlığında "Misa Online" geçen pencerenin süreci.
  - Bağlantılar `GetExtendedTcpTable/UdpTable` ile PID'den; tüm IPv4 bağdaştırıcılar dinlenir, paketler 1,5 sn bekletilip yalnız oyun bağlantılarına ait olanlar yazılır (yeni bağlantının ilk paketleri kaybolmasın diye).
  - Çıktı `kayitlar/<tarih>/`: `oyun.pcap` (LINKTYPE_RAW, IP'den başlar), `etiketler.csv`, `baglantilar.txt`, `rapor.txt`; hepsi Masaüstüne zip. Kullanıcı zip'i sohbete sürükler (yükleme için token gerekmesin diye).
  - v0.2: etiket gerekmez (isteğe bağlı Ctrl+Alt+1..9 kaldı). Saniyede 1 oyun karesi `kareler/<unix_ms>.jpg` (960 px, yalnız oyun penceresi öndeyken, iç alan); paketlerde 0-7 bit kaymalı Unreal adları (`Msg_`, `PL_`, `IA_`…) canlı yazılır, `olaylar.csv`. 10 dk sonra kendiliğinden biter, Enter istemez. Trim kapalı (System.Drawing).
  - Ön analiz `Analiz.cs`: yön başına entropi, yazdırılabilir oran, uzunluk alanı tespiti, ilk bayt/boyut dağılımı, okunabilir metinler, misatest araması, etiket pencerelerinde aday boyut imzaları.
- Derleme: `.github/workflows/kayit.yml` (windows-latest, `dotnet publish`), main'e her itmede csproj `<Version>` için `kayit-vX` release yoksa açar (etiket itme proxy'de kapalı).

## Ekran okuyan bot (MiSABoT/, 18 Ara 2026)
- Eski botun tüm özellikleri taşındı; eşleme `belgeler/OZELLIKLER.md`.
- Yapı: `Cekirdek/` (ayar, OCR, okuma, karar, veritabanı, güncelleme, ntfy, Gemini), `Motor/` (partial `Motor`: av, beceri, dönüş, oyun yardımcısı, alan, rapor, komut), `Windows/` (P/Invoke, klavye kancası), `Arayuz/` (WinForms).
- İşletim sistemine her temas `IPlatform` (`P.I`) üzerinden; testler sahte platformla çalışabilir.
- Linux'ta derlenir (WindowsDesktop ref paketi HintPath), çalıştırma yalnız Windows. Testler: `dotnet test testler/MiSABoT.Testler`.
- `.github/workflows/bot.yml`: test → net48 tek exe → önizleme → csproj `<Version>` için `vX` release yoksa açar (MiSABoT.exe + .sha256). Yeni sürüm için Version'u artır.
- Güncelleme yalnız `^v\d+\.\d+\.\d+$` etiketlerine bakar (kayit-v* karışmaz).
- Gerçek oyunda henüz denenmedi; ilk geri bildirimle şablon/oran ayarı gerekebilir.

## v2.1 yapısı (18 Ara 2026)
- Hedef `net48;net8.0-windows`; yayın net48 (Windows 10/11'de hazır .NET 4.8). Costura yönetilen DLL'leri gömer, onnxruntime.dll gzip gömülü (açılıp LoadLibrary), OCR modeli ilk açılışta iner, sesler ADPCM, SQLite = winsqlite3. Exe ~7 MB (eski bot 115 MB). net48 eksikleri `Cekirdek/Uyum.cs` + Polyfill.
- Arka plan: oyun önde değilken `PrintWindow(PW_RENDERFULLCONTENT)` ile pencereden okur (boş/donmuş kare denetimi), tuşları `PostMessage WM_KEYDOWN/UP` ile pencereye yollar; tıklama gerekirse oyunu kısa süre öne alıp geri bırakır. `D.Onde`, `D.ArkaOkuma`, `D.Oyunda`. Ayar: `ArkaPlan`. Gerçek oyunda PostMessage'ın tutup tutmadığı Erdem'in denemesiyle doğrulanacak.
- Ağ destek (`Ag/AgDestek.cs`): Npcap varsa UDP 10803'ü yalnız dinler (gönderme/değiştirme yok, Npcap otomatik kurulmaz). UE başlığından gecikme/kayıp, kaydırılmış `PL_*`/`Msg_*` adlarından harita ve sunucu mesajı; 5 sn trafik yoksa kopuk uyarısı. İsteğe bağlı `kayitlar/ag/*.pcap` (200 MB tavan).
- Arayüz: `Arayuz/Tema.cs` (kart, anahtar, seçici, yan menü `Gezgin`). Ekran ölçeği: `Tema.Olcek` (açılışta DPI/96), `Tema.Olcekle(form)` sabit ölçüleri büyütür, çizimler `Tema.S()`; yazıları Windows büyütür.
- Önizleme: `MiSABoT.exe --onizleme <klasör> [ölçek]` her sayfayı 1240x840 ve 1000x680'de çizer, `rapor.txt`'ye KESİK/KISA/TAŞMA/ÇAKIŞMA yazar. CI 1/1.25/1.5 ölçekte çalıştırıp `onizleme` dalına koyar (artifact indirme vekil sunucuda engelli; dal git API ile okunur).
- Testler: birim + `SahteEkranTesti` (sahte 1280x720 ekran, gerçek motor döngüleri: bar bulma, HP potu önde/arka planda, arka plan kapalıyken tuş yok, sürekli tuş aralığı). `Motor.Baslat(sec)` döngü seçer.

## Veri arşivi (v2.2.0, 18 Ara 2026)
- `Ag/Arsiv.cs`. Ayar `AgKayit` (Veri arşivi, varsayılan açık) + `ArsivMB` (2048). Açıkken `AgDestek` süzgeci `ip and (udp or tcp)`, snaplen 65535; her paket `Arsiv.Ekle`ye gider. Başka süreçlerin bilinen portları yakalamada kopyalanmadan elenir (`Baglantilar.Ele`).
- Oyun bağlantıları PID'den (`D.Hwnd` + adı `misa*` süreçler) `GetExtendedTcp/UdpTable` ile saniyede bir; paketler 1,5 sn bekletilip eşlenir. Yazma ayrı düşük öncelikli iş parçacığında; kuyruk 100k'yı aşarsa düşer (`Arsiv.Dusen`).
- Çıktı `kayitlar/arsiv/<oturum>/parca_NNNN.pcapng.gz` (LINKTYPE_RAW, epb_flags 1 gelen/2 giden, paket yorumu `durum sınıf ayrıntı`), `akislar.csv` (SNI dahil), `oturum.json`. Oturum: 5 dk sessizlikte biter; parça 5 dk ya da 64 MB. Sınır aşılınca en eski parçalar silinir.
- Durumlar: cozuldu (ue-onay, tcp-kontrol, http), kismen (ue-ad: kaymalı PL_/Msg_/IA_/W_/BP_/Misa adları), bilinmeyen (ue-iris = çözülecek yük, udp, tcp, parca), sifreli (tls, tls-merhaba sni=, *-sifreli entropi>7.2).
- Dışa aktarma: Araçlar → "Arşivi aktar" (son 24 saat, Masaüstüne zip: trafik.pcap klasik + etiketler.csv + akislar.csv + ozet.txt; `arac/analiz/ue_paket.py trafik.pcap` doğrudan çalışır). Komut: `MiSABoT.exe --arsiv-ayikla <hedef> [saat|0] [durum,..|hepsi] [sınıf,..]`, ör. `--arsiv-ayikla C:\x 0 bilinmeyen ue-iris`.
- Testler `ArsivTestleri` (sınıflandırma, yön, yaz/oku/ayıkla, oturum/parça bölme, boyut sınırı). pcapng scapy ile doğrulandı.

## Sıradaki
- Erdem'in ilk deneme geri bildirimi; sonra Iris çözücüsü ve arka planda toplanan kayıtlar.

## İlk kayıt sonucu (2026-12-18, 194 sn, 7 etiket; ham kayıt depoya KONMADI)
- Ana oyun bağlantısı **UDP** (sunucu portu 10803), **şifresiz**: sohbete yazılan `misatest` giden pakette byte hizalı, uzunluk önekli (`08 6d69...`) açıkça göründü.
- Akış **Unreal Engine** bit paketli replikasyon: her paket `0c` ile başlar, ardından bit düzeyinde sıra/onay alanları (bayt1 +4, bayt3 +1 artıyor), sonra `ffffff` geçmiş bitleri. Metinler 1–7 bit kaymalı: `PL_Empire_1_3` (harita), `Msg_NoTarget` (sunucu mesajı), `IA_Combat_TargetNearestEnemy` (girdi eylemi), `W_Invento…`, `MisaCharacterPanel`; istemci donanım bilgisini de yolluyor.
- Aynı sunucuya TCP 7199 TLS (şifreli, `17` başlıklı) + Cloudflare 443 HTTPS bağlantıları da var; bunlar okunmaz.
- Giden 13 baytlık paketler ≈ onay/ping (saniyede ~18). Etiket başına örnek az, boyut imzası çıkmadı.
- Sonraki iş önerisi: UE paket + bunch başlığı çözücüsü (kanal açma/kapama = aktör doğdu/yok oldu → yaratık sayımı/ölümü, harita adı, Msg_* sunucu mesajları, bağlantı sağlığı seq/ack'ten). Özellik (HP vb.) çözmek için NetGUID/sınıf eşlemesi gerekir, sonraki aşama.

## 10 dakikalık kayıt sonucu (18 Ara 2026, 601 sn, oyun + ekran kareleri; ham veri depoda yok)
- UE paket katmanı tamamen çözüldü: `arac/analiz/ue_paket.py` (paketlerin %99,96'sı hatasız). Yapı dosyanın başında.
- Oyun verisinin tamamı tek kanalda (kanal 2) güvenilmez bunch olarak akıyor: Unreal **Iris** replikasyonu. Klasik aktör kanalı açma/kapama yok; yaratık doğma/ölme ancak Iris çözülünce okunur.
- Bağlantı sağlığı okunabiliyor: gecikme ortanca ~111 ms (p90 137), kayıp %0. Kasaba/menü anında trafik ~3 kat düşüyor.
- İstemcinin gönderdiği arayüz adları (W_Inventory, IA_UI_ToggleMap, PL_* …) 5 dakikada bir toplu gidiyor (01:55, 06:55): canlı olay değil, kullanım raporu.
- Erdem kararı (18 Ara): önce ekran okuyan bot yapılacak. Iris çözücüsü sonra, arka planda toplanan kayıtlar ve günlük kota ile ele alınacak.
