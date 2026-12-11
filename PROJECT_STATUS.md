# Proje durumu — 2026-12-11

| Sürüm | Dal | Durum |
|---|---|---|
| 1.3 (BAT) | main | Yayında |
| 1.6 (BAT) | dev/v1.6 | Test bekliyor (40/40 otomatik; yıkıcı işlemler elle denenmedi) |
| PRO 2.0.0-alpha.5 | dev/v2.0 | Otomatik testler geçti (166 birim, gerçek güncelleme, yardımcı motor, izolasyon); gerçek bilgisayar testi bekliyor |
| Paketler alpha.5 | build-2.0.0-alpha.5 | portable EXE, kurulum EXE, kaynak ZIP, SHA256SUMS (imzasız geliştirme sürümü) |
| Paketler alpha.4 (önceki güvenli sürüm) | build-2.0.0-alpha.4 | saklanıyor |
| Paketler alpha.3 | builds | saklanıyor |

## Modül durumu (PRO)
| Modül | Durum |
|---|---|
| Ana ekran, sağlık puanı | Kısmen tamamlandı (salt okunur; CI'da doğrulandı) |
| Bilgisayarım | Kısmen tamamlandı |
| Güncelleme merkezi: program güncelleme (WinGet) | Doğrulandı (CI, gerçek kurulum) — gerçek bilgisayar bekliyor |
| Güncelleme merkezi: Windows Update, sürücü | Yalnızca liste — kurulum Eksik (Alpha.6) |
| İşlem motoru, işlem geçmişi, kurtarma | Doğrulandı (CI) |
| Yönetici yardımcı motoru (broker) | Doğrulandı (CI, UAC'siz) — gerçek UAC bekliyor |
| Sürücüler (envanter, sorunlu aygıt) | Doğrulandı (CI) — güncelleme/yedek/geri dönüş Eksik |
| Programlar (envanter) | Doğrulandı (CI) — kurma/güncelleme/kaldırma Eksik |
| Canlı izleme (işlemci, bellek, ağ) | Kısmen tamamlandı — çekirdek bazlı, GPU, disk hızı Eksik |
| Pil ve enerji | Test bekliyor (gerçek pil) |
| Depolama | Kısmen tamamlandı — alan analizi, kopya dosya Eksik |
| Ağ | Kısmen tamamlandı — gecikme/paket kaybı testleri Eksik |
| Güvenlik (durum) | Doğrulandı (CI) — tarama v1.6'da |
| Windows araçları | Doğrulandı (otomatik basış) — gerçek fare bekliyor |
| Tema, arama, dil | Doğrulandı (otomatik basış) — gerçek fare bekliyor |
| Kurulum paketi, portable | Doğrulandı (CI) |
| Dijital imza | Engelli (sertifika yok) |
| Sıcaklık ve fan | Eksik (sürücü kararı) |
| Geri alma merkezi | Eksik (geçmiş var; geri alınabilir işlem türü henüz yok) |
| Windows ayarları, profiller, onarım, temizlik, yedekleme | Eksik |
| Sistem tepsisi, masaüstü göstergesi | Eksik |

## Sürüm planı (Mahmut'un belirlediği)
| Sürüm | Kapsam | Durum |
|---|---|---|
| Alpha.4 | Kritik kaynak kodu ve CI hataları | Tamamlandı |
| Alpha.5 | Güvenli yönetici motoru, işlem geçmişi, gerçek tekli/toplu program güncelleme | Tamamlandı (bu sürüm) |
| Alpha.6 | Sürücü güncelleme, yedek, geri dönüş | Başlamadı |
| Alpha.7 | Windows ayarları, ince ayarlar, geri alma merkezi | Başlamadı |
| Alpha.8 | Sıcaklık, fan, pil, gelişmiş donanım | Başlamadı (sürücü kararı bekliyor) |
| 2.1 Beta | Arayüz (Parti 5), yeni özellikler (Parti 6) | Başlamadı |

## Sıradaki işler
1. **Gerçek bilgisayar testi (Mahmut):** alpha.5'i önemsiz bir programla dene: tek güncelleme, UAC'ye "Hayır", UAC'ye "Evet", geçmiş sayfası.
2. Alpha.6: sürücü merkezi (yedek `pnputil /export-driver`, Windows Update üzerinden kurulum, geri dönüş, imza denetimi). Dosya yolu alan ilk işlemler: yol doğrulama ve reparse-point koruması.
3. Güncelleme merkezi eksikleri: ayrıntı penceresi, yayıncı, sürüm sabitleme.
4. WinGet COM API'sine geçiş değerlendirmesi (DECISIONS K10).
5. Sürücüsüz sensör katmanı (NVML/ADLX/IGCL) — Alpha.8.

## Açık kararlar (Mahmut)
- PawnIO: RESEARCH-SENSORS.md'deki öneri (gömme; isteğe bağlı ayrı modül) uygun mu? Doğrulama adımları için HVCI açık bir test makinesi gerekiyor.
- Certum sertifikası durumu.
- Windows 11 istemci testi için gerçek bilgisayar mı, sanal makine mi?

## Kapanan kararlar
- v1.6 `main`e alınmayacak (2026-12-11). Kanallar: RELEASE-CHANNELS.md.
