# Güvenlik

- Program yönetici yetkisiyle çalışır; bu yüzden kendi kendine kod indirip çalıştırmaz (v1.6+).
- İnternete yalnızca şunlar için çıkar: sürüm numarası kontrolü (GitHub), winget, Windows Update, Defender tanımları.
- Telemetri yoktur. Hiçbir dosya ya da bilgi üçüncü taraf sunucuya gönderilmez.
- Temizlik yalnızca izin listesindeki klasörlerde, yalnızca o anki kullanıcı için çalışır; junction ve symlink izlenmez.
- Kişisel belgeler, şifreler, çerezler ve tarayıcı profilleri silinmez.
- Güvenlik yazılımları kapatılmaz.
- İşlem günlüğü: `%ProgramData%\MahmutCandan PC Care\logs`.

Güvenlik açığı bildirimi: GitHub deposunda "Issues".
