# Bilinen sorunlar — PRO 2.0.0-alpha.4

1. **İmzasız geliştirme sürümü.** EXE ve kurulum paketi imzalı değil; SmartScreen uyarır, Akıllı Uygulama Denetimi engelleyebilir, Defender yanlış alarm verebilir. Dağıtım için değildir.
2. **Yalnızca okur.** Kurma, güncelleme, kaldırma, temizlik, onarım, ayar değiştirme yok. Bunlar için şimdilik v1.6.
3. **Sıcaklık ve fan yok.** Yalnızca disk sıcaklığı (yönetici yetkisiyle) okunur.
4. **Gerçek donanımda ve Windows 10/11 istemcide denenmedi.** Tüm doğrulama Windows Server sanal makinelerinde. Pil, harici ekran kartı belleği, Wi-Fi, All-in-One algılama gerçek cihaz ister.
5. **Normal kullanıcıyla bazı değerler "Yönetici yetkisi gerekli" görünür** (TPM, disk sıcaklığı/aşınma, BitLocker). Arayüz bilerek yönetici olarak çalışmaz.
6. **Üçüncü taraf antivirüs:** tanım güncelliği okunamaz; yalnızca Windows Güvenlik Merkezi'nin "etkin" bilgisi kullanılır. Güvenlik Merkezi okunamazsa güvenlik puanı verilmez.
7. **WinGet sözleşmesine "Hayır" denirse** WinGet sorgusu reddedilebilir; satır "Başarısız" görünür ve nedeni yazar. Onay her oturumda yeniden sorulur.
8. **Askıda kalan Windows sorgusu:** analiz 150 sn sonra bırakılır ve hata gösterilir, ama askıdaki iş parçacığı arka planda kalır (öldürülemez). Program kapanınca biter.
9. **Tablolar** dar pencerede bazı sütunları üç noktayla keser (tam metin ipucunda).
10. **Fiziksel fare, Tab sırası, ekran okuyucu, yüksek DPI, ARM64** denenmedi.
11. **İmzalama adımı** CI'da yazılı ama hiç çalışmadı; Certum bulut sertifikasıyla uyumlu olmayabilir.
12. **Menü daraltma, durum şeridi, tepsi simgesi, masaüstü göstergesi, sık kullanılanlar, temel/uzman görünüm** (denetimin Parti 5'i) bu sürümde yok.
