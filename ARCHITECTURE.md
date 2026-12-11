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

## Henüz olmayanlar
- Yönetici yardımcı motoru (ayrı süreç, adlandırılmış kanal, tipli komutlar). İlk değişiklik yapan işlemle birlikte yazılacak.
- Kalıcı ayarlar ve geçmiş (SQLite), Geri Alma Merkezi, kurulum paketi, kod imzası.

## Doğrulama
CI (GitHub Actions, Windows) her gönderimde derler, testleri çalıştırır ve uygulamayı `--screenshot` kipinde açıp her sayfanın görüntüsünü `pro/shots/` altına kaydeder. Sonuçlar dala geri yazılır.
