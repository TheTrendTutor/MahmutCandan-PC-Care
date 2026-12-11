# Sürücü ve sensör güvenliği

## Sensör sürücüsü kararı (açık)
Sıcaklık, fan hızı ve voltaj gibi değerlerin çoğu çekirdek düzeyinde sürücü gerektirir.

- **WinRing0 kullanılmayacak.** Microsoft bu sürücüyü CVE-2020-14979 nedeniyle bilinen güvenlik açığı olarak sınıflandırıyor ve Defender onu kullanan programları işaretliyor. LibreHardwareMonitor, Fan Control, OpenRGB ve MSI Afterburner bu yüzden etkilendi.
- LibreHardwareMonitor ve Fan Control sonradan PawnIO sürücüsüne geçti. PawnIO'nun lisansı, imza durumu ve güvenlik geçmişi incelenmeden ürüne alınmayacak.
- O zamana kadar yalnızca Windows'un sürücüsüz verdiği değerler gösterilir: disk sıcaklığı ve aşınması (yönetici yetkisiyle), pil kapasitesi, ACPI ısı bölgeleri.
- Okunamayan sensör için değer uydurulmaz; "Bilinmiyor" ya da "Desteklenmiyor" yazılır.

## Sürücü güncelleme kuralları (Faz 4)
- Kaynak: yalnızca Windows Update. Üretici için resmi destek sayfasına bağlantı.
- Eşleştirme: Hardware ID, Compatible ID, INF, işletim sistemi, mimari ve dijital imza birlikte doğrulanır. Sürüm numarası tek başına ölçüt değildir.
- Her güncellemeden önce sürücü yedeği; geri dönüş `pnputil` ile.
- BIOS, UEFI ve firmware toplu güncellemeye girmez.
