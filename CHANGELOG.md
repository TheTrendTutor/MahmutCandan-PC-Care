# Değişiklik günlüğü

## PRO 2.0.0-alpha.3 — 2026-12-11 (dev/v2.0)
- Uygulama ikonu, kurulum ikonu ve menüdeki logo Mahmut Candan'ın kişisel MC logosuyla değiştirildi. Başka değişiklik yok.

## PRO 2.0.0-alpha.2 — 2026-12-11 (dev/v2.0)
Bağımsız denetimin P0/P1 bulguları ve ilk P2 adımı. Hâlâ yalnızca salt okunur.

**Dağıtım**
- .NET gerektirmeyen tek dosya portable EXE ve kurulum paketi (kullanıcı başına kurulum, yönetici izni istemez).
- Çözüm dosyası, kaynak ZIP, SHA-256 dökümü. İmza yok.

**Sağlamlaştırma**
- WMI sorgularına zaman sınırı.
- Eksik değerin nedeni ayrılıyor: Bilinmiyor / Yönetici yetkisi gerekli / Desteklenmiyor.
- Yeterli veri okunamazsa sağlık puanı yerine "Hesaplanamadı".
- Pil: "prize takılı" ile "şarj oluyor" ayrıldı; Windows'un kalan süre tahmini eklendi.
- Ağ hızında VPN ve sanal adaptörler artık iki kez sayılmıyor.
- CSV dışa aktarmada formül enjeksiyonu engellendi.
- Ekran kartı belleği donanım kimliğiyle eşleştiriliyor.
- Güvenlik: Defender kapalı / başka antivirüs / okunamadı ayrımı, kayıtlı antivirüsler, güvenlik duvarı profilleri ayrı, UAC, Uzak Masaüstü, BitLocker.

**Yeni sayfalar (hepsi gerçek veri, salt okunur)**
- Tüm güncellemeler: Windows Update ve WinGet'in sunduğu güncellemeler (yalnızca liste).
- Sürücüler: kurulu sürücüler, imza durumu, sorun bildiren aygıtlar ve hata kodu açıklamaları.
- Programlar, Pil ve enerji, Depolama, Ağ ve internet, Güvenlik.

**Arayüz**
- Kategorili sol menü ve ikonlar, arama kutusu, koyu/açık/sistem teması, TR/EN düğmesi, uygulama ikonu.
- Tablolarda filtre ve CSV; kartlarda filtre ve panoya (maskeli) kopyalama.

## PRO 2.0.0-alpha.1 — 2026-12-11 (dev/v2.0 dalında)
Yeni C#/.NET 10/WPF uygulamasının ilk çalışan sürümü. Yalnızca salt okunur; sistemde hiçbir şeyi değiştirmez.

- Ana ekran: genel sağlık puanı, güvenlik/performans/donanım/kararlılık alt puanları, veri kapsamı, bulgular, bilgisayar kimlik kartı, canlı işlemci/bellek/ağ.
- Bilgisayarım: 11 bölümlük donanım ve sistem envanteri; HTML, JSON, CSV, TXT dışa aktarma; özel bilgileri gizleme.
- Canlı izleme, Windows araçları (22 araç), Hakkında.
- Türkçe ve İngilizce.

## 1.6 — 2026-12-11 (dev/v1.6 dalında, main'e alınmadı)
Güvenlik ve doğruluk sürümü. Yeni özellik yok; mevcut 24 düğmenin hepsi duruyor.

- **Güncelleme:** Program artık kendini indirip değiştirmiyor. Yalnızca yeni sürüm olduğunu bildirir ve resmi sayfayı açmayı sorar. İmzalı güncelleme 2.0 ile gelecek.
- **Temizlik:** Yalnızca o anki kullanıcının profili temizlenir. Junction/symlink izlenmez ve silinmez. Yalnızca izin listesindeki klasörlerde çalışır.
- **Temizlik:** Windows güncelleme kurarken ya da yeniden başlatma beklerken güncelleme önbelleği silinmez. `wuauserv` ve `bits` servisleri önceki durumlarına döner.
- **Temizlik:** Çökme dökümleri ve hata raporları varsayılan olarak korunur. Silmek için ayrı onay kutusu var; son 30 günün dökümleri o zaman da saklanır.
- **Virüs taraması:** Sonuç Defender'dan okunamazsa "temiz" denmez, "doğrulanamadı" denir. Tehdit kaldırma sonucu yeniden sorgulanır.
- **Sağlık puanı:** Okunamayan değerler "bilinmiyor" olarak gösterilir ve puana katılmaz. Veri kapsamı satırı eklendi.
- **İşlem sonucu:** Başarısız ya da durdurulmuş işlem artık "Bitti" görünmez. Uyarı ve sorun içeren işlemler ayrı etiketlenir.
- **Program güncelleme:** Önce liste çıkar, kullanıcı güncellenecekleri seçer. Her paketin sonucu ayrı raporlanır.
- **Ağ onarımı:** Önce mevcut IP/DNS ayarları dosyaya kaydedilir. Her komutun çıkış kodu ayrı gösterilir.
- **Geri yükleme noktası:** Oluşturulamazsa açık uyarı verilir.
- **Çökme teşhisi:** Olay günlüğü sorgusu hata verince teşhisin tamamı çökmüyor (CI'da bulundu).
- **Yeni altyapı:** Tek kopya çalışma, diske işlem günlüğü, yarıda kalan işlem uyarısı, otomatik testler.

## 1.5 — 2026-12-11 (yayınlanmadı)
Her şeyi güncelle, popüler program kurma, sağlık karnesi, büyük dosyalar, internet onarımı, pil raporu, format öncesi yedek.

## 1.4 — 2026-12-11 (yayınlanmadı)
Çökme teşhisi, winget ve Windows Update düğmeleri.

## 1.3 — 2026-10-27
main dalındaki yayınlanmış sürüm.
