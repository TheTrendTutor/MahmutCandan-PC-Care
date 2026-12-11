# Değişiklik günlüğü

## PRO 2.0.0-alpha.5.1 — 2026-12-11 (dev/v2.0, derleme 5cf6031)
İlk gerçek bilgisayar denemesi (Monster ABRA A7 V15.4, Windows 11 Pro) ve orada bulunanlar.

**Gerçek donanımda doğrulananlar:** teslimat betiği, izole analiz (kapsam 12/12), cihaz türü, DXGI ile ekran kartı belleği (RTX 3050: 3,9 GB ayrılmış), gerçek pil (tasarım 52,5 Wh, tam 46,6 Wh, sağlık %89), güvenlik sayfası, yeniden başlatma durumu.

**Gerçek donanımda bulunan ve düzeltilen hatalar**
- Sağlık puanı Google Drive sanal birimini (%3 boş) gerçek disk sanıp puanı düşürüyordu. Bulut ve sanal birimler artık puana katılmıyor ve listede işaretleniyor.
- Etkin güç planı "Bilinmiyor" çıkıyordu; artık yönetici yetkisi gerektirmeyen güç API'sinden okunuyor.
- "Özel bilgileri gizle" kutusu yalnızca dışa aktarmayı etkiliyordu; seri numarası ekranda görünüyordu. Artık ekranda da gizliyor.
- Anakart satırındaki "Not Applicable" gibi üretici dolgu metinleri gösterilmiyor.
- Hypervisor çalışırken "Sanallaştırma: Hayır" yazıyordu; artık "Evet (hypervisor kullanıyor)".
- "Azami frekans" etiketi yanlıştı; değer temel frekanstır.
- Hakkında sayfası hâlâ "yalnızca salt okunur" diyordu.

**Yeni**
- **Windows lisansı** (Güvenlik sayfası): Windows'un kendi orijinallik doğrulaması, etkinleştirme durumu, lisans türü (OEM / perakende / toplu), kalıcı mı süreli mi, anahtarın yalnızca son 5 hanesi, BIOS'a gömülü üretici anahtarı var mı, varsa KMS sunucusu. Etkinleştirme yapmaz, lisansı değiştirmez.
- **Çökme geçmişi** sayfası: son 90 günün mavi ekranları ve beklenmedik kapanmaları, durdurma kodu ve ilk bakılacak yer.
- **Başlangıç programları** sayfası: Windows ile başlayan programlar ve Görev Yöneticisi'ndeki açık/kapalı durumu (salt okunur).

**Testler:** 166 → 208 birim testi; 15 sayfa, 45 görüntü; düğme testi 141 basış 0 hata; gerçek güncelleme, yardımcı motor ve izolasyon testleri yeniden geçti. Dayanıklılık testi bir sorunu yakaladı (yavaş lisans sorgusu sayfaları canlı tutuyordu); sorgu 10 dakika önbelleğe alındı.

## PRO 2.0.0-alpha.5 — 2026-12-11 (dev/v2.0)
Program artık yalnızca okumuyor: seçilen programları gerçekten güncelliyor. Bunun için ortak bir işlem motoru, işlem geçmişi ve yükseltilmiş yardımcı motor (MC Admin Broker) eklendi.

**Yeni**
- **İşlem motoru:** plan → onay → kayıt → (gerekirse yetki) → yürütme → sonucu yeniden okuyup doğrulama. 16 işlem durumu. Kurulum "başarılı" kodu döndürse bile sürüm değişmediyse işlem **başarısız** sayılır.
- **Gerçek program güncelleme (WinGet):** tekli ve toplu. Her paket tek tek, seçilen sürüme güncellenir; `--all` hiç kullanılmaz. Paket sözleşmeleri ayrıca sorulur. Bir paketin hatası kuyruğu durdurmaz. Güvenli iptal: çalışan kurulum biter, sıradakiler başlamaz. Başarısızları yeniden dene. Hariç tutma listesi.
- **MC Admin Broker:** arayüz normal haklarla çalışır; toplu güncelleme için tek Windows onayıyla yükseltilmiş yardımcı başlar, işi bitince kapanır. Yalnızca tipli, doğrulanmış istekleri kabul eder; genel komut çalıştırma yoktur.
- **İşlem geçmişi sayfası:** her işlem, önceki/sonraki sürüm, sonuç, süre, hata açıklaması. Program işlem sırasında kapanırsa sonraki açılışta yarım işlemler işaretlenir ve gerçek durum okunur; hiçbir işlem kendiliğinden yeniden çalıştırılmaz.
- **Yeni güncelleme merkezi:** özet kartları, seçim kutuları, satır başına Güncelle / Hariç tut, işlem durumu, belirsiz ilerleme çubuğu (WinGet gerçek yüzde vermediği için uydurma yüzde yok).

