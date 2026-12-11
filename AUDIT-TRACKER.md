# Denetim takibi

Durumlar: **DOĞRULANDI** (otomatik test ya da CI çıktısıyla kanıtlı) · **TEST BEKLİYOR** (yazıldı, gerçek donanımda/elle denenmedi) · **EKSİK** · **ENGELLİ** (dış koşula bağlı).

## C. Alpha.4 değerlendirmesinden kalan maddeler → alpha.5

| # | Madde | Durum | Kanıt / not |
|---|---|---|---|
| C-01 | Bulgu sayımı tutarsız (18'e karşı 19) | DOĞRULANDI | B bölümündeki sayım satırı |
| C-02 | WMI: sorgu bazlı sınır | DOĞRULANDI | 15 sn (alpha.2'den beri) |
| C-03 | WMI: toplam analiz sınırı | DOĞRULANDI | 90 sn; `ISOTEST.txt` |
| C-04 | WMI: izole yardımcı süreç | DOĞRULANDI | Analiz ayrı süreçte; takılan süreç sonlandırılıyor (8,1 sn'de durduruldu, süreç kalmadı) |
| C-05 | İptal edilen sorguların geç sonuçları yok sayılsın | DOĞRULANDI | Süreç sonlandırılır, sonuç dosyası silinir |
| C-06 | Eşzamanlı sorgu sınırı | DOĞRULANDI | En çok 3; birim testi |
| C-07 | Tekrarlanan takılmada sağlayıcıyı geçici kapat | DOĞRULANDI | 2 takılma → 10 dk atla; birim testi + `ISOTEST.txt` |
| C-08 | Arayüz takılmadan çalışsın | DOĞRULANDI | Bekleme sırasında 8,1 sn'de 73 zamanlayıcı tiki |
| C-09 | Kapanışta yardımcı süreçlerin temizlenmesi | KISMEN | İptalde süreç sonlandırılıyor (test edildi); pencere kapatma yolu elle denenmedi |
| C-10 | Askıda kalan sağlayıcı test ikizi | DOĞRULANDI | Çalışan süreçte sonsuz bekleyen bölüm + `Wmi.TestProvider`. Gerçek bozuk sağlayıcı yok |
| C-11 | Bellek: ayrı ölçümler | DOĞRULANDI | 10 sayaç; `STRESS.txt`, `pro/soak/` |
| C-12 | 30 dk / 2 sa / 8 sa dayanıklılık | KISMEN | 30 dk çalıştırıldı, geçti (`pro/soak/SOAK.txt`, 62 ölçüm). 2 sa ve 8 sa iş akışında seçenek olarak var ama **çalıştırılmadı** (GitHub işleri en fazla 6 saat sürer; 8 saat ayrı makine ister) |
| C-13 | 115 MB artışın nedeni | KISMEN | 30 dakikalık testte özel bellek ilk ~8 dakikada 58 → 95 MB'ye çıkıp orada sabitleniyor (sonraki artış negatif). Yani gözlenen artış sürekli sızıntı değil, ısınma (sayfa önbelleği, WPF/işleme kaynakları) davranışı gösteriyor. Yönetilen yığın, tutamaç, GDI, USER sabit. Yerel yığın ayrı ölçülmedi; 2–8 saatlik koşu olmadan "sızıntı yok" denemez |
| C-14 | Yeniden başlatma: beş ayrı durum | DOĞRULANDI | Birim testleri; kayıt defteri yalnızca okunur |

## B. PRO 2.0.0-alpha.3 kaynak kodu denetimi (ChatGPT) → alpha.4

Her bulgu kaynak kodda ayrıca okundu. 18 bulgunun 18'i doğru çıktı; ikisinde çözüm önerilenden bilerek farklı (P1-06, P0-04), biri kanıtlanamıyor (P1-12).

**Sayım (her bulgu tek kimlik, tek durum):** DOĞRULANDI 10 (P0-01, P0-02, P0-03, P0-05, P1-01, P1-02, P1-03, P1-04, P1-06, P1-09) · KISMEN 3 (P0-04, P1-08, P1-11) · TEST BEKLİYOR 4 (P1-05, P1-07, P1-10, P1-13) · KANITLANAMIYOR 1 (P1-12) = 18. Alpha.4 raporundaki "11 doğrulandı" yanlıştı: derleme kapısı (P0-01) iki kez sayılmıştı. Kanıt dosyaları `dev/v2.0` dalında: `pro/BUILD-LOG.txt`, `pro/TEST-RESULTS.txt`, `pro/shots/`, `pro/uitest/UITEST.txt`, `pro/uitest/STRESS.txt`, `pro/dist/RELEASE-BUILD.txt`, `pro/ci-2022/`.

| # | Bulgu | Kaynakta doğrulama | Durum | Kanıt / not |
|---|---|---|---|---|
| P0-01 | CI hataları yutuyor | Doğru: 5 adımda `continue-on-error` vardı | DOĞRULANDI | Kaldırıldı. Kanıt gerçek: bu sürümün ilk gönderiminde bir test dosyası derlenmedi, iş kırmızı oldu ve paket yayımlanmadı (koşu 48764537995) |
| P0-02 | Ekran görüntüsü kipi TIMEOUT'ta 0 dönüyor | Doğru | DOĞRULANDI | Hata/zaman aşımında çıkış kodu 3, dosya adı `FAILED-…`; CI çıkış kodunu ve 36 PNG'yi sayar. Zaman aşımı yolu yapay olarak tetiklenmedi |
| P0-03 | WinGet hatası "0 güncelleme" gibi; sözleşme sessizce kabul | Doğru | DOĞRULANDI | Kaynak başına durum; birim testleri (yok / zaman aşımı / hata kodu / tablo olsa da hata / sıfır sonuç). Windows Server 2022'de WinGet yok: ekranda "Desteklenmiyor", genel durum "Kısmen başarılı". Onay penceresi düğme testinde 1 kez açıldı. Gerçek "sözleşme reddi" hatası üretilemedi |
| P0-04 | İmza yok, imzalıymış gibi görünme riski | Doğru | KISMEN | Paket raporu ve Hakkında sayfası "imzasız" der (Windows'un kendi doğrulaması: NotSigned). CI'da PFX ile imzalama adımı yazıldı ama **hiç çalışmadı** (sertifika yok) → TEST BEKLİYOR. Certum bulut sertifikası dışa aktarılamadığı için bu adım o sertifikayla çalışmayabilir; bkz. DECISIONS K6 |
| P0-05 | BIRLESTIR.bat doğrulamadan üzerine yazıyor | Doğru | DOĞRULANDI | Yeniden yazıldı (geçici dosya → SHA-256 → taşı; joker yok; silmeden önce sorar; çıkış kodu). CI'da gerçek Windows'ta üç senaryo: normal birleştirme, bozuk parça (hata verir, mevcut dosyaya dokunmaz), eksik parça. `pro/dist/DELIVERY-SCRIPT-TEST.txt`. "Parçalar silinsin mi" sorusu elle denenmedi |
| P1-01 | Windows Update sonuç kodu denetlenmiyor | Doğru | DOĞRULANDI (kısmen) | ResultCode/Warnings eşlemesi 7 birim testiyle; COM nesneleri serbest bırakılıyor; 180 sn sınır. Gerçek "başarısız arama" ve zaman aşımı üretilemedi |
| P1-02 | Defender pasifken güvenlik 100 | Doğru | DOĞRULANDI | Koruma doğrulanamazsa puan yok; birim testleriyle. Üçüncü taraf antivirüslü gerçek makinede denenmedi |
| P1-03 | Kapsam ve kritik bulgu | Doğru | DOĞRULANDI | Kart başına kapsam; kritikte genel puan ≤ 64. CI makinesinde gerçek örnek: güvenlik 50 → genel 64, "kritik bulgu nedeniyle sınırlandı" |
| P1-04 | Sayfalar abonelik bırakmıyor (sızıntı) | Doğru | DOĞRULANDI | 422 sayfa oluşturuldu, çöp toplama sonrası 12 canlı; dinleyici 2 → 2 (`STRESS.txt`) |
| P1-05 | Pil yok / okunamadı; çift pil | Doğru | TEST BEKLİYOR | Mantık 3 birim testiyle doğrulandı; gerçek pilli cihazda denenmedi |
| P1-06 | PendingReboot hata olunca "Hayır" | Doğru | DOĞRULANDI | `bool?` oldu. **Fark:** `PendingFileRenameOperations` bilerek eklenmedi; sıradan program güncellemeleri bu değeri sürekli doldurur, neredeyse her zaman "yeniden başlatma gerekli" derdi. Yerine `UpdateExeVolatile` eklendi |
| P1-07 | Ağ hızı sıçramaları | Doğru | TEST BEKLİYOR | Bağdaştırıcı kimliği izleme, monoton saat, 5 sn üstü aralığı atma yazıldı. Wi-Fi/Ethernet geçişi ve uyku gerçek cihaz ister |
| P1-08 | VRAM kayıt defterinden | Doğru | KISMEN | DXGI çağrısı CI'da çalışıyor (sanal ekran kartı); eşleştirme 8 GB örneğiyle birim testinde. Gerçek harici ekran kartında denenmedi |
| P1-09 | Programlar adına göre birleştiriliyor | Doğru | DOĞRULANDI | Kimlik = kayıt konumu + anahtar; CI'da tüm kimlikler benzersiz |
| P1-10 | Canlı kartlarda eski değer kalıyor | Doğru | TEST BEKLİYOR | Kod yolu yazıldı; okuma hatası yapay olarak üretilmedi |
| P1-11 | AnalyseAsync hata/iptal yok | Doğru | KISMEN | try/catch, iptal, 150 sn sınır, ana ekranda hata. İptal birim testiyle; hata ve zaman aşımı yolu tetiklenmedi |
| P1-12 | WMI askıda kalırsa | Kısmen: sorgu başına 15 sn sınır zaten vardı | TEST BEKLİYOR | Üstüne toplam 150 sn sınır eklendi. Askıda kalan sağlayıcı taklit edilemiyor; ayrıca askıdaki iş parçacığı öldürülemez, arka planda bekler |
| P1-13 | Sistem teması izlenmiyor; ayar yazımı atomik değil | Doğru | TEST BEKLİYOR | Yazıldı; Windows tema değişimi ve yazma hatası gerçek oturum ister |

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
