# Düğme ve menü denetimi — PRO 2.0.0-alpha.2

**Yöntem:** CI, uygulamayı gerçek Windows'ta açar, 12 sayfanın her birine gider, veriyi yükletir ve görüntüsünü alır. "Kod yolu" sütunu, düğmenin çağırdığı işlevin bu yolla çalıştırılıp çalıştırılmadığını söyler. **Hiçbir düğmeye fareyle tıklanmadı**; tıklama testi senin bilgisayarında yapılacak.

| Sayfa | Denetim | Ne yapar | Kod yolu CI'da çalıştı mı | Elle tıklama |
|---|---|---|---|---|
| Üst çubuk | Arama kutusu | Menüyü süzer; Enter ilk eşleşmeyi açar, Esc temizler | Hayır | Bekliyor |
| Üst çubuk | TR/EN | Dili değiştirir, menü ve sayfaları yeniden kurar | Kısmen (`--lang` ile) | Bekliyor |
| Üst çubuk | Tema | Koyu → Açık → Sistem | Kısmen (`--theme` ile) | Bekliyor |
| Sol menü | 12 madde | Sayfayı açar | Evet (12/12) | Bekliyor |
| Ana ekran | Akıllı analiz | Salt okunur analiz | Evet | Bekliyor |
| Ana ekran | Bilgisayarım | Sayfaya gider | Hayır | Bekliyor |
| Bilgisayarım | Dışa aktar HTML/JSON/CSV/TXT | Dosya kaydeder | Üreticiler evet (testler); kaydetme penceresi hayır | Bekliyor |
| Bilgisayarım | Özel bilgileri gizle | Raporu maskeler | Evet (testler) | Bekliyor |
| Tüm güncellemeler | Tara | Windows Update + WinGet listesi | Evet | Bekliyor |
| Sürücüler, Programlar | Yenile | Yeniden tarar | Evet | Bekliyor |
| Tablo sayfaları | Filtre | Satırları süzer | Hayır | Bekliyor |
| Tablo sayfaları | CSV kaydet | Tabloyu kaydeder | Üretici evet; pencere hayır | Bekliyor |
| Enerji, Depolama, Ağ, Güvenlik | Yenile | Yeniden okur | Evet | Bekliyor |
| Enerji, Depolama, Ağ, Güvenlik | Filtre, Kopyala | Süzer / panoya maskeli kopyalar | Hayır | Bekliyor |
| Windows araçları | 22 × Aç | İlgili Windows aracını başlatır | Hayır (liste testleri var) | Bekliyor |

Boş ya da işlevsiz düğme yok. Uygulanmayan modüller menüde yer almaz; Hakkında sayfasında listelenir.