**Alpha.4'ten kalanlar**
- **Analiz ayrı süreçte:** yanıt vermeyen bir Windows sorgusu artık gerçekten durdurulabiliyor (süreç sonlandırılır). Süre sınırı 150 → 90 sn. Aynı bölüm iki kez üst üste takılırsa 10 dakika atlanır ve ana ekranda belirtilir. Aynı anda en çok 3 WMI sorgusu.
- **Yeniden başlatma durumu** beş ayrı yanıt: Windows güncellemesi / kurulum / yalnızca bekleyen dosya işlemleri (zorunlu değil) / gereksinim yok / doğrulanamadı.
- **Kaynak ölçümü:** özel bellek, çalışma kümesi, yönetilen yığın, tutamaç, GDI, USER, iş parçacığı, görsel nesne, dinleyici ve canlı sayfa ayrı ayrı ölçülüyor; 30 dakikalık uzun test ayrı bir iş olarak çalışıyor.
- Denetim takibinde bulgu sayımı düzeltildi (18 bulgu: 10 doğrulandı, 3 kısmen, 4 test bekliyor, 1 kanıtlanamıyor).

**Düzeltilen hatalar (testlerin yakaladığı)**
- Bir güncellemeden sonra satır düğmeleri devre dışı kalıyordu (düğme testi yakaladı).
- Bölümler çalışan süreçten boş dönüyordu (birim testi yakaladı).
- Boş tabloda "CSV kaydet" hiçbir şey yapmıyordu; artık nedenini söylüyor.

**Testler:** 97 → 166 birim testi; gerçek güncelleme testi (doğrudan ve yardımcı üzerinden), yardımcıya saldırı testi (24 denetim), izolasyon testi (12 denetim).

## PRO 2.0.0-alpha.4 — 2026-12-11 (dev/v2.0)
ChatGPT'nin alpha.3 kaynak denetiminin Parti 1 (kritik) ve Parti 2 (kaynak kodu) bulguları. Hâlâ yalnızca salt okunur; kurma/güncelleme/ayar değiştirme Alpha.5 ve sonrasının işi.

**Derleme ve teslimat**
- CI'da `continue-on-error` kalmadı. Derleme, birim testi, sayfa testi, düğme testi, dayanıklılık testi ve paket kontrollerinden biri bozulursa iş kırmızı olur; paketler yalnızca hepsi geçince yayımlanır.
- Ekran görüntüsü kipi artık zaman aşımı ya da sayfa hatasında sıfır dışı kodla çıkar; hatalı koşu "ok" dosyası bırakamaz.
- Her sürüm kendi dalına yayımlanır (`build-<sürüm>`); bir önceki sürümün paketleri silinmez.
- Paket raporunda tam commit kimliği, çalışılan Windows sürümü ve Windows'un kendi imza doğrulama sonucu yer alır. İmzasız paketler "UNSIGNED DEVELOPMENT BUILD" olarak etiketlenir; Hakkında sayfası da bunu gösterir.
- `BIRLESTIR.bat` yeniden yazıldı: parçaları tek tek arar, geçici dosyaya birleştirir, SHA-256 tutmazsa hedefe dokunmaz, parçaları silmeden önce sorar, hata koduyla çıkar.
- İkinci işletim sistemi: Windows Server 2022 (Windows 10 21H2 çekirdeği) üzerinde derleme, birim testleri, sayfa ve düğme testi.

