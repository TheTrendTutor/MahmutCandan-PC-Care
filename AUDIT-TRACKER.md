# Denetim takibi (v1.5 → v1.6)

ChatGPT'nin v1.5 için bildirdiği bulgular kaynak kodda tek tek doğrulandı. Satır numaraları v1.5 dosyasına göredir.

| # | Bulgu | Doğrulama | v1.6 durumu | Kanıt |
|---|---|---|---|---|
| 1 | Otomatik güncelleme güvensiz (889–910, 1257+) | Doğru: imzasız dosya indirilip yönetici olarak çalışan programın üzerine yazılıyordu | Kendini değiştirme kaldırıldı, yalnızca bildirim | Test 9 |
| 2 | Temizlik tüm kullanıcı profillerini kapsıyor (462–550) | Doğru | Yalnızca o anki kullanıcı | Kod |
| 3 | Junction/symlink güvenliği yok | Doğru: `Remove-Item -Recurse` kullanılıyordu | Kendi güvenli silici + izin listesi | Test 5 (7 kontrol) |
| 4 | WU/BITS servis durumu korunmuyor, aktif güncellemede önbellek siliniyor | Doğru | Önceki durum geri yüklenir, meşgulse atlanır | Kod |
| 5 | Defender sonucu okunamayınca "temiz" deniyor (352–375) | Doğru | "Doğrulanamadı" denir, kaldırma yeniden sorgulanır | Kod |
| 6 | Sağlık puanında bilinmeyen veri ayrılmıyor (775+) | Doğru | "Bilinmiyor" satırları + kapsam | Test 8 |
| 7 | Ağ komutlarının çıkış kodu kontrol edilmiyor (848–855) | Doğru | Her komut ayrı raporlanır | Kod |
| 8 | Başarısız/durdurulmuş görev "tamamlandı" görünüyor (1097–1103) | Doğru | Sonuç sınıflandırması | Test 7 (6 kontrol) |
| 9 | Çökme dökümleri ve WER varsayılan temizlikte | Kısmen doğru: son 30 gün korunuyordu, WER siliniyordu | Tümü varsayılan dışı | Kod |
| 10 | Restore point başarısızlığı bildirilmiyor | Kısmen doğru: `[?]` satırı vardı ama zincir sessiz devam ediyordu | `[!!]` uyarı + sonuç etiketi | Kod |
| 11 | Toplu güncellemede seçilebilir liste yok | Doğru | Seçim penceresi | Test 6 (5 kontrol) |
| 12 | Uyumsuz işlemler aynı anda çalışabiliyor | Kısmen: kuyruk zaten tek tek çalıştırıyordu; iki kopya açılabiliyordu | Tek kopya kilidi | Kod |
| 13 | Yarım kalan işlem için kurtarma yok | Doğru | Durum dosyası + açılış uyarısı + disk günlüğü | Kod |

"Kod" yazan satırlar yazıldı ama gerçek sistemde uçtan uca denenmedi; bkz. TEST-REPORT.md.
