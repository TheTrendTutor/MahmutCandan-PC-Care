# Düğme ve menü denetimi — PRO 2.0.0-alpha.5

**Yöntem.** Program `--uitest` kipinde gerçek penceresini açar, 13 sayfayı gezer ve her düğmeye UI Automation "Invoke" yoluyla basar; her basıştan sonra gözlenebilir bir sonuç arar. Sonuç yoksa ya da istisna olursa test kırmızıdır.

**Sahte uçlar.** Dosya kaydetme penceresi, onay penceresi, pano, araç başlatma **ve paket kurucusu** test sırasında yerine konan uçlarla karşılanır. Güncelle düğmeleri gerçek işlem motorunu (plan, onay, kayıt, doğrulama) çalıştırır ama kurulum benzetimdir. Gerçek kurulum ayrı testte (`OPTEST-*.txt`) yapılır.

**Bu test ne değildir.** Fiziksel fare, üzerine gelme, Tab ile gezinme denenmez.

**Sonuç:** Windows Server 2025'te 137 basış, 0 hata, 0 atlanan düğme (commit `5008183`). Önceki koşu (79 basış) bir hata yakalamıştı: ilk güncellemeden sonra satır düğmeleri devre dışı kalıyordu (43 düğme atlandı); düzeltildi ve bu koşuda 27 satırın tüm düğmelerine basıldı. Ham çıktı: `pro/uitest/UITEST.txt`.

| Sayfa | Öğe | Beklenen | Otomatik basış | Gerçek fare/klavye |
|---|---|---|---|---|
| Ana ekran | Akıllı analiz, Bilgisayarım | Analiz / sayfa geçişi | DOĞRULANDI | Test bekliyor |
| Bilgisayarım | Gizle kutusu, 4 dışa aktarma | Dosya yazılır | DOĞRULANDI | Test bekliyor |
| Güncellemeler | Tara | Onay sorar, tarar | DOĞRULANDI (27 satır) | Test bekliyor |
| Güncellemeler | Uygunların tümünü seç / Seçimi kaldır | Seçim değişir | DOĞRULANDI | Test bekliyor |
| Güncellemeler | Seçilenleri güncelle | Plan → onay → motor çalışır | DOĞRULANDI (27 paket, benzetim kurucu) | Gerçek kurulum: `OPTEST` |
| Güncellemeler | Satırda Güncelle | Tek paket planı ve yürütme | DOĞRULANDI (27 satır, benzetim kurucu) | Test bekliyor |
| Güncellemeler | Satırda Hariç tut / Dahil et | Liste değişir, seçim kalkar | DOĞRULANDI (27 satır) | Test bekliyor |
| Güncellemeler | Başarısızları yeniden dene, Güvenli iptal | Durum mesajı / iptal isteği | DOĞRULANDI (boş durum). Çalışan kurulumu iptal: birim testi | Test bekliyor |
| Güncellemeler | İşlem geçmişi | Sayfaya gider | DOĞRULANDI | Test bekliyor |
| Güncellemeler, Sürücüler, Programlar, Geçmiş | CSV kaydet | Dosya yazılır; boşsa nedenini söyler | DOĞRULANDI | Test bekliyor |
| Sürücüler, Programlar, Geçmiş, Pil, Depolama, Ağ, Güvenlik | Yenile / Kopyala | Yeniden okur / pano | DOĞRULANDI | Test bekliyor |
| Windows araçları | Aç × 22 | Doğru araç istenir | DOĞRULANDI | Araçların açılması: test bekliyor |
| Üst çubuk | TR/EN, Tema, Arama | Değişir / süzer | DOĞRULANDI | Test bekliyor |
| Tüm sayfalar | Klavye erişimi | Odaklanabilir, adlandırılmış | DOĞRULANDI (durağan) | Tab sırası: denenmedi |

Henüz olmayan ve bu yüzden **gösterilmeyen** düğmeler: Sürümü sabitle, Ayrıntılar, Windows Update kurulumu, sürücü güncelleme. Windows Update satırlarında "yalnızca listelenir" yazar.