**Doğruluk**
- Güncelleme taraması her kaynağın (WinGet, Windows Update) sonucunu ayrı gösterir. "Güncelleme yok", "WinGet yok", "WinGet reddetti" ve "sorgu bozuldu" farklı durumlardır. WinGet çıkış kodu denetlenir.
- WinGet kaynak sözleşmeleri artık sorulmadan kabul edilmez; ilk taramadan önce onay istenir, yalnızca "Evet" hatırlanır.
- Windows Update aramasının sonuç kodu ve uyarıları denetlenir; arama 180 saniyeyle sınırlıdır; her güncellemenin kimliği ve revizyonu saklanır.
- Sağlık puanı: antivirüs korumasının çalıştığı doğrulanamıyorsa güvenlik puanı verilmez (eskiden 100 çıkabiliyordu). Üçüncü taraf antivirüs, Windows Güvenlik Merkezi "etkin" diyorsa sayılır. Her puan kartında veri kapsamı yazar. Kritik bulgu varken genel puan en fazla 64 olur.
- Pil: "pil yok" ile "okunamadı" ayrıldı; iki pilli cihazlarda değerler pil kimliğine göre eşleştirilir.
- Bekleyen yeniden başlatma: okunamazsa "Bilinmiyor" (eskiden "Hayır").
- Ekran kartı belleği önce DirectX'ten (DXGI) okunur: 4 GB üstü doğru, ayrılmış ve paylaşılan bellek ayrı.
- Kurulu programlar adına göre birleştirilmez; her kayıt kendi konumu ve mimarisiyle (32/64 bit) ayrı satırdır. Okunamayan kayıt sayısı bildirilir.
- Canlı kartlar: okuma bozulursa eski sayı ekranda kalmaz. Ağ hızı bağdaştırıcı değişince, sayaç geri gidince ve uyku sonrası sıfırdan ölçer.

**Kararlılık**
- Tema/dil değişiminde eski sayfalar olay aboneliklerini ve zamanlayıcılarını bırakır (bellek sızıntısı giderildi).
- Akıllı analiz hata verirse uygulama "analiz ediliyor"da takılmaz; hata ana ekranda görünür, toplam süre sınırı 150 saniyedir.
- "Sistem" teması Windows'un açık/koyu değişimini anında izler. Ayar dosyası geçici dosya üzerinden yazılır; yazılamazsa uyarı gösterilir.

**Arayüz**
- MC logosu büyütüldü (44 → 60). Kaydırma çubukları temayı izliyor. Menü altındaki sürüm yazısı derlemeden okunuyor.

**Testler**
- 57 → 97 birim testi. Yeni: gerçek pencerede her düğmeye basan test (48 basış) ve dayanıklılık testi (100 tema, 100 dil, 700 sayfa geçişi).

## PRO 2.0.0-alpha.3 — 2026-12-11 (dev/v2.0)
- Uygulama ikonu, kurulum ikonu ve menüdeki logo Mahmut Candan'ın kişisel MC logosuyla değiştirildi. Başka değişiklik yok.

## PRO 2.0.0-alpha.2 — 2026-12-11 (dev/v2.0)
Bağımsız denetimin P0/P1 bulguları ve ilk P2 adımı. Hâlâ yalnızca salt okunur.

**Dağıtım**
- .NET gerektirmeyen tek dosya portable EXE ve kurulum paketi (kullanıcı başına kurulum, yönetici izni istemez).
- Çözüm dosyası, kaynak ZIP, SHA-256 dökümü. İmza yok.

**Sağlamlaştırma**
- WMI sorgularına zaman sınırı.
- Eksik değerin nedeni ayrılıyor: Bilinmiyor / Yönetici yetkisi gerekli / Desteklenmiyor.
- Yeterli veri okunamazsa sağlık puanı yerine "Hesaplanamadı".
- Pil: "prize takılı" ile "şarj oluyor" ayrıldı; Windows'un kalan süre tahmini eklendi.
- Ağ hızında VPN ve sanal adaptörler artık iki kez sayılmıyor.
- CSV dışa aktarmada formül enjeksiyonu engellendi.
- Ekran kartı belleği donanım kimliğiyle eşleştiriliyor.
- Güvenlik: Defender kapalı / başka antivirüs / okunamadı ayrımı, kayıtlı antivirüsler, güvenlik duvarı profilleri ayrı, UAC, Uzak Masaüstü, BitLocker.

