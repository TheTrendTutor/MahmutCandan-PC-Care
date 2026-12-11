# Bilinen sorunlar — PRO 2.0.0-alpha.5

1. **İmzasız geliştirme sürümü.** SmartScreen uyarır; Defender yanlış alarm verebilir. Dağıtım için değildir.
2. **Gerçek bilgisayarda denenmedi.** Tüm doğrulama Windows Server sanal makinelerinde. Windows 10/11 istemci, normal kullanıcı, Türkçe Windows ve gerçek UAC penceresi denenmedi. İlk gerçek denemeyi önemsiz bir programla yapın.
3. **Program güncellemeleri geri alınamaz.** Eski sürüme dönüş yok; plan penceresi bunu söyler.
4. **İlerleme yüzdesi yok.** WinGet güvenilir ilerleme vermediği için belirsiz çubuk gösterilir. "İndiriliyor / Yükleniyor" ayrımı çıktıdaki indirme adresine bakılarak yapılır; bazı paketlerde yalnızca "Yükleniyor" görünür.
5. **Güncelleme merkezinde eksikler:** program ikonu, yayıncı, dosya boyutu, "güvenlik güncellemesi" sayacı (doğrulanamadığı için gösterilmiyor), sürüm sabitleme, ayrıntı penceresi. WinGet'in kendi sabitlemeleri (pin) zaten listeye girmez.
6. **Windows Update ve sürücüler yalnızca listelenir**; kurulmaz (Alpha.6).
7. **Kullanımda olan program** güncellenemezse "Başarısız · program kullanımda" olur; program kendiliğinden kapatılmaz.
8. **Kurulum süresi sınırı 60 dk.** Aşılırsa sonuç "Bilinmiyor" olur; kurulum öldürülmez, arka planda sürebilir.
9. **Standart kullanıcıda** her kurulum kendi yönetici iznini ister (yardımcı motor bilerek kullanılmaz).
10. **Yardımcı motor imza doğrulamıyor** (sertifika yok); yalnızca aynı dosya yolundan başlatılan arayüze hizmet eder.
11. **Özel bellek** ilk dakikalarda yaklaşık 60 → 95 MB'ye çıkıp sabitleniyor (30 dakikalık testte sonrasında artış yok). 2 ve 8 saatlik testler yapılmadı.
12. **Analiz ayrı süreçte** çalıştığı için her analiz yaklaşık 3 sn sürer ve kısa süreli ikinci bir süreç görünür.
13. **Sıcaklık ve fan yok** (araştırma: RESEARCH-SENSORS.md).
14. **Fiziksel fare, Tab sırası, ekran okuyucu, yüksek DPI, ARM64** denenmedi.
15. **Otomatik güncelleme yok**; yeni sürüm elle kurulur (bkz. RELEASE-CHANNELS.md).
