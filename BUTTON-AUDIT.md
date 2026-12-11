# Düğme ve menü denetimi — PRO 2.0.0-alpha.4

**Yöntem.** Program `--uitest` kipinde gerçek penceresini açar, 12 sayfayı sırayla gezer ve her düğmeye, ekran okuyucuların ve arayüz test araçlarının kullandığı UI Automation "Invoke" yoluyla basar. Her basıştan sonra gözlenebilir bir sonuç arar: dosya yazıldı mı (boyut > 0), araç başlatma isteği geldi mi, pano dolduruldu mu, sayfa yeniden yüklendi mi, sayfa değişti mi, ekran metni değişti mi. Sonuç yoksa ya da istisna olursa test kırmızıdır.

**Bu test ne değildir.** Fiziksel fare değildir: imleç konumu, üzerine gelme, sürükleme, Tab ile gezinme denenmez. Dosya kaydetme penceresi, onay penceresi, pano ve araç başlatma test sırasında yerine konan sahte uçlarla karşılanır; yani 22 Windows aracının gerçekten açıldığı değil, doğru aracın istendiği doğrulanır.

**Sonuç (CI, iki işletim sistemi):** Windows Server 2025 ve Windows Server 2022'de 48 basış, 0 hata. Ham çıktı: `pro/uitest/UITEST.txt`, `pro/ci-2022/UITEST.txt`.

| Sayfa | Öğe | Beklenen | Otomatik basış | Gerçek fare/klavye |
|---|---|---|---|---|
| Ana ekran | Akıllı analiz | Analiz yeniden çalışır | DOĞRULANDI | Test bekliyor |
| Ana ekran | Bilgisayarım | Sayfaya gider | DOĞRULANDI | Test bekliyor |
| Bilgisayarım | Hassas bilgileri gizle (kutu) | Açılıp kapanır, sayfa bozulmaz | DOĞRULANDI | Test bekliyor |
| Bilgisayarım | Dışa aktar HTML / JSON / CSV / TXT | Dosya yazılır | DOĞRULANDI (4 dosya, 2–11 KB) | Kaydetme penceresi: test bekliyor |
| Tüm güncellemeler | Tara | Onay sorar, tarar | DOĞRULANDI (onay 1 kez; 31 satır) | Test bekliyor |
| Tüm güncellemeler, Sürücüler, Programlar | CSV kaydet | Dosya yazılır | DOĞRULANDI | Test bekliyor |
| Sürücüler, Programlar | Yenile | Liste yeniden okunur | DOĞRULANDI (58 / 59 satır) | Test bekliyor |
| Pil, Depolama, Ağ, Güvenlik | Yenile | Bölümler yeniden okunur | DOĞRULANDI | Test bekliyor |
| Pil, Depolama, Ağ, Güvenlik | Kopyala | Pano dolar | DOĞRULANDI (sahte pano) | Gerçek pano: test bekliyor |
| Windows araçları | Aç × 22 | Doğru araç istenir | DOĞRULANDI (22/22 istek) | Araçların gerçekten açılması: test bekliyor |
| Üst çubuk | TR/EN | Dil değişir | DOĞRULANDI | Test bekliyor |
| Üst çubuk | Tema | Koyu → Açık → Sistem → Koyu | DOĞRULANDI | Test bekliyor |
| Üst çubuk | Arama | Menü süzülür, temizlenince geri gelir | DOĞRULANDI (12 → 2 → 0 → 12) | Enter/Esc: test bekliyor |
| Sol menü | 12 sayfa | Her sayfa açılır ve verisi yüklenir | DOĞRULANDI (3 koşu, 36 görüntü) | Test bekliyor |
| Tüm sayfalar | Klavye erişimi | Her düğme odaklanabilir ve adlandırılmış | DOĞRULANDI (42 düğme, durağan kontrol) | Tab sırası: denenmedi |

Canlı izleme ve Hakkında sayfalarında düğme yoktur. Yapmadığı işi yapıyormuş gibi görünen düğme yoktur: kurma, güncelleme, kaldırma, onarma düğmeleri bu sürümde hiç gösterilmez.