**Yeni sayfalar (hepsi gerçek veri, salt okunur)**
- Tüm güncellemeler: Windows Update ve WinGet'in sunduğu güncellemeler (yalnızca liste).
- Sürücüler: kurulu sürücüler, imza durumu, sorun bildiren aygıtlar ve hata kodu açıklamaları.
- Programlar, Pil ve enerji, Depolama, Ağ ve internet, Güvenlik.

**Arayüz**
- Kategorili sol menü ve ikonlar, arama kutusu, koyu/açık/sistem teması, TR/EN düğmesi, uygulama ikonu.
- Tablolarda filtre ve CSV; kartlarda filtre ve panoya (maskeli) kopyalama.

## PRO 2.0.0-alpha.1 — 2026-12-11 (dev/v2.0 dalında)
Yeni C#/.NET 10/WPF uygulamasının ilk çalışan sürümü. Yalnızca salt okunur; sistemde hiçbir şeyi değiştirmez.

- Ana ekran: genel sağlık puanı, güvenlik/performans/donanım/kararlılık alt puanları, veri kapsamı, bulgular, bilgisayar kimlik kartı, canlı işlemci/bellek/ağ.
- Bilgisayarım: 11 bölümlük donanım ve sistem envanteri; HTML, JSON, CSV, TXT dışa aktarma; özel bilgileri gizleme.
- Canlı izleme, Windows araçları (22 araç), Hakkında.
- Türkçe ve İngilizce.

## 1.6 — 2026-12-11 (dev/v1.6 dalında, main'e alınmadı)
Güvenlik ve doğruluk sürümü. Yeni özellik yok; mevcut 24 düğmenin hepsi duruyor.

- **Güncelleme:** Program artık kendini indirip değiştirmiyor. Yalnızca yeni sürüm olduğunu bildirir ve resmi sayfayı açmayı sorar. İmzalı güncelleme 2.0 ile gelecek.
- **Temizlik:** Yalnızca o anki kullanıcının profili temizlenir. Junction/symlink izlenmez ve silinmez. Yalnızca izin listesindeki klasörlerde çalışır.
- **Temizlik:** Windows güncelleme kurarken ya da yeniden başlatma beklerken güncelleme önbelleği silinmez. `wuauserv` ve `bits` servisleri önceki durumlarına döner.
- **Temizlik:** Çökme dökümleri ve hata raporları varsayılan olarak korunur. Silmek için ayrı onay kutusu var; son 30 günün dökümleri o zaman da saklanır.
- **Virüs taraması:** Sonuç Defender'dan okunamazsa "temiz" denmez, "doğrulanamadı" denir. Tehdit kaldırma sonucu yeniden sorgulanır.
- **Sağlık puanı:** Okunamayan değerler "bilinmiyor" olarak gösterilir ve puana katılmaz. Veri kapsamı satırı eklendi.
- **İşlem sonucu:** Başarısız ya da durdurulmuş işlem artık "Bitti" görünmez. Uyarı ve sorun içeren işlemler ayrı etiketlenir.
- **Program güncelleme:** Önce liste çıkar, kullanıcı güncellenecekleri seçer. Her paketin sonucu ayrı raporlanır.
- **Ağ onarımı:** Önce mevcut IP/DNS ayarları dosyaya kaydedilir. Her komutun çıkış kodu ayrı gösterilir.
- **Geri yükleme noktası:** Oluşturulamazsa açık uyarı verilir.
- **Çökme teşhisi:** Olay günlüğü sorgusu hata verince teşhisin tamamı çökmüyor (CI'da bulundu).
- **Yeni altyapı:** Tek kopya çalışma, diske işlem günlüğü, yarıda kalan işlem uyarısı, otomatik testler.

## 1.5 — 2026-12-11 (yayınlanmadı)
Her şeyi güncelle, popüler program kurma, sağlık karnesi, büyük dosyalar, internet onarımı, pil raporu, format öncesi yedek.

## 1.4 — 2026-12-11 (yayınlanmadı)
Çökme teşhisi, winget ve Windows Update düğmeleri.

## 1.3 — 2026-10-27
main dalındaki yayınlanmış sürüm.
