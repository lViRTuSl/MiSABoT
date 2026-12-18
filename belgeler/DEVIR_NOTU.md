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
  - Etiketler Ctrl+Alt+1..9 (RegisterHotKey), pencerede rakamlar; 0 bitirir. 6 = sohbete "misatest" yazıldı (bilinen metin testi). Azami 60 dk.
  - Ön analiz `Analiz.cs`: yön başına entropi, yazdırılabilir oran, uzunluk alanı tespiti, ilk bayt/boyut dağılımı, okunabilir metinler, misatest araması, etiket pencerelerinde aday boyut imzaları.
- Derleme: `.github/workflows/kayit.yml` (windows-latest, `dotnet publish`), main'e her itmede csproj `<Version>` için `kayit-vX` release yoksa açar (etiket itme proxy'de kapalı).

## Sıradaki
- Kullanıcının zip'i gelince `oyun.pcap` + `etiketler.csv` incelenip TASARIM'daki "Ağdan okuma" kesinleşecek.
