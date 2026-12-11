# Sürüm kanalları

| Kanal | Kimin için | Nerede | Otomatik güncelleme |
|---|---|---|---|
| Stable | Tüm kullanıcılar | `main` dalı (BAT 1.3) | Var (yalnızca 1.3'ün kendi mekanizması) |
| Beta | Gönüllü denemeciler | henüz yok | Yok |
| Alpha | Geliştirme ve test | `build-<sürüm>` dalları (PRO alpha.3 → `builds`, alpha.4, alpha.5) | Yok |
| Development | Deneysel | `dev/*` dalları | Yok |

## Kurallar
1. Mevcut kullanıcılar hiçbir zaman otomatik olarak Alpha ya da Beta'ya geçirilmez. `main` dalına yalnızca Stable girer.
2. **v1.6 `main`e alınmadı** (karar: Mahmut, 2026-12-11). Önce ayrı denetim: güvenlik, güncelleme mekanizması, eski sürüm uyumluluğu, geri dönüş.
3. PRO'da otomatik güncelleme **yoktur** ve şu koşullar sağlanmadan eklenmeyecektir: imzalı güncelleme bildirimi (manifest), yayıncı imzası doğrulaması, başarısız güncellemede geri dönüş.
4. Her sürüm kendi dalında saklanır; yeni sürüm öncekini silmez.
5. İmzasız her paket "imzasız geliştirme sürümü" olarak etiketlenir ve dağıtılmaz.
