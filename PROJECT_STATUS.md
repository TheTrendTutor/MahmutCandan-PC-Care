# Proje durumu — 2026-12-11

| Sürüm | Dal | Durum |
|---|---|---|
| 1.3 (BAT) | main | Yayında |
| 1.6 (BAT) | dev/v1.6 | Test bekliyor (40/40 otomatik; yıkıcı işlemler elle denenmedi) |
| PRO 2.0.0-alpha.2 | dev/v2.0 | Otomatik testler geçti; elle ve gerçek donanım testi bekliyor |
| Paketler | builds | portable EXE, kurulum EXE, kaynak ZIP, SHA256SUMS |

## Modül durumu (PRO)
| Modül | Durum |
|---|---|
| Ana ekran, sağlık puanı | Kısmen tamamlandı (salt okunur; CI'da doğrulandı) |
| Bilgisayarım | Kısmen tamamlandı |
| Tüm güncellemeler (liste) | Doğrulandı (CI) — kurulum Eksik |
| Sürücüler (envanter, sorunlu aygıt) | Doğrulandı (CI) — güncelleme/yedek/geri dönüş Eksik |
| Programlar (envanter) | Doğrulandı (CI) — kurma/güncelleme/kaldırma Eksik |
| Canlı izleme (işlemci, bellek, ağ) | Kısmen tamamlandı — çekirdek bazlı, GPU, disk hızı Eksik |
| Pil ve enerji | Test bekliyor (gerçek pil) |
| Depolama | Kısmen tamamlandı — alan analizi, kopya dosya Eksik |
| Ağ | Kısmen tamamlandı — gecikme/paket kaybı testleri Eksik |
| Güvenlik (durum) | Doğrulandı (CI) — tarama v1.6'da |
| Windows araçları | Test bekliyor (tıklama) |
| Tema, arama, dil | Test bekliyor (tıklama) |
| Kurulum paketi, portable | Doğrulandı (CI) |
| Dijital imza | Engelli (sertifika yok) |
| Sıcaklık ve fan | Eksik (sürücü kararı) |
| Yönetici motoru, geri alma merkezi | Eksik |
| Windows ayarları, profiller, onarım, temizlik, yedekleme | Eksik |
| Sistem tepsisi, masaüstü göstergesi | Eksik |

## Sıradaki işler
1. Elle test: Monster ABRA (dizüstü, RTX 3050) ve Lenovo All-in-One.
2. Yönetici motoru (broker) + geri alma merkezi tasarımı ve ilk işlem: WinGet ile seçili program güncelleme (plan → onay → kur → sürüm doğrula).
3. Sürücü yedeği (`pnputil /export-driver`) ve Windows Update üzerinden sürücü kurulumu.
4. Sensör sürücüsü incelemesi (PawnIO).

## Açık kararlar (Mahmut)
- Sensör sürücüsü: PawnIO incelensin mi.
- Certum sertifikası hazır olunca imzalama adımı eklenecek.
- Kişisel MC logosu (ikon için dosya).
- v1.6'nın main'e alınması.
