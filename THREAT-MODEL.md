# Tehdit modeli — MC Admin Broker ve işlem motoru (PRO 2.0.0-alpha.5)

## Korunan şey
Yönetici yetkisi. Arayüz normal kullanıcı haklarıyla çalışır; yalnızca kullanıcı bir işlemi onayladığında, o işlem grubu için yükseltilmiş bir yardımcı süreç (broker) başlatılır. Amaç: bu yardımcı, kullanıcının onayladığı işten **fazlasını** hiç kimseye yaptıramasın.

## Güven sınırları
| Sınır | Açıklama |
|---|---|
| Windows onay penceresi (UAC) | Yükseltmenin tek kapısı. Kullanıcı "Hayır" derse hiçbir şey çalışmaz. |
| Arayüz ↔ yardımcı kanal | Rastgele adlı, tek bağlantılık, yalnızca geçerli kullanıcıya açık adlandırılmış kanal. |
| Yardımcının kabul ettiği istekler | Sabit işlem türü listesi (şu an: `ping`, `winget.upgrade`). Parametreler kalıpla doğrulanır. |

## Kapsam dışı (açıkça)
- **Aynı kullanıcı olarak zaten çalışan kötü amaçlı yazılım.** Böyle bir yazılım arayüzün kendisini sürebilir ya da kullanıcıyı kandırıp UAC'yi onaylatabilir; bu, Windows'taki her yönetici aracının ortak sınırıdır. Bu durumda bile yardımcı yalnızca tipli işlemleri (şu an: bilinen kaynaktan, tam kimlikle paket güncelleme) yapar; serbest komut çalıştırmaz.
- Yönetici haklarına zaten sahip saldırgan.
- WinGet deposundaki bir paketin kendisinin kötü amaçlı olması (WinGet'in özet denetimi ve Microsoft'un depo incelemesi dışında ek denetim yapılmıyor).

## Tehditler ve önlemler
| # | Tehdit | Önlem | Kanıt |
|---|---|---|---|
| T1 | Başka bir süreç yardımcıya bağlanıp emir verir | Kanalı arayüz açar; bağlanan sürecin kimliği başlatılan yardımcının kimliğiyle karşılaştırılır; tek kullanımlık belirteç sabit süreli karşılaştırılır | `BROKERTEST.txt`: "unexpected process id", "wrong one-time token" |
| T2 | Başka bir program yardımcıyı kendi kanalına bağlatıp kullanır | Yardımcı, kanalın sunucu sürecinin **kendi dosyasının başka bir kopyası** olduğunu denetler; değilse 12 koduyla çıkar | CI: PowerShell'in açtığı kanala karşı başlatılan yardımcı 12 ile çıkıyor |
| T3 | Başka bir Windows kullanıcısı kanalı açar | Kanal erişim listesi tek satır: geçerli kullanıcıya izin | `BROKERTEST.txt` (liste okunup doğrulanıyor). İkinci kullanıcıyla gerçek deneme: **yapılmadı** |
| T4 | Komut enjeksiyonu (paket kimliği, sürüm, kaynak içinde) | Kimlik/sürüm katı kalıp; kaynak izin listesi (`winget`, `msstore`); argümanlar kabuk dizesi değil argüman listesi olarak verilir; fazladan anahtar reddedilir | Birim testleri + `BROKERTEST.txt` (9 düşmanca istek gerçek yardımcıya gönderildi) |
| T5 | Bilinmeyen işlem türü ("shell.run", "powershell") | Sabit liste; gerisi `unknown-operation` | Aynı |
| T6 | İsteğin yeniden gönderilmesi (replay) | İstek kimliği tek kullanımlık; sıra numarası hep artmak zorunda | Aynı |
| T7 | Aşırı büyük / bozuk mesajla yardımcıyı çökertme ya da bellek tüketme | 64 KB sınırı gövde okunmadan önce denetlenir; bozuk mesajda yardımcı hizmeti keser ve çıkar; oturum başına 500 istek sınırı | Birim testleri + `BROKERTEST.txt` |
| T8 | Yardımcının arka planda yükseltilmiş kalması | Hizmet değildir; tek oturuma bağlıdır; kanal kapanınca çıkar; arayüz kapanırken sonlandırılır | `BROKERTEST.txt` ("helper exits") |
| T9 | Ayrıcalıklı süreçte güvensiz dosya yolu / symlink / junction | Alpha.5'teki işlemler dosya yolu **almaz**. Yardımcı diske yazmaz; geçmiş kaydını yükseltilmemiş arayüz, kullanıcının kendi klasörüne yazar | Tasarım gereği. Dosya yolu alan ilk işlem (Alpha.6 sürücü yedeği) için reparse-point denetimi şarttır |
| T10 | Onaysız işlem | Onay bayrağı olmayan işlem çalıştırılmaz ve kaydedilmez | Birim testi + `OPTEST-*.txt` |
| T11 | Aynı işlemin iki kez çalışması | Bitmiş ya da başlamış işlem kimliği yeniden çalıştırılmaz; aynı paket aynı anda iki kez planlanamaz; süreçler arası kilit | Birim testleri + `OPTEST-*.txt` |
| T12 | Kayıt tutulamayan işlem | Kayıt yazılamıyorsa işlem başlatılmaz | Birim testi |
| T13 | Sahte/yanlış sürümde yardımcı | El sıkışmada sürüm eşitliği. **İmza doğrulaması henüz yok** (sertifika yok); eklenince T2'deki yol denetimine yayıncı denetimi eklenecek | Kısmi |
| T14 | Standart kullanıcı + başka yönetici hesabıyla yükseltme (yanlış profile kurulum) | Yardımcı yalnızca "yükseltilmemiş yönetici" belirtecinde kullanılır; standart kullanıcıda WinGet doğrudan çalışır | Kod yolu var; standart kullanıcıyla **denenmedi** |
| T15 | Kayıtlarda gizli bilgi | Kayıt yalnızca paket kimliği, sürüm, durum, hata kodu içerir; parola/anahtar/dosya yolu yok | Birim testi (kullanıcı adı bile yok) |

## Bilinen açık noktalar
1. Kod imzası yok: yardımcı, aynı klasördeki dosyanın değiştirilmediğini doğrulayamaz. Program yazılabilir bir klasöre (taşınabilir sürüm, kullanıcı başına kurulum) konduğunda aynı kullanıcı dosyayı değiştirebilir. Bu, kapsam dışı sayılan "aynı kullanıcı" sınıfıdır ama imza gelince kapatılacak.
2. Gerçek UAC reddi, ikinci kullanıcı ve standart kullanıcı senaryoları gerçek makinede denenmedi.
3. Yardımcı argümanları (kanal adı, belirteç) komut satırında görünür; aynı kullanıcının süreçleri okuyabilir. Belirteç tek kullanımlıktır ve bağlanan sürecin kimliği ayrıca denetlenir.
