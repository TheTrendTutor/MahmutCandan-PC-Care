# Güvenlik

- Program yönetici yetkisiyle çalışır; bu yüzden kendi kendine kod indirip çalıştırmaz (v1.6+).
- İnternete yalnızca şunlar için çıkar: sürüm numarası kontrolü (GitHub), winget, Windows Update, Defender tanımları.
- Telemetri yoktur. Hiçbir dosya ya da bilgi üçüncü taraf sunucuya gönderilmez.
- Temizlik yalnızca izin listesindeki klasörlerde, yalnızca o anki kullanıcı için çalışır; junction ve symlink izlenmez.
- Kişisel belgeler, şifreler, çerezler ve tarayıcı profilleri silinmez.
- Güvenlik yazılımları kapatılmaz.
- İşlem günlüğü: `%ProgramData%\MahmutCandan PC Care\logs`.

Güvenlik açığı bildirimi: GitHub deposunda "Issues".

## PRO 2.0 alfa
- Arayüz her zaman normal kullanıcı yetkisiyle çalışır (`asInvoker`). Yönetici yardımcı süreci henüz yok; bu yüzden sistemde değişiklik yapan hiçbir işlem de yok.
- Başlatılan tek dış program `winget upgrade` (yalnızca listeleme) ve Windows araçları sayfasındaki sabit listedir.
- Çekirdek sürücüsü yüklenmez.
- Kendini güncelleme yoktur.
- **İmza durumu: imzasız.** Kod imzalama sertifikası sağlanınca CI'a imzalama adımı eklenecek; o zamana kadar her paketin SHA-256 değeri `SHA256SUMS.txt` içindedir.
- Raporlar ve panoya kopyalama varsayılan olarak seri numarası, bilgisayar adı, MAC, IP, ağ geçidi, DNS ve proxy adresini gizler.

## PRO alpha.4
- Arayüz yönetici olarak çalışmaz; sistemde hiçbir şeyi değiştirmez. Yazdığı tek dosya kendi ayar dosyasıdır (tema, dil, WinGet onayı).
- WinGet kaynak sözleşmeleri kullanıcı "Evet" demeden kabul edilmez. Microsoft Store kaynağı çalışmak için 2 harfli bölge kodunu Microsoft'a gönderir; onay penceresi bunu söyler.
- Genel amaçlı komut çalıştırma yoktur. Dışarıda başlatılan tek şeyler: sabit argümanlı `winget upgrade` (yalnızca listeleme) ve 22 girdilik sabit Windows aracı listesi.
- Çekirdek sürücüsü yüklenmez (WinRing0, PawnIO dahil).
- Paketler imzasızdır ve öyle etiketlenir; depoda sertifika ya da anahtar yoktur.
- Test kipleri kullanıcının ayar dosyasını okumaz ve değiştirmez.

## PRO alpha.5
- Program artık sistemde değişiklik yapabilir: **yalnızca** kullanıcının seçip onayladığı programları WinGet ile günceller. Başka hiçbir değişiklik türü yoktur.
- Yönetici yetkisi yalnızca onaylanan işlem grubu süresince, ayrı bir yardımcı süreçte kullanılır; arka planda yükseltilmiş hizmet kalmaz.
- Yardımcı yalnızca iki tipli isteği tanır (`ping`, `winget.upgrade`); parametreler kalıpla doğrulanır; serbest komut, betik ya da dosya yolu kabul edilmez. Ayrıntı ve test kanıtları: THREAT-MODEL.md.
- Kaynak ve paket sözleşmeleri kullanıcıya sorulmadan kabul edilmez.
- İşlem kaydı kullanıcının kendi klasöründedir; parola, anahtar, kullanıcı adı ya da dosya yolu içermez.
- Kayıt defteri girdileri (ör. bekleyen dosya işlemleri) yalnızca okunur; hiçbiri silinmez.
- Güvenlik yazılımlarına dokunulmaz; çekirdek sürücüsü yüklenmez.
