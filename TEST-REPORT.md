# Test raporu — PRO 2.0.0-alpha.4 (2026-12-11)

Tüm testler GitHub Actions'ın Windows makinelerinde çalıştı. Ham çıktılar `dev/v2.0` dalında, bu dosyanın sonundaki tabloda. Bu belge son kod değişikliğinin koşusunu (commit `4017947`) özetler; ondan sonraki gönderimler yalnızca belge, dayanıklılık testinin bellek ölçütü ve teslimat betiği değişikliğidir, güncel sayılar her zaman ham dosyalardadır.

## Çalıştırılan testler

| Test | Ortam | Sonuç |
|---|---|---|
| Derleme (`dotnet build`, Release) | Windows Server 2025, .NET SDK 11.0.100 | 0 hata, 0 uyarı |
| Birim testleri | Server 2025 | 97 / 97 geçti |
| Birim testleri | Server 2022 | geçti (çıkış kodu 0) |
| Sayfa testi: 12 sayfa gerçek veriyle, 3 koşu (TR koyu tam, EN koyu, TR açık) | Server 2025 | 3/3 koşu, 36/36 görüntü, hata dosyası yok |
| Sayfa testi | Server 2022 | 12/12 |
| Düğme testi (her düğmeye basış) | Server 2025 ve 2022 | 48 basış, 0 hata |
| Dayanıklılık: 100 tema + 100 dil değişimi + 700 sayfa geçişi | Server 2025 | 422 sayfa oluşturuldu, 12 canlı kaldı; dinleyici 2 → 2; istisna yok |
| Taşınabilir EXE (.NET kurulu olmadan çalışan tek dosya) | Server 2025 | çıkış 0, 12 görüntü |
| Kurulum paketi: sessiz kur → kurulu programı çalıştır → kaldır | Server 2025 | 0 / 0 / 0, dosya kaldırıldı |
| Teslimat betiği (BIRLESTIR.bat): birleştirme, bozuk parça, eksik parça | Server 2025 | paketle birlikte her koşuda; `pro/dist/DELIVERY-SCRIPT-TEST.txt` |
| v1.6 BAT testleri | Server 2025, PowerShell 5.1 | 40 / 40 |
| CI kapısı gerçekten durduruyor mu | — | Evet: derlenmeyen bir gönderimde iş kırmızı oldu, paket yayımlanmadı |

Güncelleme taraması CI makinesinde: WinGet başarılı (27 program), Windows Update başarılı (4), toplam 31 satır, 9,8 sn. Server 2022'de WinGet yok; ekranda "Desteklenmiyor", genel durum "Kısmen başarılı".

## Bellek ölçümü hakkında not
İlk koşuda yönetilen bellek `GC.GetTotalMemory` ile ölçüldü ve bir ara değer eksi çıktı; bu ölçüt güvenilmez bulundu ve çöp toplayıcının kendi yığın boyutu + sürecin özel belleği ile değiştirildi. O koşudaki güvenilir kanıtlar: canlı sayfa sayısı (12), dinleyici sayısı (2) ve çalışma kümesi (144 → 172 MB).

## Çalıştırılmayan testler (denetimin Parti 7 listesi)

| İstenen | Durum | Neden |
|---|---|---|
| Windows 10 / Windows 11 istemci sürümü | TEST BEKLİYOR | CI yalnızca Server sürümleri sunuyor. Server 2022 Windows 10 çekirdeğidir ama aynı şey değildir |
| Yönetici olmayan kullanıcı | TEST BEKLİYOR | CI hesabı yöneticidir |
| .NET kurulu olmayan temiz makine | TEST BEKLİYOR | CI makinesinde .NET var; taşınabilir EXE kendi çalışma zamanını taşır ama temiz makinede denenmedi |
| Türkçe Windows | TEST BEKLİYOR | CI en-US |
| Gerçek dizüstü pili, harici ekran kartı, Wi-Fi, All-in-One | TEST BEKLİYOR | Gerçek donanım gerekir; simülasyonla "geçti" denmedi |
| Gerçek fare ve Tab tuşuyla gezinme, ekran okuyucu | TEST BEKLİYOR | Düğme testi süreç içi Invoke'tur |
| Hata senaryoları: WMI askıda, Windows Update hizmeti kapalı, internet yok, disk dolu, WinGet sözleşme reddi, uyku/uyanma, bağdaştırıcı değişimi | EKSİK | Birim testleri karar mantığını kapsar; gerçek arıza enjekte edilmedi |
| Uzun süreli (saatlerce) bellek izlemesi | EKSİK | Dayanıklılık testi yaklaşık yarım dakikadır |
| Yüksek DPI, çoklu ekran, ARM64 | EKSİK | — |
| Kod imzası doğrulaması | ENGELLİ | Sertifika yok |

## Ham çıktılar
| Dosya | İçerik |
|---|---|
| `pro/CI-STATUS.txt` | İşin sonucu, commit, koşu numarası |
| `pro/BUILD-LOG.txt` | Derleme özeti |
| `pro/TEST-RESULTS.txt` | Birim testleri (tek tek) |
| `pro/shots/` | 36 ekran görüntüsü + koşu günlükleri + `SUMMARY.txt` |
| `pro/uitest/UITEST.txt` | Düğme testi, satır satır |
| `pro/uitest/STRESS.txt` | Dayanıklılık testi |
| `pro/dist/RELEASE-BUILD.txt` | Paket kontrolleri, imza durumu, SHA-256 |
| `pro/dist/DELIVERY-SCRIPT-TEST.txt` | Teslimat betiği testi |
| `pro/ci-2022/` | Windows Server 2022 sonuçları |
| `TEST-RESULTS.txt` | Teslimat betiği (BIRLESTIR.bat): birleştirme, bozuk parça, eksik parça | Server 2025 | paketle birlikte her koşuda; `pro/dist/DELIVERY-SCRIPT-TEST.txt` |
| v1.6 BAT testleri |
