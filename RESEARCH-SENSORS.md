# Sensör okuma seçenekleri — araştırma (2026-12-11)

Kapsam: sıcaklık, fan devri, güç ve yük **okuma**. Fan kontrolü, voltaj değiştirme, overclock, undervolt ve firmware yazma kapsam dışıdır.
Bu belge bir karar önerisidir; hiçbir sürücü kurulmadı, pakete eklenmedi, Mahmut'un bilgisayarına yüklenmedi.

Kaynak notu: "kaynak" sütunundaki bilgiler bu oturumda okunan sayfalardan; "bilgi" olarak işaretlenenler genel bilgidir ve entegrasyondan önce resmî belgeden doğrulanmalıdır.

## Özet öneri
1. **Önce sürücüsüz katman** (Alpha.8'in ilk adımı): NVIDIA için NVML, AMD için ADLX, Intel ekran kartı için IGCL, disk için Windows depolama API'si, genel için ACPI ısıl bölgeleri ve Windows sayaçları. Yönetici yetkisi ve çekirdek sürücüsü gerekmez; ekran kartı ve disk sıcaklığının çoğunu karşılar.
2. **İşlemci çekirdek sıcaklığı ve anakart fan devri** sürücüsüz okunamaz. Bunun için tek ciddi aday PawnIO'dur; yalnızca **isteğe bağlı, ayrı kurulan gelişmiş sensör modülü** olarak ve aşağıdaki koşullar doğrulanırsa.
3. WinRing0 hiçbir koşulda kullanılmaz.

## Karşılaştırma

| Seçenek | Ne okur | Sürücü | Yönetici | Lisans | Dağıtım | Not |
|---|---|---|---|---|---|---|
| **WMI/CIM** (`MSAcpi_ThermalZoneTemperature`, `Win32_Fan`…) | ACPI ısıl bölgeleri; çoğu masaüstünde boş ya da sabit | Yok | Bazı sınıflarda evet | Windows | Yerleşik | Isıl bölge işlemci sıcaklığı değildir; üretici ne tanımladıysa odur |
| **Windows Performance Counters** ("Thermal Zone Information", GPU Engine, Processor Information) | Isıl bölge sıcaklığı, kısıtlama yüzdesi, GPU yükü, işlemci frekansı | Yok | Hayır | Windows | Yerleşik | Kısıtlama (throttling) tespiti için değerli; sıcaklık yine ACPI kaynaklı |
| **DXGI** | Ekran kartı adı, belleği, bellek bütçesi/kullanımı | Yok | Hayır | Windows | Yerleşik | Zaten kullanılıyor (alpha.4). Sıcaklık vermez |
| **NVML** (NVIDIA) | GPU sıcaklığı, fan %, güç, bellek, saat hızı, yük | Yok (ekran kartı sürücüsüyle gelen `nvml.dll`) | Hayır | NVIDIA lisansı (bilgi) | DLL sürücüyle zaten kurulu; pakete eklemek gerekmez | NVIDIA kartlı her bilgisayarda çalışır; kart yoksa "desteklenmiyor" |
| **AMD ADLX / ADL** | Radeon GPU sıcaklığı, fan, güç, yük; bazı Ryzen işlemci ölçümleri | Yok (sürücüyle gelir) | Hayır | AMD SDK lisansı (bilgi) | Sürücüyle kurulu | İşlemci ölçümleri yalnızca desteklenen yonga setlerinde |
| **Intel IGCL** (Graphics Control Library) | Intel Arc/Iris GPU sıcaklığı, güç, fan | Yok (sürücüyle gelir) | Hayır | Intel lisansı (bilgi) | Sürücüyle kurulu | Intel işlemci çekirdek sıcaklığı için resmî, sürücüsüz kullanıcı modu API'si **yok** (bilgi) |
| **Windows depolama API'si** (`MSFT_StorageReliabilityCounter`, `IOCTL_STORAGE_QUERY_PROPERTY`) | Disk sıcaklığı, aşınma, hata sayaçları | Yok | Evet (çoğu değer) | Windows | Yerleşik | Zaten kısmen kullanılıyor |
| **smartmontools** (`smartctl`) | Tüm SMART öznitelikleri, NVMe günlükleri | Yok | Evet | GPL-2.0+ (bilgi) | Ayrı çalıştırılabilir dosya olarak eklenebilir; lisans metni ve kaynak bağlantısı şart | JSON çıktısı var; Windows API'sinin vermediği ayrıntı için |
| **LibreHardwareMonitorLib** | İşlemci çekirdek sıcaklıkları, anakart sensörleri, fan devirleri, GPU, disk | **PawnIO gerekir** | Evet | MPL-2.0 (kaynak) | NuGet; lisans metni eklenmeli | En geniş donanım kapsamı. WinRing0'dan PawnIO'ya geçti (kaynak) |
| **PawnIO** | Kendi başına sensör okumaz; imzalı küçük modüller üzerinden donanım erişimi sağlar | **Çekirdek sürücüsüdür** | Evet | Belirsiz, doğrulanacak | Ayrı kurulur; LibreHardwareMonitor ve OpenRGB "PawnIO ayrıca kurulmalı" diyor (kaynak) | Aşağıda ayrıntı |
| **WinRing0** | Her şey (MSR, G/Ç portu, bellek) | Çekirdek sürücüsü | Evet | — | — | **Kullanılmayacak**: Defender Mart 2025'ten beri tehdit olarak işaretliyor (kaynak) |

## PawnIO değerlendirmesi

**Olumlu (kaynaklı):**
- WinRing0'ın güvenli alternatifi olarak tasarlandı: kullanıcı moduna doğrudan düşük seviye erişim açmak yerine, yazarının imzaladığı Pawn modüllerini çalıştırıp yalnızca o modüllerin tanımladığı çağrıları sunuyor.
- LibreHardwareMonitor (0.9.6, Şubat 2026) ve OpenRGB WinRing0'ı bırakıp PawnIO'ya geçti; yani ekosistemde fiilî standart hâline geliyor.

**Riskler ve belirsizlikler:**
- İmzalayan sertifika FACEIT anti-cheat tarafından engelleniyor; proje sayfasındaki bir kayıtta bunun nedeni olarak sertifikanın geçmişte güvenlik açığı olan bir şeyi imzalamış olabileceği belirtiliyor (kaynak). Oyun oynayan kullanıcılar için gerçek bir uyumluluk sorunu.
- Tek geliştiricili proje; modüllerin güvenliği o kişinin incelemesine dayanıyor.
- HVCI (bellek bütünlüğü) altında yüklenip yüklenmediği, Microsoft'un güvenlik açığı bulunan sürücü engelleme listesindeki durumu ve lisansı bu oturumda **doğrulanamadı**. Microsoft'un listesi yılda 1–2 kez güncelleniyor ve HVCI, Akıllı Uygulama Denetimi ya da S modu açıkken zorunlu uygulanıyor (kaynak); bir gün listeye girerse modül bir Windows güncellemesiyle çalışmaz olur.
- Çekirdek sürücüsü olduğu için hata = mavi ekran riski.

**Entegrasyondan önce doğrulanacaklar (hiçbiri yapılmadı):**
1. Lisans ve yeniden dağıtım şartları (resmî depodan).
2. Sürücü dosyasının imza zinciri (Microsoft onaylı mı, hangi sertifika).
3. HVCI açık bir Windows 11 makinesinde yüklenme denemesi (yalnızca test makinesinde, Mahmut'un onayıyla).
4. Engelleme listesi ve Defender algılaması.
5. Bilinen güvenlik açığı kayıtları.
6. Kaldırma: sürücü hizmetinin temiz silinmesi.

**Öneri:** PawnIO pakete **gömülmesin**. Gerekirse "Gelişmiş sensörler" adlı, varsayılan olarak kapalı, ayrı bir modül olsun: kullanıcı PawnIO'yu resmî kaynağından kendisi kurar (ya da açık onayla WinGet üzerinden kurulur), program yalnızca kurulu olup olmadığını algılar. PawnIO yoksa program eksiksiz çalışır ve işlemci çekirdek sıcaklığını "Desteklenmiyor (sürücü gerekir)" olarak gösterir.

## Sürücüsüz katmanın karşılayacağı
| İstek | Sürücüsüz karşılanır mı |
|---|---|
| Ekran kartı sıcaklığı, fan %, güç, yük (NVIDIA/AMD/Intel) | Evet |
| Disk sıcaklığı ve sağlığı | Evet (yönetici ile) |
| Isıl kısıtlama (throttling) tespiti | Evet (sayaçlar) |
| Pil sıcaklığı | Bazı cihazlarda (ACPI) |
| İşlemci paket/çekirdek sıcaklığı | **Hayır** (Windows'un standart, güvenilir bir arayüzü yok; kaynak) |
| Anakart fan devirleri, voltajlar | **Hayır** |

Monster ABRA (NVIDIA ekran kartlı dizüstü) için bu, ekran kartı ve disk sıcaklığı ile kısıtlama uyarısını sürücüsüz verebileceğimiz; işlemci sıcaklığı için PawnIO kararının gerektiği anlamına geliyor.

## Kaynaklar
- OpenRGB, PawnIO'ya geçiş: https://gitlab.com/CalcProgrammer1/OpenRGB/-/merge_requests/2885
- OpenRGB, PawnIO tanımı: https://gitlab.com/CalcProgrammer1/OpenRGB/-/merge_requests/2833
- LibreHardwareMonitor deposu (lisans, desteklenen donanım): https://github.com/LibreHardwaRemonitor/LibreHardwareMonitor
- LibreHardwareMonitor sürüm notları (WinRing0 → PawnIO): https://www.techspot.com/downloads/7761-librehardwaremonitor.html
- PawnIO imzalayıcısı ve FACEIT: https://github.com/namazso/PawnIO.Setup/issues/1
- Defender'ın WinRing0'ı işaretlemesi: https://it.slashdot.org/story/25/03/14/1351225/windows-defender-now-flags-winring0-driver-as-security-threat-breaking-multiple-pc-monitoring-tools
- Microsoft sürücü engelleme listesi: https://learn.microsoft.com/en-us/windows/security/application-security/application-control/app-control-for-business/design/microsoft-recommended-driver-block-rules
- Windows'ta işlemci sıcaklığının neden standart olmadığı: https://andrewdkennedy1.github.io/2026/01/08/windows-cpu-temps.html
- Isıl bölge sayaçları: https://learn.netdata.cloud/docs/collecting-metrics/collectors/hardware-and-sensors/system-thermal-zone
