# Teknik kararlar

## K1 — v1.6'da kendini güncelleme kaldırıldı (2026-12-11)
**Karar:** Program yalnızca yeni sürümü bildirir; kod indirip kurmaz.
**Gerekçe:** Güncelleme dosyası imzasızdı ve yönetici yetkisiyle çalışan programın üzerine yazılıyordu. GitHub hesabını ele geçiren biri tüm kullanıcılarda yönetici olarak kod çalıştırabilirdi. `.bat` dosyası Authenticode ile imzalanamaz.
**Bedel:** Kullanıcılar yeni sürümü elle indirir.
**Geri dönüş:** 2.0'da imzalı kurulum paketi ve yayıncı doğrulamalı güncelleme.

## K2 — Testler GitHub Actions üzerinde Windows'ta çalışır (2026-12-11)
**Gerekçe:** Geliştirme ortamında Windows yok. `dev/**` dallarına her gönderimde testler gerçek Windows'ta çalışır ve sonucu `TEST-RESULTS.txt` olarak dala yazar.

## K3 — Geliştirme `dev/` dallarında, `main` yalnızca doğrulanmış sürüm (2026-12-11)
**Gerekçe:** v1.3 kullanıcıları `main` dalından otomatik güncelleniyor. Denenmemiş kod onlara gitmemeli.

## K4 — 2.0 PRO mimarisi (öneri, uygulanmadı)
- **Dil/çatı:** C#, .NET 10 LTS, WPF. Tek dosya, self-contained, x64 ve ARM64.
- **İki süreç:** Normal yetkili arayüz + yalnızca gerektiğinde yükselen yardımcı motor. Aralarında adlandırılmış kanal; yardımcı yalnızca önceden tanımlı, tipli komutları kabul eder. Genel komut çalıştırma yok.
- **Neden WPF:** Olgun, tek dosya dağıtım, ekran okuyucu desteği, Windows 10/11 ikisinde de çalışır. WinUI 3 daha modern görünür ama paketleme ve yükseltilmiş süreçle çalışması daha sorunlu.
- **Elenenler:** Electron/Tauri (web arayüzü için ağır ya da yönetici yardımcı yine ayrı yazılmalı), PowerShell+WinForms (bugünkü yapı; imzalanamaz, arayüz sınırlı).
- **Veri:** Ayarlar ve geçmiş `%ProgramData%` altında JSON/SQLite. Telemetri yok.
- **İmza:** Certum kod imzalama sertifikası ile EXE ve kurulum paketi imzalanır; güncelleme yalnızca aynı yayıncı imzasıyla kabul edilir.
- **Derleme:** GitHub Actions `windows-latest`.
