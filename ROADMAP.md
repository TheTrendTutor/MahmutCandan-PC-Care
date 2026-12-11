# Yol haritası — MahmutCandan PC Care PRO

Sıra: güvenlik ve mevcut işlevlerin korunması → doğruluk → kullanıcı deneyimi → performans → yeni özellik.
Bölüm numaraları "Ultimate System Control Center" görev metnine aittir.

| Faz | İçerik | Durum |
|---|---|---|
| 0 | BAT sürümü güvenlik düzeltmeleri (v1.6), otomatik test altyapısı | Tamamlandı, main'e alınmadı |
| 1 | PRO temeli: çekirdek kütüphane, WPF kabuk, sağlık puanı, Bilgisayarım (§2), temel canlı izleme (§8), Windows araçları (§32), rapor dışa aktarma | Alfa hazır (yalnızca salt okunur) |
| 2 | Salt okunur derinlik: güvenlik denetimi (§23), başlangıç envanteri (§22), sürücü envanteri (§3 listeleme), depolama analizi (§14), ağ teşhisi (§16), pil (§6), kara kutu ve akıllı doktor (§26, §27), bağlı cihazlar (§19), teknik servis raporu (§39) | Başlamadı |
| 3 | Yönetici yardımcı motoru + Geri Alma Merkezi (§37), ardından ilk değişiklik yapan işlemler: temizlik (v1.6'dan taşınır), güncelleme merkezi (§4), program yöneticisi (§5), başlangıç yönetimi, onarım (§25), yedekleme (§29) | Başlamadı |
| 4 | Sensörler (§7, sürücü kararı sonrası), sürücü güncelleme (§3, yalnızca Windows Update), Windows ayarları ve iyileştirmeler (§10, §11), profiller (§21), otomasyon (§34), bildirimler (§36), widget (§35) | Başlamadı |
| 5 | Performans laboratuvarı (§12), oyun (§13), ekran ve ses (§17, §18), dosya araçları (§15), üretkenlik (§33), lisans (§31), kurulum merkezi (§30), karşılaştırma (§38); kurulum paketi, kod imzası, imzalı güncelleme, ARM64 | Başlamadı |

## Faz 3'ün önce gelmesinin şartı
Değişiklik yapan hiçbir işlem, Geri Alma Merkezi ve tipli komut sözleşmesi hazır olmadan PRO'ya eklenmez. O zamana kadar bakım işlemleri v1.6'da kalır.

## Sınırlı tutulmasını önerdiğim maddeler
| Madde | Öneri | Gerekçe |
|---|---|---|
| Fan kontrolü ve fan eğrileri (§7) | İlk sürümlerde yok | Donanıma yazma; yanlış değer donanıma zarar verebilir |
| Sıcaklık/fan sensörleri (§7) | Güvenli sürücü seçilene kadar yalnızca Windows'un verdiği değerler | Bkz. DRIVER-SAFETY.md |
| Üçüncü taraf sürücü kaynakları (§3) | Hiç yok; yalnızca Windows Update ve üretici sayfasına bağlantı | Yanlış sürücü sistemi açılmaz hâle getirebilir |
| BIOS/firmware güncelleme | Yalnızca kontrol ve üretici sayfası | Geri alınamaz |
| Oyun içi FPS katmanı (§13) | Yok | Süreçlere kod enjekte etmek anti-cheat ile çakışır |
| Kıyaslama testleri (§12) | Basit, kısa ölçümler; Cinebench/Geekbench ile yarışma yok | Yanıltıcı puan üretme riski |
| PowerToys benzeri araçlar (§33) | Yeniden yazmak yerine kurulum ve başlatma | Microsoft'un ücretsiz aracı zaten var |
| Yerel ağ cihaz keşfi (§16) | En sona | Ağ taraması bazı ağlarda güvenlik alarmı üretir |
