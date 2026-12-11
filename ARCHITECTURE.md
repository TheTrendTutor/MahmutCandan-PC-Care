# Mimari — PC Care PRO 2.0

```
pro/
  src/PcCare.Core   Arayüzsüz çekirdek: envanter (WMI), sağlık puanı motoru, dışa aktarma, araç listesi, dil tablosu
  src/PcCare.App    WPF arayüz (MCPCCarePro.exe). asInvoker: her zaman normal yetkiyle çalışır
  tests/PcCare.Tests  xUnit testleri (saf mantık + gerçek makinede toplayıcılar)
```

## İlkeler
- **Bilinmeyen değer:** Okunamayan her değer `null` taşınır ve "Bilinmiyor" gösterilir; sıfır, sağlıklı ya da "Hayır" olarak gösterilmez.
- **Salt okunur analiz:** Akıllı Analiz yalnızca okur. Alfa sürümde sistemde değişiklik yapan hiçbir kod yoktur.
- **Puan motoru saf mantıktır:** `HealthEngine.Score(HealthInputs)` sisteme dokunmaz; ölçümler `HealthCollector` içindedir. Böylece puanlama birim testleriyle doğrulanır.
- **Araç başlatma izin listelidir:** Windows araçları sayfası yalnızca `WindowsTools.All` içindeki sabit girdileri başlatır; kabuk ya da betik yorumlayıcısı listede yoktur (testle korunur).
- **Arayüz donmaz:** Analiz arka plan iş parçacığında, canlı ölçümler saniyede bir ve yalnızca sayfa görünürken çalışır.
- **Çekirdek sürücü yok:** Canlı ölçümler belgelenmiş Win32 çağrılarıyla alınır.

## alpha.2 ile eklenenler
- `Wmi.Query(..., out WmiStatus)`: sorgu başına zaman sınırı ve erişim reddi / bulunamadı / zaman aşımı ayrımı.
- `InfoState`: eksik değerin nedeni kullanıcıya kadar taşınır.
- `Power`: `GetSystemPowerStatus` yorumu saf işlevdedir (`Interpret`), birim testlidir.
- `Modules`, `DriverInventory`, `InstalledPrograms`, `UpdateScanner`: sayfaların salt okunur veri kaynakları. `TableResult` her taramanın durumunu (`OpStatus`) ve zamanını taşır.
- Arayüzde iki genel sayfa türü: `SectionsPage` (kartlar) ve `TablePage` (tablo). Yeni salt okunur modül eklemek tek satırdır.
- `Theme`: fırçalar çalışma anında değiştirilir; tema ve dil `%LOCALAPPDATA%` altında saklanır.
- Paketleme: `pro/installer/setup.iss` (Inno Setup), tek dosya bağımsız yayın; CI kurulum-çalıştırma-kaldırma turunu dener.

## Henüz olmayanlar
- Yönetici yardımcı motoru (ayrı süreç, adlandırılmış kanal, tipli komutlar). İlk değişiklik yapan işlemle birlikte yazılacak.
- Kalıcı ayarlar ve geçmiş (SQLite), Geri Alma Merkezi, kurulum paketi, kod imzası.

## Doğrulama
CI (GitHub Actions, Windows) her gönderimde derler, testleri çalıştırır ve uygulamayı `--screenshot` kipinde açıp her sayfanın görüntüsünü `pro/shots/` altına kaydeder. Sonuçlar dala geri yazılır.

## alpha.4 ile eklenenler
- `Battery.cs`: pil varlığı (var / yok / bilinmiyor) ve pil kimliğine göre birleştirme.
- `Dxgi.cs`: DirectX üzerinden ekran kartı belleği (COM vtable çağrısı; paket, sürücü, yönetici yetkisi gerekmez).
- `Model.cs`: `TableResult.Sources` (kaynak başına sonuç) ve `RowIds` (satır kimliği: paket kimliği, güncelleme kimliği + revizyon, kayıt konumu). Alpha.5'teki kurulum planı bu kimlikleri kullanacak.
- `Dialogs.cs`: pencere dışına çıkan her şey (dosya kaydetme, onay, pano, araç başlatma) tek yerde; testler bunları değiştirir.
- `SelfTest.cs`: `--uitest` ve `--stress` kipleri.
- Sayfalar `IDisposable`; `MainWindow.Rebuild` eskilerini bırakır.

## alpha.5 ile eklenenler
Ayrıntı: BROKER-ARCHITECTURE.md ve THREAT-MODEL.md.
- `Operations.cs`, `OperationEngine.cs`, `Winget.cs`, `Broker.cs`: işlem motoru, kayıt, WinGet katmanı, yardımcı motor.
- `Isolation.cs`: analiz çalışan süreci, takılan bölüm kesicisi.
- Uygulama kipleri (aynı EXE): normal, `--broker` (yükseltilmiş yardımcı), `--worker analysis` (izole analiz), test kipleri (`--screenshot`, `--uitest`, `--stress`, `--soak`, `--optest`, `--brokertest`, `--isotest`).
- `UpdatePage.cs`: güncelleme merkezi. `Services.cs`: motorun parçaları ve test ikizleri için tek bağlantı noktası.
