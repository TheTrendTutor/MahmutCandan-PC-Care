# Proje durumu — 2026-12-11

| Sürüm | Dal | Durum |
|---|---|---|
| 1.3 (BAT) | main | Yayında |
| 1.6 (BAT) | dev/v1.6 | Test bekliyor (40/40 otomatik; yıkıcı işlemler elle denenmedi) |
| PRO 2.0.0-alpha.4 | dev/v2.0 | Otomatik testler geçti (97 birim, 48 düğme basışı, dayanıklılık); gerçek donanım ve Windows 10/11 istemci testi bekliyor |
| Paketler alpha.4 | build-2.0.0-alpha.4 | portable EXE, kurulum EXE, kaynak ZIP, SHA256SUMS (imzasız geliştirme sürümü) |
| Paketler alpha.3 (önceki güvenli sürüm) | builds | saklanıyor |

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
| Windows araçları | Doğrulandı (otomatik basış) — gerçek fare bekliyor |
| Tema, arama, dil | Doğrulandı (otomatik basış) — gerçek fare bekliyor |
| Kurulum paketi, portable | Doğrulandı (CI) |
| Dijital imza | Engelli (sertifika yok) |
| Sıcaklık ve fan | Eksik (sürücü kararı) |
| Yönetici motoru, geri alma merkezi | Eksik |
| Windows ayarları, profiller, onarım, temizlik, yedekleme | Eksik |
| Sistem tepsisi, masaüstü göstergesi | Eksik |

## Sürüm planı (Mahmut'un belirlediği)
| Sürüm | Kapsam | Durum |
|---|---|---|
| Alpha.4 | Kritik kaynak kodu ve CI hataları | Tamamlandı (bu sürüm) |
| Alpha.5 | Güvenli yönetici motoru, işlem geçmişi, gerçek tekli/toplu program güncelleme | Başlamadı |
| Alpha.6 | Sürücü güncelleme, yedek, geri dönüş | Başlamadı |
| Alpha.7 | Windows ayarları, ince ayarlar, geri alma merkezi | Başlamadı |
| Alpha.8 | Sıcaklık, fan, pil, gelişmiş donanım | Başlamadı (sürücü kararı bekliyor) |
| 2.1 Beta | Arayüz (Parti 5), yeni özellikler (Parti 6) | Başlamadı |

## Sıradaki işler
1. Elle test: Monster ABRA (dizüstü) ve Lenovo All-in-One'da alpha.4.
2. Alpha.5: yönetici motoru (tipli, izin listeli işlem sözleşmeleri; genel komut çalıştırma yok) + işlem geçmişi + WinGet ile seçili program güncelleme (plan → onay → kur → sürüm doğrula).
3. Gerçek arıza testleri (WinGet reddi, Windows Update kapalı, internet yok).

## Açık kararlar (Mahmut)
- v1.6'nın main'e alınması (main hâlâ 1.3 ve mevcut kullanıcıları otomatik günceller).
- Sıcaklık okumak için PawnIO sürücüsünün incelenmesi (fan kontrolü hariç).
- Certum sertifikası: hazır mı, ve imzalama nerede yapılacak (bkz. DECISIONS K6).
