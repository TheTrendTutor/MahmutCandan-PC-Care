# Yönetici motoru ve işlem motoru mimarisi (PRO 2.0.0-alpha.5)

```
Arayüz (normal haklar)                          Yardımcı (yükseltilmiş, aynı EXE, --broker)
┌──────────────────────────────┐   adlandırılmış kanal   ┌───────────────────────────────┐
│ UpdatePage                   │   (rastgele ad, tek     │ BrokerWorker                  │
│   └ OperationEngine          │    bağlantı, yalnızca   │   └ BrokerLogic               │
│       ├ Plan (doğrulama)     │    geçerli kullanıcı)   │       ├ istek doğrulama       │
│       ├ HistoryStore (JSONL) │ ◄─────────────────────► │       ├ WingetCommand (args)  │
│       ├ DirectExecutor ──────┼─► winget (yükseltmesiz) │       └ winget (yükseltilmiş) │
│       └ BrokerExecutor ──────┼─► BrokerSession         │                               │
└──────────────────────────────┘                         └───────────────────────────────┘
```

## Bileşenler (`pro/src/PcCare.Core`)
| Dosya | Görev |
|---|---|
| `Operations.cs` | `Operation` (kimlik, tür, hedef, önceki/istenen/gerçek durum, yetki, risk, plan, onay, yedek, çıkış kodu, hata, doğrulama, yeniden başlatma, geri alınabilirlik), 16 durum, `VerifyUpgrade` (sonuç kararı), `HistoryStore` (kayıt) |
| `Winget.cs` | Doğrulama kalıpları, izin verilen tek komut biçimi, çıkış kodu → sonuç eşlemesi, kurulu sürümü okuma |
| `OperationEngine.cs` | Planlama, onay denetimi, kuyruk, tek seferde tek işlem, yürütme, doğrulama, kayıt, geçmiş tablosu |
| `Broker.cs` | Mesaj biçimi, boyut sınırı, `BrokerLogic` (yardımcının yaptığı her şey), `BrokerSession` (arayüz tarafı), `BrokerWorker` (yardımcı tarafı) |

## Bir güncellemenin yolu
1. **Tara**: WinGet ve Windows Update listelenir; her satırın kimliği saklanır (`winget|kaynak|paketKimliği`).
2. **Planla**: seçim doğrulanır (kimlik, kaynak, sürüm kalıpları; yineleme; zaten çalışan). Hiçbir şey çalışmaz, hiçbir şey kaydedilmez.
3. **Onay**: plan penceresi (paketler, sürümler, geri alınamaz uyarısı) → ayrı paket sözleşmesi sorusu.
4. **Kayıt**: her işlem "Kuyrukta" olarak diske yazılır. Yazılamazsa hiçbir şey başlamaz.
5. **Yetki**: gerekiyorsa yardımcı başlatılır (tek UAC). Reddedilirse tüm grup "İptal edildi / yönetici izni verilmedi".
6. **Yürüt**: paket başına bir `winget upgrade --id X --exact --source S --version V --silent`. `--all` hiç kullanılmaz.
7. **Doğrula**: kurulu sürüm yeniden okunur. Karar tablosu:

| WinGet sonucu | Sürüm | İşlem sonucu |
|---|---|---|
| Başarılı | değişti / hedefe ulaştı | Başarılı (doğrulandı) |
| Başarılı | değişmedi | **Başarısız** (sürüm değişmedi) |
| Başarılı | okunamadı | Bilinmiyor (doğrulanamadı) |
| Hata | değişti | Kısmen başarılı |
| Hata | değişmedi | Başarısız (+ nedeni) |
| Yeniden başlatma kodu | — | Yeniden başlatma gerekiyor |
| Zaman aşımı | — | Bilinmiyor (kurulum sürüyor olabilir; öldürülmez) |

8. **Kurtarma**: program işlem sırasında kapanırsa, sonraki açılışta yarım kayıtlar işaretlenir ve kurulu sürüm okunur. İşlem **yeniden çalıştırılmaz**.

## Yardımcı ne zaman kullanılır
| Belirteç | Yol | Neden |
|---|---|---|
| Yönetici, yükseltilmemiş (UAC açık) | Yardımcı | Tüm grup için tek onay penceresi |
| Zaten yükseltilmiş | Doğrudan | Gerek yok |
| Standart kullanıcı | Doğrudan (her kurulum kendi iznini ister) | Yardımcı başka hesapla çalışır, kullanıcıya özel kurulumlar yanlış profile giderdi |

Yükseltilmiş çalışmayı reddeden kurulum dosyaları (`0x8A150056`) o paket için otomatik olarak yardımcısız yeniden denenir.

## Sonraki modüller için genişleme
Yeni bir işlem türü eklemek = (1) `BrokerLogic`'e bir `case`, sabit parametre listesi ve doğrulayıcı; (2) `OperationEngine`'de bir yürütücü; (3) doğrulama kuralı; (4) testler. Alpha.6'daki sürücü işlemleri (`driver.backup`, `driver.install`) bu kalıba oturacak; dosya yolu alan ilk işlem olacakları için yol doğrulama (reparse point, izin listeli kök klasör) o sürümde eklenecek.
