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
