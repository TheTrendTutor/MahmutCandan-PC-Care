# Kod imzalama hazırlığı

Durum: **sertifika yok; hiçbir paket imzalı değil.** Aşağıdaki süreç hazır ama sertifika olmadığı için hiç çalıştırılmadı (TEST BEKLİYOR).

## Certum SimplySign (bulut sertifikası) ile
Özel anahtar Certum'un sunucusunda durur; dışa aktarılamaz. İmzalama, SimplySign Desktop oturumu açıkken yerel sertifika deposu üzerinden yapılır.

1. Telefonda SimplySign uygulamasından tek kullanımlık kod üretilir.
2. Bilgisayarda SimplySign Desktop'a bu kodla giriş yapılır; sertifika "Kişisel" deposunda görünür.
3. `pro\build\sign.ps1` çalıştırılır (parmak izi ya da yayıncı adıyla). Betik:
   - `signtool sign /fd SHA256 /tr http://time.certum.pl /td SHA256 /sha1 <parmak izi>` ile imzalar,
   - `signtool verify /pa /all /v` ve `Get-AuthenticodeSignature` ile doğrular,
   - SHA-256 özetlerini yeniden üretir.
4. Sıra: önce uygulama EXE'si imzalanır, sonra kurulum paketi derlenir, sonra kurulum paketi imzalanır.

## Kurallar
- Parola, PIN, tek kullanımlık kod ve özel anahtar hiçbir zaman betiğe, depoya, CI değişkenine ya da günlüğe yazılmaz. Betik bunları parametre olarak **kabul etmez**; yalnızca depodaki sertifikayı seçer.
- Bulut sertifikası CI'da kullanılamaz (her oturum telefon kodu ister). CI'daki PFX adımı yalnızca dışa aktarılabilir bir sertifika olursa işe yarar.
- İmza doğrulaması geçmeyen dosya "imzalı" olarak etiketlenmez.

## İmza geldiğinde yapılacaklar
1. Yardımcı motor, bağlandığı arayüzün aynı yayıncı tarafından imzalandığını doğrulayacak (THREAT-MODEL T13).
2. Hakkında sayfası yayıncıyı gösterecek (kod hazır).
3. SmartScreen itibarı zamanla oluşur; ilk sürümlerde uyarı yine görülebilir.
