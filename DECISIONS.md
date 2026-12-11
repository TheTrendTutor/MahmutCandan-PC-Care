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

## K5 — Test kipleri uygulamanın içinde (alpha.4)
Düğme ve dayanıklılık testleri ayrı bir araçla değil, uygulamanın kendi `--uitest` / `--stress` kipleriyle yapılır. Neden: CI'da gerçek pencere açılabiliyor ama dış otomasyon araçları kaydetme pencerelerinde takılır ve 22 Windows aracını gerçekten açardı. Bedeli: fiziksel fare ve Tab sırası denenmez; belgelerde açıkça yazılıdır. Dış otomasyon (FlaUI) Beta öncesi eklenecek.

## K6 — İmzalama (alpha.4)
CI'da PFX dosyasıyla imzalama adımı var ve yalnızca depo sırrı tanımlıysa çalışır. Certum'un bulut sertifikası (SimplySign) PFX olarak dışa aktarılamaz; imzalama Mahmut'un bilgisayarında SimplySign oturumu açıkken `signtool` ile yapılmak zorunda kalabilir. Sertifika gelene kadar her paket "imzasız geliştirme sürümü" olarak etiketlenir.

## K7 — Bekleyen yeniden başlatma göstergeleri (alpha.4)
`PendingFileRenameOperations` kullanılmaz: sıradan program güncellemeleri bu değeri doldurur ve sonuç neredeyse her zaman "gerekli" olurdu. Kullanılanlar: bileşen bakımı, Windows Update ve `UpdateExeVolatile`.

## K8 — Kritik bulgu sınırı (alpha.4)
Kritik bulgu varken genel sağlık puanı en fazla 64'tür. Neden: güvenlik duvarı kapalı bir bilgisayar, diğer her şey kusursuz diye "92" göstermemeli.

## K9 — Analiz ayrı süreçte (alpha.5)
Takılan bir WMI/COM çağrısı süreç içinden durdurulamaz; iş parçacığı öldürmek .NET'te yoktur ve güvenli değildir. Tek gerçek çözüm süreci sonlandırmaktır. Bu yüzden analiz, aynı EXE'nin `--worker` kipinde çalışır; sonuç JSON dosyasıyla döner. Bedeli: analiz başına ~1–3 sn süreç başlatma. Çalışan süreç başlatılamazsa eski yol (süreç içi) kullanılır ve bu durum `AppState.Isolated` ile işaretlenir.

## K10 — WinGet: şimdilik komut satırı, hedef COM API (alpha.5)
Araştırma: WinGet'in yapılandırılmış arayüzü `Microsoft.Management.Deployment` COM API'sidir (paket kataloğu, kurulu sürüm, kapsam, ilerleme olayları verir; yerelleştirilmiş metin yok). Paketlenmemiş uygulamadan ve yükseltilmiş süreçten kullanımı ayrı etkinleştirme kimlikleri ve ek bir yerel bileşen gerektirir; derleyicisiz ortamda körlemesine eklemek riskliydi.
Alpha.5'te: kurulum sonucu **çıkış koduyla** (dil bağımsız), kurulu sürüm `winget list --id --exact` çıktısında kimlikten sonraki sütunla (başlık okunmaz, dil bağımsız), ilerleme aşaması çıktıdaki indirme adresiyle belirlenir. Yerelleştirilmiş metne bağlı tek yer güncelleme **listesi** tablosudur (sağdan sütun okuma; Türkçe örnekle testte).
Hedef: Alpha.6–7'de COM API ile liste, kapsam ve gerçek ilerleme.

## K11 — Kayıt: SQLite değil, satır günlüğü (alpha.5)
İşlem geçmişi ekleme-yalnız JSON satırlarıdır; her satır kendi özetini taşır, her yazım diske zorlanır. Neden: yerel kitaplık eklemez, çökme anında en fazla son satır bozulur ve atlanır, insan gözüyle okunur. 6000 satırı geçince son 1500 işlem tutulur. Sorgu ihtiyacı büyürse SQLite'a geçiş kolaydır (tek sınıf).

## K12 — Yardımcı motor ne zaman (alpha.5)
Yalnızca "yükseltilmemiş yönetici" belirtecinde. Standart kullanıcıda yardımcı başka hesapla çalışacağı için kullanıcıya özel kurulumlar yanlış profile giderdi; orada WinGet doğrudan çalışır.

## K13 — v1.6 ve kanallar (alpha.5)
Mahmut'un kararı: v1.6 `main`e alınmaz. Stable/Beta/Alpha/Development ayrımı RELEASE-CHANNELS.md'de. PRO'da otomatik güncelleme, imzalı bildirim + yayıncı doğrulaması + geri dönüş olmadan eklenmez.
