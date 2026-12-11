# Test raporu — PRO 2.0.0-alpha.5 (2026-12-11)

Testler GitHub Actions'ın tek kullanımlık Windows makinelerinde çalıştı. Aşağıdaki sayılar commit `5008183` koşusundandır (son kod değişikliği). Ondan sonraki gönderim yalnızca belgedir; güncel sayılar her zaman ham dosyalardadır.

## Çalıştırılan testler

| Test | Ortam | Sonuç |
|---|---|---|
| Derleme | Server 2025, .NET SDK 11.0.100 | 0 hata, 0 uyarı |
| Birim testleri | Server 2025 | 166 / 166 (alpha.4'te 97; hiçbiri silinmedi) |
| Sayfa testi: 13 sayfa, 3 koşu | Server 2025 | 39 / 39 görüntü |
| Düğme testi | Server 2025 | 137 basış, 0 hata, 0 atlanan düğme. Bir önceki koşuda 43 düğme devre dışı kalmıştı: gerçek bir hataydı, düzeltildi |
| Dayanıklılık (100 tema, 100 dil, 700 geçiş) | Server 2025 | 424 sayfa oluştu, 13 canlı; dinleyici 2 → 2; tutamaç 600 → 659; GDI 23 → 23; USER 29 → 32; iş parçacığı 25 → 32; yönetilen yığın +1,5 MB; özel bellek +21 MB (önceki koşuda +38) |
| **30 dakikalık uzun test** (23.441 tur, 7.678 sayfa oluşturma) | Server 2025 | Isınmadan sonra artış yok: özel bellek −11,7 MB/sa (≈95 MB'de sabit), yönetilen yığın +0,5 MB/sa, tutamaç −11/sa, GDI 0, USER −4/sa, iş parçacığı −4/sa, dinleyici 0; istisna yok. `pro/soak/SOAK.csv` |
| **Gerçek güncelleme, doğrudan** | Server 2025 | jq 1.8.1 → 1.8.2, doğrulandı, kayıtta, ikinci kez çalışmadı; 13 denetim |
| **Gerçek güncelleme, yardımcı motor üzerinden** | Server 2025 | ripgrep 15.2.0 → 16.0.0, doğrulandı; 9 denetim |
| Yardımcı motora saldırı testi | Server 2025 | 24 denetim: 16 düşmanca istek reddedildi, yanlış süreç, yanlış belirteç, aşırı büyük mesaj, yabancı program |
| İzolasyon testi (takılan bölüm) | Server 2025 | 12 denetim: 8,1 sn'de durduruldu, süreç kalmadı, arayüz akıcı, 2 takılmada atlama |
| Taşınabilir EXE, kurulum (kur/çalıştır/kaldır), teslimat betiği | Server 2025 | geçti |
| v1.6 BAT testleri | Server 2025 | 40 / 40 |

### Gerçek güncelleme testinin ayrıntısı
Makineye önce iki küçük paketin bir önceki sürümü kuruldu. Sonra program kendi taramasıyla bunları buldu, planladı, onaysız çalıştırmayı denedi (reddedildi), onayla çalıştırdı, sürümü yeniden okudu ve kaydı diske yazdı. Ardından WinGet'e bağımsız olarak soruldu: yeni sürüm kurulu. Var olmayan paket gerçek WinGet hatasıyla (0x8A150014) "Başarısız / paket bulunamadı" oldu.

**Sınır:** CI hesabı zaten yükseltilmiştir (UAC kapalı). Yardımcı süreç gerçekten ayrı süreç olarak başladı, kanal ve tüm denetimler gerçek; ama Windows onay penceresi hiç görünmedi. Gerçek "Evet/Hayır" yolu gerçek bir bilgisayarda denenmelidir.

## İstenen test listesinin durumu (bölüm 9)

| İstenen senaryo | Durum | Nasıl |
|---|---|---|
| Yönetici yetkisi reddedildi | BİRİM TESTİ | Sahte yardımcı fabrikası; gerçek UAC reddi denenmedi |
| Yetkisiz istemci yardımcıya bağlandı | GERÇEK | Yanlış süreç kimliği, yanlış belirteç, yabancı program |
| Geçersiz işlem türü | GERÇEK + birim | |
| Komut enjeksiyonu | GERÇEK + birim | |
| Geçersiz paket kimliği | GERÇEK + birim | |
| Güvensiz dosya yolu | GERÇEK (kimlik olarak yol reddedildi) | Dosya yolu alan işlem henüz yok |
| Aynı işlem iki kez | GERÇEK + birim | |
| WinGet bulunamadı | GERÇEK (Server 2022) + birim | |
| WinGet çalışmadı / zaman aşımı | BİRİM TESTİ | |
| Paket kaynağına erişilemedi | BİRİM TESTİ | Çıkış kodu eşlemesi |
| İnternet kesildi | BİRİM TESTİ | Çıkış kodu eşlemesi; gerçek kesinti denenmedi |
| Paket sözleşmesi reddedildi | BİRİM TESTİ | Bayrak yalnızca kabulde geçiyor; gerçek ret üretilemedi |
| Paket bulunamadı | GERÇEK | |
| Mimari uyumsuz | BİRİM TESTİ | Çıkış kodu eşlemesi |
| Kullanıcı kurulumu iptal etti | BİRİM TESTİ | |
| Kurulum hata kodu döndürdü | GERÇEK (bulunamadı) + birim (11 kod) | |
| Başarılı kod ama sürüm değişmedi | BİRİM TESTİ | |
| Yeniden başlatma gerekti | BİRİM TESTİ | |
| Program kullanımda | BİRİM TESTİ | |
| Disk alanı yetersiz | BİRİM TESTİ | |
| İşlem sırasında PC Care kapandı | BİRİM TESTİ | Kayıt kurtarma; gerçek süreç öldürme denenmedi |
| İşlem kaydı yazılamadı | BİRİM TESTİ | |
| Kuyrukta bir paket başarısız, diğerleri doğru | BİRİM TESTİ | |
| Geçmiş yeniden açılışta korundu | GERÇEK + birim | |

## Erişilemeyen ortamlar
| Ortam | Durum |
|---|---|
| Windows 11 / Windows 10 istemci | Yok. GitHub yalnızca Server sürümleri sunuyor; istemci sanal makinesi için lisanslı bir kalıp ya da gerçek bilgisayar gerekir |
| Normal (yönetici olmayan) kullanıcı | Yok; CI hesabı yükseltilmiş yönetici |
| Gerçek UAC penceresi | Yok |
| Türkçe Windows | Yok (en-US). Sürüm okuma ve ilerleme dil bağımsız yazıldı ve Türkçe örnekle birim testinde |
| .NET bulunmayan temiz Windows | Yok |
| WinGet bulunmayan Windows | **Var**: Server 2022 |
| Gerçek fare ve Tab, yüksek DPI | Yok |
| 1366×768 | Var (tüm arayüz testleri bu boyutta) |
| Uzun süreli bellek | 30 dk çalıştırıldı ve geçti (`pro/soak/`); 2 ve 8 saat **çalıştırılmadı** |

## Ham çıktılar
`pro/CI-STATUS.txt`, `pro/BUILD-LOG.txt`, `pro/TEST-RESULTS.txt`, `pro/shots/`, `pro/uitest/` (UITEST, STRESS, ISOTEST, BROKERTEST, OPTEST-prepare, OPTEST-direct, OPTEST-broker, geçmiş dosyaları), `pro/soak/`, `pro/dist/`, `pro/ci-2022/`, `TEST-RESULTS.txt`.
