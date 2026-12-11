# Test raporu

Tüm testler GitHub Actions üzerinde gerçek Windows'ta çalışır (Windows Server 2025, 10.0.26100, sanal makine, yönetici). Ham çıktılar her çalıştırmada dala yazılır.

## PRO 2.0.0-alpha.2 — 2026-12-11

| Test | Sonuç | Ham çıktı |
|---|---|---|
| Derleme (`PcCarePro.sln`, Release) | 0 hata, 0 uyarı | `pro/BUILD-LOG.txt` |
| Birim ve canlı sistem testleri (xUnit) | 57 / 57 geçti | `pro/TEST-RESULTS.txt` |
| Arayüz: 12 sayfa, TR koyu (veriler yüklenerek), EN koyu, TR açık | 36 görüntü, hata yok | `pro/shots/` |
| Tüm güncellemeler taraması (Windows Update + WinGet) | 31 satır, 10,8 sn, Başarılı | `pro/shots/ok-tr-dark.txt` |
| Sürücü envanteri | 58 sürücü, 1 sorunlu aygıt | aynı |
| Program envanteri | 59 program | aynı |
| Bağımsız portable EXE (.NET kurulu olmadan çalışacak biçimde paketlenmiş) | çalıştı, 12 sayfa | `pro/dist/RELEASE-BUILD.txt` |
| Kurulum paketi: sessiz kurulum → kurulan programı çalıştır → sessiz kaldır | hepsi çıkış kodu 0; dosya kuruldu ve kaldırıldı | aynı |

### Test grupları (57)
Sağlık puanı motoru (11), dışa aktarma ve maskeleme (9), dil tabloları (3), araç listesi ve model (6), güç durumu yorumlama (4), sağlamlaştırma: CSV enjeksiyonu, eksik veri nedenleri, yetersiz veri, sanal adaptörler (12), WinGet ayrıştırıcı (3), gerçek makinede toplayıcılar (9).

### Test EDİLMEYENLER
- **Elle kullanım:** hiçbir düğmeye fareyle tıklanmadı (bkz. BUTTON-AUDIT.md).
- **Gerçek donanım:** dizüstü pili, şarj/deşarj geçişi, harici ekran kartı belleği, All-in-One algılama, Wi-Fi, çoklu disk/RAID/USB.
- **Ortam:** Windows 11 istemci, Windows 10, Türkçe Windows, normal (yönetici olmayan) kullanıcı, ARM64, %125–200 DPI, ekran okuyucu.
- **Hata senaryoları:** internet yok, WinGet yok, başka antivirüs kurulu, Windows Update erişimi reddedilmiş, disk dolu, kaydetme izni yok.
- **Uzun süre çalışma:** bellek sızıntısı ve kaynak tüketimi ölçülmedi.
- **Temiz makine:** test makinesinde .NET kurulu; portable EXE'nin .NET'siz makinede açıldığı ayrıca doğrulanmadı (paket bağımsız olarak üretildi).

## BAT v1.6
40 / 40 geçti (`TEST-RESULTS.txt`). Yıkıcı işlemler elle denenmedi.
