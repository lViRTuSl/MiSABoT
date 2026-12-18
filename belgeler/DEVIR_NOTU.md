# Devir notu (yeni MiSABoT)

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

## Sıradaki
- Kullanıcının zip'i gelince `oyun.pcap` + `etiketler.csv` incelenip TASARIM'daki "Ağdan okuma" kesinleşecek.

## İlk kayıt sonucu (2026-12-18, 194 sn, 7 etiket; ham kayıt depoya KONMADI)
- Ana oyun bağlantısı **UDP** (sunucu portu 10803), **şifresiz**: sohbete yazılan `misatest` giden pakette byte hizalı, uzunluk önekli (`08 6d69...`) açıkça göründü.
- Akış **Unreal Engine** bit paketli replikasyon: her paket `0c` ile başlar, ardından bit düzeyinde sıra/onay alanları (bayt1 +4, bayt3 +1 artıyor), sonra `ffffff` geçmiş bitleri. Metinler 1–7 bit kaymalı: `PL_Empire_1_3` (harita), `Msg_NoTarget` (sunucu mesajı), `IA_Combat_TargetNearestEnemy` (girdi eylemi), `W_Invento…`, `MisaCharacterPanel`; istemci donanım bilgisini de yolluyor.
- Aynı sunucuya TCP 7199 TLS (şifreli, `17` başlıklı) + Cloudflare 443 HTTPS bağlantıları da var; bunlar okunmaz.
- Giden 13 baytlık paketler ≈ onay/ping (saniyede ~18). Etiket başına örnek az, boyut imzası çıkmadı.
- Sonraki iş önerisi: UE paket + bunch başlığı çözücüsü (kanal açma/kapama = aktör doğdu/yok oldu → yaratık sayımı/ölümü, harita adı, Msg_* sunucu mesajları, bağlantı sağlığı seq/ack'ten). Özellik (HP vb.) çözmek için NetGUID/sınıf eşlemesi gerekir, sonraki aşama.
