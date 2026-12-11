# Test raporu — v1.6

## Gerçekten çalıştırılan testler
- **Ortam:** GitHub Actions, Windows Server 2025 (10.0.26100), Windows PowerShell 5.1, İngilizce, yönetici.
- **Tarih:** 2026-12-11
- **Sonuç:** 40 geçti, 0 kaldı. Ham çıktı: `TEST-RESULTS.txt` (CI her çalıştığında yeniler).
- **Çalıştırma:** `powershell -NoProfile -ExecutionPolicy Bypass -File tests\run-tests.ps1`

| Grup | Ne doğrulandı |
|---|---|
| Sözdizimi | Dosya 0 hatayla ayrıştırılıyor, CRLF, başlatıcı başlığı |
| Arayüz | Tüm pencere ve 24 düğme hatasız kuruluyor (pencere gösterilmeden) |
| Dil | TR ve EN aynı 239 anahtara sahip, kodda kullanılan her anahtar var |
| Özellik envanteri | 24 düğmenin hepsi yerinde, katalogda 30+ program |
| Güvenli silici | İzin listesi dışı reddediliyor, junction hedefi silinmiyor, junction kök reddediliyor |
| winget ayrıştırıcı | Gerçek çıktı, Türkçe başlık, `< sürüm`, msstore kimliği, kesik kimlik |
| Sonuç sınıflandırma | Başarısız/durdurulmuş/uyarılı/temiz |
| Salt okunur görevler | Sistem bilgisi, sağlık puanı, çökme teşhisi, disk, iz kontrolü, tehdit geçmişi, yeniden başlatma, winget listesi |

## CI'ın bulduğu hatalar (düzeltildi)
1. Çökme teşhisi, olay günlüğü sorgusu "The parameter is incorrect" verince tümüyle çöküyordu.
2. winget ayrıştırıcısının dönüş biçimi hatalıydı.

## Test EDİLMEYENLER
Bunlar yazıldı ama gerçek sistemde uçtan uca çalıştırılmadı:
- Gerçek profilde temizlik, Windows Update önbelleği, geri dönüşüm kutusu
- Defender taraması ve tehdit kaldırma
- winget ile gerçek güncelleme ve program kurma, seçim penceresi
- Windows Update kurulumu, Store/Office güncellemesi
- Ağ sıfırlama, sürücü yedeği, DISM/SFC, geri yükleme noktası
- Fare ve klavye ile arayüz kullanımı, pencerelerin görünümü
- Türkçe Windows, Windows 10, Windows 11 istemci sürümü, yüksek DPI
- Yönetici izni reddi, internet kesintisi, başka antivirüs kurulu senaryoları
