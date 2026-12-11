# Değişiklik günlüğü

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
