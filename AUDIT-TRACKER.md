# Denetim takibi

Durumlar: **DOĞRULANDI** (otomatik test ya da CI çıktısıyla kanıtlı) · **TEST BEKLİYOR** (yazıldı, gerçek donanımda/elle denenmedi) · **EKSİK** · **ENGELLİ** (dış koşula bağlı).

## A. PRO 2.0.0-alpha.1 bağımsız denetimi (ChatGPT) → alpha.2

Her bulgu kaynak kodda ayrıca kontrol edildi.

### P0
| # | Bulgu | Kaynakta doğrulama | Durum | Kanıt / not |
|---|---|---|---|---|
| P0-1 | Kaynak arşivi, .sln, tekrarlanabilir build, SHA-256 | Doğru: yalnızca ikili dosya verilmişti | DOĞRULANDI | `PcCarePro.sln`, kaynak ZIP ve `SHA256SUMS.txt` CI'da üretiliyor; `pro/dist/RELEASE-BUILD.txt` |
| P0-2a | .NET çalışma zamanı olmadan çalışmaz | Doğru (framework-dependent idi) | DOĞRULANDI | Bağımsız tek dosya portable EXE; CI'da çalıştırıldı (12 sayfa) |
| P0-2b | Kurulum paketi | Yoktu | DOĞRULANDI | Inno Setup; CI'da sessiz kurulum → çalıştırma → kaldırma |
| P0-2c | Dijital imza | Doğru: imza yok | ENGELLİ | Kod imzalama sertifikası yok. Sahte imza üretilmedi. `RELEASE-BUILD.txt` "signed: NO" yazar |
| P0-2d | İmzalı güncelleme, atomik değişim, rollback | Güncelleyici hiç yok | EKSİK | İmza gelmeden kendini güncelleme eklenmeyecek |
| P0-3 | Ayrı, en az yetkili broker | Doğru: yok. Arayüz salt okunur ve `asInvoker` | EKSİK | Sistemde değişiklik yapan ilk işlemle birlikte yazılacak. O zamana kadar değişiklik yapan kod yok |
| P0-3b | "Windows araçlarını açmak salt okunur değildir" | Doğru tespit | DOĞRULANDI | Sayfa yalnızca sabit listedeki Windows araçlarını başlatır; kabuk/betik yorumlayıcısı listede yok (test) |
| P0-4 | BAT hataları yeni motora taşınmasın | Yeni motor BAT'ı çağırmıyor; temizlik/onarım/güncelleyici yok | DOĞRULANDI | Kodda `powershell`, `cmd`, BAT çağrısı yok; tek dış süreç `winget upgrade` (yalnızca listeleme) |
| P0-5 | Plan + onay + yedek + doğrulama + geri alma | Değişiklik yapan işlem yok | EKSİK | Faz 3 ön şartı |

### P1
| # | Bulgu | Kaynakta doğrulama | Durum | Kanıt / not |
|---|---|---|---|---|
| P1-1 | WMI'da zaman aşımı yok | Doğru | DOĞRULANDI | Sorgu başına 15 sn sınır (`Wmi.Query`); sürücü listesi 60 sn |
| P1-2 | WMI/olay günlüğü arayüz iş parçacığında | Yanlış: alpha.1'de de `Task.Run` içindeydi | DOĞRULANDI | `AppState.AnalyseAsync`, `SectionsPage`, `TablePage` |
| P1-3 | Zamanlayıcı sayfa değişiminde durmuyor olabilir | Yanlış: `Unloaded` olayında duruyordu | DOĞRULANDI | `LiveCards` |
| P1-4 | Sanal/VPN adaptör çift sayımı | Doğru | DOĞRULANDI | `Modules.IsVirtualAdapter` + 6 test |
| P1-5 | Ortak ölçüm durumu (Bilinmiyor / Desteklenmiyor / Erişim reddi) | Doğru: yalnızca "Bilinmiyor" vardı | DOĞRULANDI (kısmi) | `InfoState`; TPM, disk sıcaklığı/aşınma, BitLocker, güç planı için "Yönetici yetkisi gerekli" ayrımı. Kaynak, zaman damgası ve "bayat" durumu henüz yok |
| P1-6 | Yeterli veri yoksa puan verilmesin | Doğru | DOĞRULANDI | Girdilerin yarısından azı ölçülürse "Hesaplanamadı"; güvenlik okunamazsa uyarı (2 test) |
| P1-7 | GPU belleği 4 GB üstü / birden çok GPU | Kısmen: 64-bit kayıt değeri okunuyordu ama adla eşleşiyordu | TEST BEKLİYOR | Artık donanım kimliğiyle eşleşiyor. DXGI ile ayrılmış/paylaşılan ayrımı EKSİK. Gerçek 6–16 GB GPU'da denenmedi |
| P1-8 | Disk: sayaç eşleşmesi, boş SMART sağlıklı sayılmasın | Zaten aygıt kimliğiyle eşleşiyor; boş sağlık "sağlıklı" sayılmıyor | TEST BEKLİYOR | RAID/USB/Storage Spaces denenmedi |
| P1-9 | Pil: prize bağlı ≠ şarj oluyor; kalan süre | Doğru | DOĞRULANDI (mantık) / TEST BEKLİYOR (donanım) | `GetSystemPowerStatus`; 4 test. Gerçek dizüstünde denenmedi. Çoklu pil ve UPS ayrımı EKSİK |
| P1-10 | Sıcaklık/fan | Yok; arayüzde açıkça yazıyor | EKSİK | Sürücü kararı bekliyor (DRIVER-SAFETY.md) |
| P1-11 | CSV formül enjeksiyonu | Doğru | DOĞRULANDI | `Exporter.Csv` + 6 test |
| P1-12 | Raporda seri/MAC/ad sızıntısı | Maskeleme vardı; IP, ağ geçidi, DNS, proxy eklendi | DOĞRULANDI | Testler; gerçek makine raporunda bilgisayar adı yok |
| P1-13 | Defender kapalı / başka antivirüs / erişim hatası ayrımı | Kısmen | DOĞRULANDI (kısmi) | Üç durum ayrı; kayıtlı antivirüs ürünleri listeleniyor. Üçüncü taraf antivirüslü makinede denenmedi |
| P1-14 | Güvenlik duvarı profilleri ayrı | Tek satırdı | DOĞRULANDI | Domain/Private/Public ayrı satır (CI görüntüsü) |
| P1-15 | Kernel-Power 41 kesin arıza sayılmasın | Zaten uyarı metni vardı | DOĞRULANDI | Bulgu ve güvenlik sayfası notu |

### P2 (ilk adım: yalnızca tespit)
| # | Konu | Durum | Not |
|---|---|---|---|
| P2-1 | Kurulu sürücüler, imza, sorunlu aygıtlar | DOĞRULANDI | CI: 58 sürücü, 1 sorunlu aygıt bulundu |
| P2-2 | Windows Update ve WinGet adayları (liste) | DOĞRULANDI | CI: 27 program + 4 Windows güncellemesi, 10,8 sn |
| P2-3 | Kurulu programlar | DOĞRULANDI | CI: 59 program |
| P2-4 | Sürücü/program kurma, güncelleme, kaldırma, yedek, geri dönüş, kuyruk | EKSİK | Broker ve geri alma merkezi ön şart |
| P2-5 | Office ve Store güncelleme durumu | EKSİK | |

## B. BAT v1.5 denetimi → v1.6
13 bulgunun tamamı v1.6'da ele alındı; ayrıntı için `dev/v1.6` dalındaki bu dosyanın önceki sürümü ve `TEST-RESULTS.txt` (40/40).
