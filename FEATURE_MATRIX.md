# Özellik matrisi

Durumlar: **Var** (çalışıyor ve test edildi) · **Kısmi** · **Yok**. Rakip sütunları RESEARCH.md'deki araştırma yapılınca eklenecek.

| § | Modül | v1.6 (BAT) | PRO 2.0 alfa | Not |
|---|---|---|---|---|
| 2 | Bilgisayarım | Kısmi | Kısmi | Bilgisayar, anakart/BIOS, işlemci, ekran kartı, RAM modülleri, diskler, monitör, ağ, pil, Windows, güvenlik. Yok: komut setleri, RAM zamanlamaları, SMART ayrıntısı, garanti, PDF |
| 3 | Sürücü merkezi | Kısmi (yedek) | Yok | |
| 4 | Güncelleme merkezi | Var (seçmeli) | Yok | |
| 5 | Program yöneticisi | Kısmi (32 programlık kurulum) | Yok | |
| 6 | Pil | Kısmi (rapor, sağlık) | Kısmi (kapasite, sağlık, döngü) | |
| 7 | Sıcaklık ve fan | Yok | Yok | Sürücü kararı bekliyor |
| 8 | Canlı izleme | Yok | Kısmi (işlemci, bellek, ağ; son 2 dk) | |
| 9 | Görev yöneticisi | Yok | Yok | |
| 10–11 | Windows ayarları, iyileştirmeler | Kısmi (güç planı, DNS) | Yok | |
| 14 | Depolama | Kısmi (temizlik, büyük dosyalar) | Kısmi (disk ve birim bilgisi) | |
| 16 | Ağ | Kısmi (onarım) | Kısmi (bağdaştırıcılar, canlı hız) | |
| 22 | Başlangıç | Kısmi (iz kontrolü) | Yok | |
| 23 | Güvenlik | Var (tarama, iz kontrolü) | Kısmi (durum ve puan) | |
| 25 | Onarım | Var (DISM, SFC) | Yok | |
| 26–27 | Kara kutu, akıllı doktor | Kısmi (çökme teşhisi) | Kısmi (beklenmedik kapanma sayısı) | |
| 29 | Yedekleme | Kısmi (sürücü, program listesi) | Yok | |
| 32 | Windows araçları | Yok | Var (22 araç) | |
| 37 | Geri alma merkezi | Yok | Yok | Faz 3'ün ön şartı |
| 39 | Rapor | Var (metin) | Var (HTML, JSON, CSV, TXT; gizleme seçenekli) | |
| 40–41 | Ana ekran, menü | — | Kısmi (genel puan, 4 alt puan, kimlik kartı, canlı kartlar, bulgular) | |
| 44 | Dil | TR, EN | TR, EN | |

Tabloda olmayan bölümler (12, 13, 15, 17–21, 24, 28, 30, 31, 33–36, 38) hiçbir sürümde yok.

## alpha.2 güncellemesi
| § | Modül | PRO 2.0 alfa 2 |
|---|---|---|
| 2 | Bilgisayarım | Kısmi (+ eksik değer nedeni, GPU belleği eşleştirme) |
| 3 | Sürücü merkezi | Kısmi: envanter, imza, sorunlu aygıt. Güncelleme/yedek/geri dönüş yok |
| 4 | Güncelleme merkezi | Kısmi: Windows Update + WinGet listesi. Kurulum yok |
| 5 | Program yöneticisi | Kısmi: kurulu program listesi. Kurma/kaldırma yok |
| 6 | Pil ve enerji | Kısmi: durum, kalan süre tahmini, sağlık, döngü, güç planı |
| 14 | Depolama | Kısmi: diskler, sağlık, birimler, BitLocker |
| 16 | Ağ | Kısmi: bağdaştırıcılar, adresler, proxy, canlı hız |
| 23 | Güvenlik | Kısmi: 11 durum satırı, salt okunur |
| 40–41 | Ana ekran, menü | Kısmi: kategorili menü, ikonlar, arama, tema |
| 44 | Uluslararası | TR/EN, koyu/açık/sistem tema, kurulum paketi, portable |

## alpha.4 güncellemesi
Yeni modül yok; mevcut modüller doğruluk ve dürüstlük açısından düzeltildi. Değişenler:
| § | Modül | Değişiklik |
|---|---|---|
| 2 | Bilgisayarım | Ekran kartı belleği DirectX'ten (ayrılmış / paylaşılan ayrı) |
| 4 | Güncelleme merkezi | Kaynak başına durum, WinGet onayı, sonuç kodları, güncelleme kimlikleri. Kurulum hâlâ yok (Alpha.5) |
| 5 | Program yöneticisi | Mimari sütunu, kayıt başına satır. Kurma/kaldırma hâlâ yok |
| 6 | Pil | Çift pil, "yok" / "okunamadı" ayrımı |
| 23 | Güvenlik | "Antivirüs koruması" satırı: etkin mi, kim söylüyor |
| 40 | Ana ekran | Kart başına veri kapsamı, kritik bulgu sınırı, analiz hatası gösterimi |
| 44 | Arayüz | Büyük logo, temalı kaydırma çubukları, canlı sistem teması |

## alpha.5 güncellemesi
| § | Modül | Durum |
|---|---|---|
| 4 | Güncelleme merkezi | **Program güncelleme çalışıyor** (WinGet; tekli, toplu, kuyruk, doğrulama, yeniden deneme, iptal, hariç tutma). Windows Update ve sürücü kurulumu yok |
| 5 | Program yöneticisi | Güncelleme var; kurma ve kaldırma yok |
| 10 | Geri alma merkezi | Kısmi: işlem geçmişi ve çökme sonrası kurtarma. Geri alınabilir işlem türü henüz yok |
| — | Yönetici yardımcı motoru | Var (iki tipli işlem) |
| — | İzole analiz | Var |
| 7 | Sıcaklık / fan | Yok; araştırma tamam (RESEARCH-SENSORS.md) |

47 bölümün geri kalanı alpha.4'teki durumundadır.
