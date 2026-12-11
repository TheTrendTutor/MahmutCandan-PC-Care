# Bilinen sorunlar — PRO 2.0.0-alpha.2

1. **İmzasız.** EXE ve kurulum paketi imzalı değil; Windows SmartScreen uyarı verebilir, Akıllı Uygulama Denetimi engelleyebilir.
2. **Yalnızca okur.** Kurma, güncelleme, kaldırma, temizlik, onarım, ayar değiştirme yok. Bunlar için şimdilik v1.6.
3. **Sıcaklık ve fan yok.** Yalnızca disk sıcaklığı (yönetici yetkisiyle) okunur.
4. **Gerçek donanımda denenmedi.** Tüm doğrulama sanal test makinesinde. Dizüstü pili, harici ekran kartı belleği, All-in-One algılama, Wi-Fi gerçek cihazda denenmedi.
5. **Normal kullanıcıyla bazı değerler "Yönetici yetkisi gerekli" görünür** (TPM, disk sıcaklığı/aşınma, BitLocker). Arayüz bilerek yönetici olarak çalışmaz.
6. **Kaydırma çubukları** Windows'un varsayılan açık renkli çubuğu; koyu temada göze batıyor.
7. **Tablolar** 1024 piksel genişlikte bazı sütunları üç noktayla keser (tam metin ipucunda görünür).
8. **Windows 10, ARM64, yüksek DPI, ekran okuyucu** denenmedi.
9. **Uygulama ikonu** geçici; kişisel MC logon gelince değişecek.
10. **Windows Update taraması** bazı kurumsal/kısıtlı makinelerde reddedilebilir; o zaman satır "sorgulanamadı" olarak görünür.
