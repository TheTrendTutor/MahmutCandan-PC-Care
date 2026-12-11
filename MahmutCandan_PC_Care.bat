<# : MahmutCandan PC Care - launcher
@echo off
setlocal
title MahmutCandan PC Care
set "MC_SELF=%~f0"
net session >nul 2>&1
if errorlevel 1 (
  powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath $env:MC_SELF -Verb RunAs"
  exit /b
)
start "" powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command "iex ([IO.File]::ReadAllText($env:MC_SELF,[Text.Encoding]::UTF8))"
exit /b
#>

# =====================================================================
#  MahmutCandan PC Care  v1.6
#  Virus/Trojan scan - Cleanup - Speed up - Full update - App installer
#  Health score - Crash diagnosis - Repair - Reinstall backup
#  Windows 10 / 11  |  Double-click to run (asks for admin permission)
# =====================================================================

try {
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$global:AppName    = 'MahmutCandan PC Care'
$global:AppVersion = '1.6'
# Update check only (public GitHub repo, version.txt). Since v1.6 the program never downloads or
# installs code by itself: an unsigned self-update running as administrator is not safe.
$global:UpdateBase = 'https://raw.githubusercontent.com/TheTrendTutor/MahmutCandan-PC-Care/main'
$global:ReleaseUrl = 'https://github.com/TheTrendTutor/MahmutCandan-PC-Care'
$global:TestMode   = ($env:MC_TEST -eq '1')
$global:DataDir    = Join-Path $env:ProgramData 'MahmutCandan PC Care'
$global:StateFile  = Join-Path $global:DataDir 'running-task.txt'
try { $null = New-Item -ItemType Directory -Path (Join-Path $global:DataDir 'logs') -Force -ErrorAction Stop } catch {}

# Single instance: two copies running maintenance at the same time could conflict.
$global:Mutex = $null
if (-not $global:TestMode) {
  try {
    $global:Mutex = New-Object System.Threading.Mutex($false, 'Global\MahmutCandanPCCare')
    $got = $false
    try { $got = $global:Mutex.WaitOne(0) } catch [System.Threading.AbandonedMutexException] { $got = $true }
    if (-not $got) {
      [System.Windows.Forms.MessageBox]::Show('MahmutCandan PC Care zaten acik. / is already running.', 'MahmutCandan PC Care', 'OK', 'Information') | Out-Null
      return
    }
  } catch {}
}

# Popular programs. Installed with winget, so the newest version is always fetched at install time.
# N = name shown, I = winget package id, S = winget source
$global:AppCatalog = @(
  @{ N='Google Chrome';                 I='Google.Chrome';                     S='winget' }
  @{ N='Mozilla Firefox';               I='Mozilla.Firefox';                   S='winget' }
  @{ N='Brave';                         I='Brave.Brave';                       S='winget' }
  @{ N='7-Zip';                         I='7zip.7zip';                         S='winget' }
  @{ N='WinRAR';                        I='RARLab.WinRAR';                     S='winget' }
  @{ N='VLC media player';              I='VideoLAN.VLC';                      S='winget' }
  @{ N='Adobe Acrobat Reader';          I='Adobe.Acrobat.Reader.64-bit';       S='winget' }
  @{ N='LibreOffice';                   I='TheDocumentFoundation.LibreOffice'; S='winget' }
  @{ N='Notepad++';                     I='Notepad++.Notepad++';               S='winget' }
  @{ N='WhatsApp';                      I='9NKSQGP7F2NH';                      S='msstore' }
  @{ N='Telegram Desktop';              I='Telegram.TelegramDesktop';          S='winget' }
  @{ N='Zoom';                          I='Zoom.Zoom';                         S='winget' }
  @{ N='Microsoft Teams';               I='Microsoft.Teams';                   S='winget' }
  @{ N='Discord';                       I='Discord.Discord';                   S='winget' }
  @{ N='AnyDesk';                       I='AnyDesk.AnyDesk';                   S='winget' }
  @{ N='RustDesk';                      I='RustDesk.RustDesk';                 S='winget' }
  @{ N='TeamViewer';                    I='TeamViewer.TeamViewer';             S='winget' }
  @{ N='Spotify';                       I='Spotify.Spotify';                   S='winget' }
  @{ N='CapCut';                        I='ByteDance.CapCut';                  S='winget' }
  @{ N='OBS Studio';                    I='OBSProject.OBSStudio';              S='winget' }
  @{ N='ShareX';                        I='ShareX.ShareX';                     S='winget' }
  @{ N='qBittorrent';                   I='qBittorrent.qBittorrent';           S='winget' }
  @{ N='Steam';                         I='Valve.Steam';                       S='winget' }
  @{ N='Microsoft PowerToys';           I='Microsoft.PowerToys';               S='winget' }
  @{ N='Everything (file search)';      I='voidtools.Everything';              S='winget' }
  @{ N='Bitwarden';                     I='Bitwarden.Bitwarden';               S='winget' }
  @{ N='Visual Studio Code';            I='Microsoft.VisualStudioCode';        S='winget' }
  @{ N='Git';                           I='Git.Git';                           S='winget' }
  @{ N='CrystalDiskInfo';               I='CrystalDewWorld.CrystalDiskInfo';   S='winget' }
  @{ N='HWiNFO';                        I='REALiX.HWiNFO';                     S='winget' }
  @{ N='Visual C++ 2015-2022 (x64)';    I='Microsoft.VCRedist.2015+.x64';      S='winget' }
  @{ N='.NET Desktop Runtime 8';        I='Microsoft.DotNet.DesktopRuntime.8'; S='winget' }
)

# ---------------------------------------------------------------------
#  LANGUAGE STRINGS
# ---------------------------------------------------------------------
$global:T = @{}
$global:T.tr = @{
  sub='Virüs/Trojan Taraması  •  Temizlik  •  Hızlandırma  •  Onarım'
  secAll='TEK TIKLA'; btnAll='TAM BAKIM (önerilen)'
  secSec='GÜVENLİK'; btnQuick='Hızlı Virüs / Trojan Taraması'; btnFull='Tam Tarama (uzun sürer)'
  btnOffline='Çevrimdışı Derin Tarama'; btnTrace='Trojan İz Kontrolü'; btnHistory='Tehdit Geçmişi'
  secClean='TEMİZLİK'; btnClean='Gereksiz Dosyaları Temizle'
  chkBrowser='Tarayıcı önbelleklerini de temizle'; chkRecycle='Geri Dönüşüm Kutusunu da boşalt'
  secSpeed='HIZLANDIRMA'; btnSpeed='Bilgisayarı Hızlandır'; btnStartup='Başlangıç Programlarını Yönet'
  secRepair='ONARIM VE BİLGİ'; btnInfo='Sistem Bilgisi'; btnDisk='Disk Sağlığı'
  btnRestore='Geri Yükleme Noktası Oluştur'; btnRepair='Windows Onarımı (DISM + SFC)'; btnSave='Raporu Kaydet'
  ready='Hazır'; running='Çalışıyor'; done='Bitti'; confTitle='Onay'
  queued='Sıraya alındı'; already='Zaten sırada veya çalışıyor'
  updLatest='Güncel sürümü kullanıyorsun'; updFound='Yeni sürüm bulundu'
  updAfter='Çalışan işlem bitince otomatik güncellenecek.'; updRestart='Güncelleniyor, program yeniden açılıyor...'
  updFail='Güncelleme yapılamadı'
  confFull='Tam tarama bilgisayarın tamamını tarar; 30 dakika ile birkaç saat sürebilir. Başlatılsın mı?'
  confOffline='Çevrimdışı tarama bilgisayarı YENİDEN BAŞLATIR ve Windows açılmadan önce derin tarama yapar (yaklaşık 15 dk). Açık dosyalarını kaydet. Devam edilsin mi?'
  confRepair='Windows onarımı 15-60 dakika sürebilir. Başlatılsın mı?'
  confRecycle='Geri Dönüşüm Kutusundaki dosyalar KALICI olarak silinecek. Emin misin?'
  busyClose='Bir işlem hâlâ çalışıyor. Yine de kapatılsın mı?'
  welcome1='MahmutCandan PC Care''a hoş geldin.'
  welcome2='Soldan bir işlem seç. Emin değilsen "TAM BAKIM" butonuna bas.'
  welcome3='Tarama Windows Defender motoruyla yapılır. Kişisel dosyalarına, şifrelerine ve çerezlerine dokunulmaz.'
  saved='Rapor kaydedildi'
  startupTip='Görev Yöneticisi > Başlangıç sekmesi açıldı. Gerekmeyen programlara sağ tıklayıp "Devre dışı bırak" de.'
  notAdmin='UYARI: Program yönetici olarak çalışmıyor. Dosyaya sağ tıklayıp "Yönetici olarak çalıştır" de.'
  pcName='Bilgisayar'; os='İşletim sistemi'; uptime='Açık kalma süresi'
  rebootTip='Bilgisayar 7 günden uzun süredir yeniden başlatılmamış; yeniden başlatmak hızı artırır.'
  disk='Disk'; free='boş'; lowDisk='Boş alan %10''un altında, bu bilgisayarı yavaşlatır. Temizlik önerilir.'
  on='Açık'; off='KAPALI'; rtp='Gerçek zamanlı koruma'; sigDate='Virüs tanımları tarihi'
  sigOld='Virüs tanımları 3 günden eski, tarama başlatınca güncellenecek.'; firewall='Güvenlik duvarı'
  defMissing='Windows Defender bulunamadı veya başka bir antivirüs kullanılıyor. Taramayı o antivirüsle yap.'
  defOff='Windows Defender kapalı (başka bir antivirüs etkin olabilir). Taramayı o antivirüsle yap.'
  sigUpdate='Virüs tanımları güncelleniyor...'; ok='Güncel'
  sigFail='Güncellenemedi (internet yok olabilir), mevcut tanımlarla devam ediliyor.'
  scanStart='Tarama başladı, lütfen bekle'; clean='TEMİZ! Virüs veya trojan bulunmadı.'
  found='TEHDİT BULUNDU'; removed='Tehditler temizlendi / karantinaya alındı.'
  removeTip='Otomatik temizlenemedi: Windows Güvenliği > Virüs ve tehdit koruması bölümünden kaldır, sonra Çevrimdışı Derin Tarama yap.'
  active='Hâlâ etkin tehdit'; offlineMsg='Çevrimdışı tarama zamanlandı, bilgisayar birazdan yeniden başlayacak.'
  histNone='Kayıtlı tehdit geçmişi yok.'; histTitle='Son tespit edilen tehditler'
  resolved='temizlendi'; unresolved='KONTROL ET'
  legend='[!!] şüpheli   [?] kontrol et   [OK] normal'
  chkStartup='Başlangıç programları'; chkTasks='Zamanlanmış görevler'; chkHosts='Hosts dosyası'
  chkProxy='Proxy ayarı'; chkExcl='Defender istisnaları'
  fTemp='geçici klasörden çalışıyor'; fScript='gizli/betik komutu içeriyor'
  fUnsigned='dijital imzası yok'; fMissing='dosyası yok (eski kalıntı kayıt)'
  none='Şüpheli bir şey yok.'; hostsRedirect='YÖNLENDİRME (sen eklemediysen şüpheli)'
  hostsBlock='engelleme kaydı (genelde zararsız)'
  proxyOn='Proxy AÇIK - sen kurmadıysan şüpheli'; pacOn='Otomatik proxy betiği ayarlı - sen kurmadıysan şüpheli'
  proxyOff='Proxy kapalı'
  exclFound='İstisna var - sen eklemediysen şüpheli (zararlılar kendini gizlemek için ekler)'
  traceOk='Trojan izi bulunmadı.'
  traceWarn='madde dikkat gerektiriyor. Tanımıyorsan Tam Tarama veya Çevrimdışı Derin Tarama yap.'
  cTemp='Geçici dosyalar'; cWin='Windows geçici dosyaları'; cIE='İnternet önbelleği'
  cUpdate='Windows Update önbelleği'; cErr='Hata raporları ve döküm dosyaları'
  cDO='Teslim iyileştirme önbelleği'; cBrowser='Tarayıcı önbellekleri (şifre ve çerezler korunur)'
  cRecycle='Geri Dönüşüm Kutusu'; freed='TOPLAM AÇILAN ALAN'
  inUse='Kullanımdaki bazı dosyalar atlandı, bu normaldir.'
  dns='DNS önbelleği temizlendi'; power='Yüksek performans güç planı etkinleştirildi'
  powerLaptop='Dizüstü algılandı: pil ömrü için güç planı değiştirilmedi.'
  powerNA='Yüksek performans planı bu bilgisayarda yok, atlandı.'
  optimize='Disk optimize edildi (SSD: TRIM, HDD: birleştirme)'
  topRam='En çok RAM kullanan programlar'; startupCount='Başlangıçta açılan program sayısı'
  startupMany='Çok fazla! "Başlangıç Programlarını Yönet" ile gereksizleri kapat.'
  rpOk='Geri yükleme noktası oluşturuldu'
  rpSkip='Son 24 saatte zaten bir geri yükleme noktası var, yenisi gerekmedi.'
  rpFail='Geri yükleme noktası oluşturulamadı'
  dism='DISM: Windows görüntüsü onarılıyor...'; sfc='SFC: Sistem dosyaları kontrol ediliyor...'
  repairOk='başarılı'; repairFail='hata kodu'
  diskTitle='Fiziksel diskler'; health='Sağlık'; temp='Sıcaklık'; wear='Aşınma'
  diskWarn='Disk sağlığı kötü görünüyor! Önemli dosyalarını hemen yedekle.'
  secUpdate='GÜNCELLEME'; btnWinget='Programları Güncelle (winget)'; btnWU='Windows Update (sürücüler hariç)'
  btnCrash='Çökme / Kapanma Teşhisi'
  confWU='Windows güncellemeleri indirilip kurulacak; 5-30 dakika sürebilir ve sonunda yeniden başlatma gerekebilir. Başlatılsın mı?'
  wgMissing='winget bulunamadı. Microsoft Store''dan "Uygulama Yükleyici" (App Installer) kur.'
  wgList='Güncellemesi olan programlar:'; wgRun='Hepsi güncelleniyor (birkaç dakika sürebilir)...'
  wgDone='Programlar güncellendi.'; wgPartial='Bazı programlar güncellenemedi; açık programları kapatıp tekrar dene. Kod'
  wuSearch='Windows güncellemeleri aranıyor (1-3 dakika)...'; wuNone='Windows güncel.'
  wuDown='İndiriliyor...'; wuInst='Kuruluyor (programı kapatma)...'; wuDone='Windows güncellemeleri kuruldu'
  wuPartial='Kuruldu ama bazıları hata verdi; tekrar çalıştırınca tamamlanır.'; wuFail='Otomatik güncelleme yapılamadı'
  wuReboot='Güncellemelerin tamamlanması için bilgisayarı yeniden başlat.'
  wuOpen='Windows Update ayarları açıldı; oradan "Güncelleştirmeleri denetle" de.'
  crLastBoot='Son açılış'; crKp='Beklenmedik kapanmalar (son 14 gün)'
  crNone='Son 14 günde beklenmedik kapanma kaydı yok.'
  crBsod='Mavi ekran hatası'
  crPower='Mavi ekran kaydı yok: ani güç kesilmesi ya da donma. Güç/adaptör/pil, aşırı ısınma veya donanım kaynaklı olabilir.'
  crButton='Güç düğmesine uzun basılarak kapatılmış.'; crSleep='Uyku/uyanma geçişi sırasında olmuş.'
  crBug='Mavi ekran kayıtları'; crWhea='Donanım hatası kayıtları (WHEA)'; crGpu='Ekran kartı sürücüsü olayları'
  crDisk='Disk hataları'; crPlanned='Planlı kapatma / yeniden başlatma (son 3 gün)'
  crDumps='Çökme döküm dosyaları'; crDrv='Ekran kartı sürücüsü'; crDrvOld='Sürücü 6 aydan eski, güncellenmesi önerilir.'
  crSum='SONUÇ'; crSumOk='Çökme izi bulunmadı.'
  crSumBad='beklenmedik kapanma bulundu. Tekrarlarsa "Raporu Kaydet" ile kaydedip teknik desteğe göster.'
  cDumpKept='Son 30 güne ait çökme dökümleri teşhis için saklandı.'
  btnUpdAll='HER ŞEYİ GÜNCELLE'; btnApps='Popüler Programları Kur'; btnHealth='Sağlık Karnesi (puan)'
  btnBig='Büyük Dosyaları Bul'; btnNet='İnternet Onarımı'; btnBattery='Pil Raporu'
  btnBackup='Format Öncesi Yedek'
  tskExtras='Store, Office ve Defender güncellemeleri'; tskPending='Yeniden başlatma kontrolü'
  confNet='Ağ ayarları sıfırlanacak (Winsock, IP, DNS önbelleği). Yalnızca internet sorunu varsa kullan; sonrasında yeniden başlatma gerekir. Devam edilsin mi?'
  confBackup='Tüm sürücüler ve kurulu program listesi masaüstünde bir klasöre yedeklenecek. Birkaç dakika sürer ve 1-3 GB yer tutabilir. Başlatılsın mı?'
  appsHint='Kurmak istediklerini işaretle. Her program o anki en güncel sürümüyle iner; kurulu olan varsa güncellenir.'
  appsInstall='Seçilenleri Kur'; appsOk='kuruldu / güncellendi'; appsSame='zaten kurulu ve güncel'; appsFail='kurulamadı, kod'
  exStore='Microsoft Store uygulama güncellemeleri başlatıldı (arka planda iner).'
  exStoreFail='Store güncellemesi otomatik başlatılamadı; Microsoft Store > İndirilenler bölümünden başlat.'
  exOffice='Office güncellemesi arka planda başlatıldı.'; exNoOffice='Office (Tıkla-Çalıştır) bulunamadı, atlandı.'
  exDef='Defender virüs tanımları güncel.'; noReboot='Yeniden başlatma gerekmiyor.'
  hsTitle='SAĞLIK PUANI'; hsGood='Bilgisayar iyi durumda.'; hsMid='Birkaç konu ilgi istiyor; [?] ve [!!] satırlarına bak.'
  hsBad='Bilgisayar bakım istiyor; [!!] satırlarından başla.'
  hsDisk='Disk boş alanı'; hsDiskHealth='Disk sağlığı'; hsUptime='Açık kalma süresi (gün)'; hsDef='Gerçek zamanlı koruma'
  hsSig='Virüs tanımlarının yaşı (gün)'; hsFw='Güvenlik duvarı'; hsReboot='Bekleyen yeniden başlatma'
  hsCrash='Beklenmedik kapanma (son 14 gün)'; hsStartup='Başlangıç programı sayısı'; hsRam='RAM kullanımı'
  hsBat='Pil sağlığı (ilk kapasiteye göre)'; hsYes='var'; hsNo='yok'
  bigTitle='Kullanıcı klasörlerindeki en büyük dosyalar (200 MB üzeri)'; bigNone='200 MB üzeri dosya bulunmadı.'
  bigTip='Hiçbir şey silinmedi. Gereksiz olanları kendin sil.'
  netDone='Ağ ayarları sıfırlandı. Etkili olması için bilgisayarı yeniden başlat.'
  batNone='Bu bilgisayarda pil yok.'; batOk='Pil raporu açıldı'
  bkDrivers='Sürücüler yedekleniyor (birkaç dakika)...'; bkDrvOk='Sürücü yedeklendi'; bkDrvFail='Sürücü yedeği alınamadı'
  bkApps='Program listesi kaydedildi'; bkAppsFail='Program listesi kaydedilemedi'; bkDone='Yedek klasörü'
  bkTip='Bu klasörü USB belleğe ya da buluta kopyala. Format sonrası sürücüleri Aygıt Yöneticisi ile bu klasörden kurabilirsin.'
  chkDiag='Tanı kayıtlarını da sil (30 günden eski)'
  cDiagKept='korundu (çökme dökümleri ve hata raporları teşhis için saklanır)'
  cSkipBusy='atlandı: Windows şu anda güncelleme kuruyor ya da yeniden başlatma bekliyor'
  scanUnverified='Tarama bitti ama sonuç Defender''dan OKUNAMADI. Sonuç doğrulanamadı; Windows Güvenliği > Koruma geçmişi bölümüne bak.'
  stFail='BAŞARISIZ'; stStopped='DURDURULDU'; stProblem='Bitti, [!!] satırları dikkat gerektiriyor'; stPartial='Bitti, [?] uyarıları var'
  hsUnknown='BİLİNMİYOR (okunamadı)'; hsOtherAv='Defender etkin değil (başka antivirüs olabilir), puana katılmadı'
  hsCoverage='Veri kapsamı: ölçülen / toplam kalem'
  netPartial='Bazı ağ komutları hata kodu döndürdü; yukarıdaki satırlara bak. Yeniden başlatıp tekrar dene.'
  netSaved='Mevcut IP/DNS ayarları şuraya kaydedildi'
  rpWarn='Geri yükleme noktası YOK. Sonraki işlemler geri alınamayabilir.'
  rpNote='Not: geri yükleme noktası kişisel dosyaların yedeği değildir.'
  confUpdAll='Sırayla: güncellenecek programları seçersin, geri yükleme noktası oluşturulur, seçilen programlar, Store/Office/Defender ve Windows Update kurulur. 10-40 dakika sürebilir. Program kurulumları ilgili lisans sözleşmelerinin kabulü anlamına gelir. Geri yükleme noktası kişisel dosyaların yedeği değildir. Başlatılsın mı?'
  wgNone='Güncellenecek program yok.'; wgPickOk='Seçilenleri Güncelle'
  wgPickHint='Güncellenecek programlar işaretli. İstemediklerinin işaretini kaldır. Kurulum, ilgili lisans sözleşmelerinin kabulü anlamına gelir.'
  wgSkipped='paket adı okunamadığı için listeye alınamadı'; wgPkgOk='güncellendi'; wgPkgFail='güncellenemedi, kod'
  tskWingetSel='Seçilen programları güncelle'
  updManual='Güvenlik nedeniyle program kendini otomatik güncellemez. Yeni sürümü resmi sayfadan indir'
  updAsk='Yeni sürüm var. Resmi indirme sayfası tarayıcıda açılsın mı?'
  crashRecover='UYARI: Önceki oturum şu işlem sürerken beklenmedik biçimde kapanmış'
  crashRecover2='Sistem dosyalarına dokunan bir işlemse "Windows Onarımı" ve "Çökme / Kapanma Teşhisi" çalıştırman önerilir.'
}
$global:T.en = @{
  sub='Virus/Trojan Scan  •  Cleanup  •  Speed Up  •  Repair'
  secAll='ONE CLICK'; btnAll='FULL CARE (recommended)'
  secSec='SECURITY'; btnQuick='Quick Virus / Trojan Scan'; btnFull='Full Scan (takes long)'
  btnOffline='Offline Deep Scan'; btnTrace='Trojan Trace Check'; btnHistory='Threat History'
  secClean='CLEANUP'; btnClean='Clean Junk Files'
  chkBrowser='Also clear browser caches'; chkRecycle='Also empty Recycle Bin'
  secSpeed='SPEED UP'; btnSpeed='Speed Up PC'; btnStartup='Manage Startup Programs'
  secRepair='REPAIR AND INFO'; btnInfo='System Info'; btnDisk='Disk Health'
  btnRestore='Create Restore Point'; btnRepair='Windows Repair (DISM + SFC)'; btnSave='Save Report'
  ready='Ready'; running='Running'; done='Done'; confTitle='Confirm'
  queued='Queued'; already='Already queued or running'
  updLatest='You have the latest version'; updFound='New version found'
  updAfter='Will update automatically when the running task finishes.'; updRestart='Updating, restarting the program...'
  updFail='Update failed'
  confFull='Full scan checks the whole computer and can take 30 minutes to a few hours. Start?'
  confOffline='Offline scan RESTARTS the computer and scans deeply before Windows loads (about 15 min). Save your open files. Continue?'
  confRepair='Windows repair can take 15-60 minutes. Start?'
  confRecycle='Files in the Recycle Bin will be PERMANENTLY deleted. Are you sure?'
  busyClose='A task is still running. Close anyway?'
  welcome1='Welcome to MahmutCandan PC Care.'
  welcome2='Pick a task on the left. If unsure, press "FULL CARE".'
  welcome3='Scanning uses the Windows Defender engine. Your personal files, passwords and cookies are never touched.'
  saved='Report saved'
  startupTip='Task Manager > Startup tab opened. Right-click programs you do not need and choose "Disable".'
  notAdmin='WARNING: Not running as administrator. Right-click the file and choose "Run as administrator".'
  pcName='Computer'; os='Operating system'; uptime='Uptime'
  rebootTip='The PC has not been restarted for over 7 days; a restart improves speed.'
  disk='Disk'; free='free'; lowDisk='Free space is below 10%, which slows the PC. Cleanup recommended.'
  on='On'; off='OFF'; rtp='Real-time protection'; sigDate='Virus definitions date'
  sigOld='Virus definitions are older than 3 days; they will update when you scan.'; firewall='Firewall'
  defMissing='Windows Defender not found or another antivirus is in use. Scan with that antivirus.'
  defOff='Windows Defender is off (another antivirus may be active). Scan with that antivirus.'
  sigUpdate='Updating virus definitions...'; ok='Up to date'
  sigFail='Update failed (maybe no internet), continuing with current definitions.'
  scanStart='Scan started, please wait'; clean='CLEAN! No virus or trojan found.'
  found='THREAT FOUND'; removed='Threats removed / quarantined.'
  removeTip='Could not remove automatically: use Windows Security > Virus and threat protection, then run Offline Deep Scan.'
  active='Still active threat'; offlineMsg='Offline scan scheduled, the PC will restart shortly.'
  histNone='No threat history recorded.'; histTitle='Recently detected threats'
  resolved='removed'; unresolved='CHECK'
  legend='[!!] suspicious   [?] check   [OK] normal'
  chkStartup='Startup programs'; chkTasks='Scheduled tasks'; chkHosts='Hosts file'
  chkProxy='Proxy setting'; chkExcl='Defender exclusions'
  fTemp='runs from a temp folder'; fScript='contains hidden/script command'
  fUnsigned='no digital signature'; fMissing='file missing (leftover entry)'
  none='Nothing suspicious.'; hostsRedirect='REDIRECT (suspicious if you did not add it)'
  hostsBlock='block entry (usually harmless)'
  proxyOn='Proxy ON - suspicious if you did not set it'; pacOn='Auto-proxy script set - suspicious if you did not set it'
  proxyOff='Proxy off'
  exclFound='Exclusions exist - suspicious if you did not add them (malware adds them to hide)'
  traceOk='No trojan traces found.'
  traceWarn='item(s) need attention. If you do not recognize them, run Full Scan or Offline Deep Scan.'
  cTemp='Temporary files'; cWin='Windows temp files'; cIE='Internet cache'
  cUpdate='Windows Update cache'; cErr='Error reports and dump files'
  cDO='Delivery Optimization cache'; cBrowser='Browser caches (passwords and cookies kept)'
  cRecycle='Recycle Bin'; freed='TOTAL SPACE FREED'
  inUse='Some files in use were skipped, this is normal.'
  dns='DNS cache flushed'; power='High performance power plan enabled'
  powerLaptop='Laptop detected: power plan left unchanged to save battery.'
  powerNA='High performance plan not available on this PC, skipped.'
  optimize='Drive optimized (SSD: TRIM, HDD: defrag)'
  topRam='Programs using the most RAM'; startupCount='Programs starting with Windows'
  startupMany='Too many! Use "Manage Startup Programs" to disable unneeded ones.'
  rpOk='Restore point created'
  rpSkip='A restore point already exists from the last 24 hours, no new one needed.'
  rpFail='Could not create restore point'
  dism='DISM: Repairing Windows image...'; sfc='SFC: Checking system files...'
  repairOk='successful'; repairFail='error code'
  diskTitle='Physical disks'; health='Health'; temp='Temperature'; wear='Wear'
  diskWarn='Disk health looks bad! Back up your important files now.'
  secUpdate='UPDATE'; btnWinget='Update Programs (winget)'; btnWU='Windows Update (no drivers)'
  btnCrash='Crash / Shutdown Diagnosis'
  confWU='Windows updates will be downloaded and installed; this can take 5-30 minutes and may need a restart. Start?'
  wgMissing='winget not found. Install "App Installer" from the Microsoft Store.'
  wgList='Programs with updates:'; wgRun='Updating all (may take a few minutes)...'
  wgDone='Programs updated.'; wgPartial='Some programs could not be updated; close running programs and retry. Code'
  wuSearch='Searching for Windows updates (1-3 minutes)...'; wuNone='Windows is up to date.'
  wuDown='Downloading...'; wuInst='Installing (do not close the program)...'; wuDone='Windows updates installed'
  wuPartial='Installed, but some failed; run again to finish.'; wuFail='Automatic update failed'
  wuReboot='Restart the PC to finish installing updates.'
  wuOpen='Windows Update settings opened; choose "Check for updates" there.'
  crLastBoot='Last boot'; crKp='Unexpected shutdowns (last 14 days)'
  crNone='No unexpected shutdown recorded in the last 14 days.'
  crBsod='Blue screen error'
  crPower='No blue screen recorded: sudden power loss or freeze. Power/adapter/battery, overheating or hardware may be the cause.'
  crButton='Shut down by holding the power button.'; crSleep='Happened during a sleep/wake transition.'
  crBug='Blue screen records'; crWhea='Hardware error records (WHEA)'; crGpu='Graphics driver events'
  crDisk='Disk errors'; crPlanned='Planned shutdown / restart (last 3 days)'
  crDumps='Crash dump files'; crDrv='Graphics driver'; crDrvOld='Driver is older than 6 months; updating is recommended.'
  crSum='RESULT'; crSumOk='No crash traces found.'
  crSumBad='unexpected shutdown(s) found. If it repeats, use "Save Report" and show it to technical support.'
  cDumpKept='Crash dumps from the last 30 days were kept for diagnosis.'
  btnUpdAll='UPDATE EVERYTHING'; btnApps='Install Popular Programs'; btnHealth='Health Score'
  btnBig='Find Big Files'; btnNet='Internet Repair'; btnBattery='Battery Report'
  btnBackup='Pre-Reinstall Backup'
  tskExtras='Store, Office and Defender updates'; tskPending='Restart check'
  confNet='Network settings will be reset (Winsock, IP, DNS cache). Use only if the internet has problems; a restart is needed afterwards. Continue?'
  confBackup='All drivers and the installed program list will be backed up to a folder on the desktop. It takes a few minutes and may use 1-3 GB. Start?'
  appsHint='Tick what you want. Each program is downloaded in its newest version; installed ones are updated.'
  appsInstall='Install Selected'; appsOk='installed / updated'; appsSame='already installed and up to date'; appsFail='failed, code'
  exStore='Microsoft Store app updates started (downloading in the background).'
  exStoreFail='Could not start Store updates automatically; start them from Microsoft Store > Downloads.'
  exOffice='Office update started in the background.'; exNoOffice='Office (Click-to-Run) not found, skipped.'
  exDef='Defender virus definitions are up to date.'; noReboot='No restart needed.'
  hsTitle='HEALTH SCORE'; hsGood='The PC is in good shape.'; hsMid='A few items need attention; see the [?] and [!!] lines.'
  hsBad='The PC needs maintenance; start with the [!!] lines.'
  hsDisk='Free disk space'; hsDiskHealth='Disk health'; hsUptime='Uptime (days)'; hsDef='Real-time protection'
  hsSig='Virus definition age (days)'; hsFw='Firewall'; hsReboot='Pending restart'
  hsCrash='Unexpected shutdowns (last 14 days)'; hsStartup='Startup program count'; hsRam='RAM usage'
  hsBat='Battery health (vs. design capacity)'; hsYes='yes'; hsNo='no'
  bigTitle='Largest files in user folders (over 200 MB)'; bigNone='No files over 200 MB found.'
  bigTip='Nothing was deleted. Remove what you do not need yourself.'
  netDone='Network settings were reset. Restart the PC for it to take effect.'
  batNone='This PC has no battery.'; batOk='Battery report opened'
  bkDrivers='Backing up drivers (a few minutes)...'; bkDrvOk='Drivers backed up'; bkDrvFail='Driver backup failed'
  bkApps='Program list saved'; bkAppsFail='Could not save program list'; bkDone='Backup folder'
  bkTip='Copy this folder to a USB stick or the cloud. After reinstalling, install drivers from it with Device Manager.'
  chkDiag='Also delete diagnostic records (older than 30 days)'
  cDiagKept='kept (crash dumps and error reports are preserved for diagnosis)'
  cSkipBusy='skipped: Windows is installing updates or a restart is pending'
  scanUnverified='Scan finished but the result could NOT be read from Defender. Result unverified; check Windows Security > Protection history.'
  stFail='FAILED'; stStopped='STOPPED'; stProblem='Finished, [!!] lines need attention'; stPartial='Finished, with [?] warnings'
  hsUnknown='UNKNOWN (could not be read)'; hsOtherAv='Defender not active (another antivirus may be in use), not scored'
  hsCoverage='Data coverage: measured / total items'
  netPartial='Some network commands returned an error code; see the lines above. Restart and try again.'
  netSaved='Current IP/DNS settings saved to'
  rpWarn='NO restore point. The following operations may not be reversible.'
  rpNote='Note: a restore point is not a backup of your personal files.'
  confUpdAll='In order: you choose which programs to update, a restore point is created, then the selected programs, Store/Office/Defender and Windows Update are installed. This can take 10-40 minutes. Installing programs means accepting their license agreements. A restore point is not a backup of personal files. Start?'
  wgNone='No programs to update.'; wgPickOk='Update Selected'
  wgPickHint='Programs to update are ticked. Untick what you do not want. Installing means accepting the related license agreements.'
  wgSkipped='package(s) could not be listed because the id was unreadable'; wgPkgOk='updated'; wgPkgFail='update failed, code'
  tskWingetSel='Update selected programs'
  updManual='For security the program does not update itself automatically. Download the new version from the official page'
  updAsk='A new version is available. Open the official download page in the browser?'
  crashRecover='WARNING: the previous session ended unexpectedly while this task was running'
  crashRecover2='If it was a task that touches system files, running "Windows Repair" and "Crash / Shutdown Diagnosis" is recommended.'
}
$global:Lang = if ((Get-Culture).TwoLetterISOLanguageName -eq 'tr') { 'tr' } else { 'en' }
function L([string]$k) { $global:T[$global:Lang][$k] }

# ---------------------------------------------------------------------
#  BACKGROUND TASKS (each runs as a separate job, UI never freezes)
# ---------------------------------------------------------------------
$global:JobInfo = {
  param($S)
  $os  = Get-CimInstance Win32_OperatingSystem
  $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
  "$($S.pcName): $env:COMPUTERNAME"
  "$($S.os): $($os.Caption) ($($os.Version))"
  "CPU: $(([string]$cpu.Name).Trim())"
  $tot  = [math]::Round($os.TotalVisibleMemorySize / 1MB, 1)
  $freeR = [math]::Round($os.FreePhysicalMemory / 1MB, 1)
  "RAM: $tot GB  ($($S.free): $freeR GB)"
  $up = (Get-Date) - $os.LastBootUpTime
  "$($S.uptime): $([int][math]::Floor($up.TotalDays))d $($up.Hours)h $($up.Minutes)m"
  if ($up.TotalDays -ge 7) { "  [?] $($S.rebootTip)" }
  foreach ($d in @(Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3')) {
    if (-not $d.Size) { continue }
    $t = [math]::Round($d.Size / 1GB, 1); $f = [math]::Round($d.FreeSpace / 1GB, 1)
    $p = [math]::Round($d.FreeSpace * 100 / $d.Size)
    "$($S.disk) $($d.DeviceID)  $f / $t GB $($S.free) ($p%)"
    if ($p -lt 10) { "  [!!] $($S.lowDisk)" }
  }
  try {
    $m = Get-MpComputerStatus -ErrorAction Stop
    "Windows Defender: " + $(if ($m.AntivirusEnabled) { $S.on } else { $S.off })
    "$($S.rtp): " + $(if ($m.RealTimeProtectionEnabled) { $S.on } else { $S.off })
    "$($S.sigDate): $($m.AntivirusSignatureLastUpdated)"
    if ($m.AntivirusSignatureLastUpdated -and ((Get-Date) - $m.AntivirusSignatureLastUpdated).TotalDays -gt 3) { "  [?] $($S.sigOld)" }
  } catch { "Windows Defender: $($S.defMissing)" }
  try {
    foreach ($fw in @(Get-NetFirewallProfile -ErrorAction Stop)) {
      "$($S.firewall) ($($fw.Name)): " + $(if ($fw.Enabled) { $S.on } else { $S.off })
    }
  } catch {}
}

$global:JobScan = {
  param($S, $Type)
  try { $m = Get-MpComputerStatus -ErrorAction Stop } catch { "[!!] $($S.defMissing)"; return }
  if (-not $m.AntivirusEnabled) { "[!!] $($S.defOff)"; return }
  $S.sigUpdate
  try { Update-MpSignature -ErrorAction Stop; "[OK] $($S.ok)" } catch { "[?] $($S.sigFail)" }
  $before = $null
  try { $before = @(Get-MpThreatDetection -ErrorAction Stop | ForEach-Object { $_.DetectionID }) } catch { $before = $null }
  "$($S.scanStart)..."
  try { Start-MpScan -ScanType $Type -ErrorAction Stop } catch { "[!!] $($_.Exception.Message)"; return }
  # Read the results back. If Defender cannot be queried the scan is NOT reported as clean.
  $det = $null; $all = $null
  try { $det = @(Get-MpThreatDetection -ErrorAction Stop); $all = @(Get-MpThreat -ErrorAction Stop) }
  catch { "[?]  $($S.scanUnverified)"; return }
  $act = @($all | Where-Object { $_.IsActive })
  if ($null -eq $before) {
    if ($act.Count -eq 0) { "[?]  $($S.scanUnverified)"; return }
    $new = @()
  } else { $new = @($det | Where-Object { $before -notcontains $_.DetectionID }) }
  if ($new.Count -eq 0 -and $act.Count -eq 0) { "[OK] $($S.clean)"; return }
  "[!!] $($S.found): $([math]::Max($new.Count, $act.Count))"
  foreach ($d in $new) {
    $n = ($all | Where-Object { $_.ThreatID -eq $d.ThreatID } | Select-Object -First 1).ThreatName
    "     - $n"
    foreach ($r in @($d.Resources)) { "       $r" }
  }
  if ($act.Count -gt 0) {
    foreach ($a in $act) { "[!!] $($S.active): $($a.ThreatName)" }
    try { Remove-MpThreat -ErrorAction Stop } catch {}
    # Verify the removal instead of trusting the command.
    $still = $null
    try { $still = @(Get-MpThreat -ErrorAction Stop | Where-Object { $_.IsActive }) } catch { $still = $null }
    if ($null -eq $still) { "[?]  $($S.scanUnverified)" }
    elseif ($still.Count -eq 0) { "[OK] $($S.removed)" }
    else { "[!!] $($S.removeTip)" }
  } else {
    $bad = @($new | Where-Object { -not $_.ActionSuccess })
    if ($bad.Count -eq 0) { "[OK] $($S.removed)" } else { "[!!] $($S.removeTip)" }
  }
}

$global:JobOffline = {
  param($S)
  try { Start-MpWDOScan -ErrorAction Stop; "[OK] $($S.offlineMsg)" } catch { "[!!] $($S.defMissing)" }
}

$global:JobHistory = {
  param($S)
  $d = @(Get-MpThreatDetection -ErrorAction SilentlyContinue)
  if ($d.Count -eq 0) { "[OK] $($S.histNone)"; return }
  $all = @(Get-MpThreat -ErrorAction SilentlyContinue)
  "$($S.histTitle):"
  foreach ($x in ($d | Sort-Object InitialDetectionTime -Descending | Select-Object -First 25)) {
    $n  = ($all | Where-Object { $_.ThreatID -eq $x.ThreatID } | Select-Object -First 1).ThreatName
    $st = if ($x.ActionSuccess) { $S.resolved } else { $S.unresolved }
    "  {0:yyyy-MM-dd HH:mm}  {1}  [{2}]" -f $x.InitialDetectionTime, $n, $st
  }
}

$global:JobTrace = {
  param($S)
  $sus = 0
  $S.legend
  ""
  "== $($S.chkStartup) =="
  foreach ($i in @(Get-CimInstance Win32_StartupCommand -ErrorAction SilentlyContinue)) {
    $cmd = [string]$i.Command
    if ($cmd -match '^\s*"([^"]+)"') { $path = $matches[1] }
    elseif ($cmd -match '^\s*(.+?\.(exe|bat|cmd|vbs|js|ps1|scr|com))(\s|$)') { $path = $matches[1] }
    else { $path = $cmd }
    $path = [Environment]::ExpandEnvironmentVariables($path)
    $hi = @(); $lo = @()
    if ($cmd -match '(?i)\\(Temp|Tmp)\\') { $hi += $S.fTemp }
    if ($cmd -match '(?i)(-enc\b|-encodedcommand|frombase64|mshta|wscript|cscript|\.vbs\b|\.js\b|\.scr\b)') { $hi += $S.fScript }
    if (Test-Path -LiteralPath $path -PathType Leaf -ErrorAction SilentlyContinue) {
      $sig = Get-AuthenticodeSignature -LiteralPath $path -ErrorAction SilentlyContinue
      if ($sig -and $sig.Status -ne 'Valid') { $lo += $S.fUnsigned }
    } elseif ($path -match '\\') { $lo += $S.fMissing }
    if ($hi.Count) { $sus++; $mark = '[!!]' } elseif ($lo.Count) { $mark = '[?] ' } else { $mark = '[OK]' }
    "  $mark $($i.Name)  ->  $cmd"
    if ($hi.Count -or $lo.Count) { "         " + (($hi + $lo) -join ', ') }
  }
  ""
  "== $($S.chkTasks) =="
  $taskHit = 0
  foreach ($tk in @(Get-ScheduledTask -ErrorAction SilentlyContinue | Where-Object { $_.TaskPath -notlike '\Microsoft\*' -and $_.State -ne 'Disabled' })) {
    foreach ($a in @($tk.Actions)) {
      $e = "$($a.Execute) $($a.Arguments)"
      if ($e -match '(?i)\\AppData\\Local\\Temp\\|\\Windows\\Temp\\|-enc\b|-encodedcommand|frombase64|mshta|wscript|cscript|\.vbs\b|\.js\b') {
        $sus++; $taskHit++
        "  [!!] $($tk.TaskPath)$($tk.TaskName)  ->  $e"
      }
    }
  }
  if ($taskHit -eq 0) { "  [OK] $($S.none)" }
  ""
  "== $($S.chkHosts) =="
  $hostsHit = 0
  $hp = "$env:windir\System32\drivers\etc\hosts"
  foreach ($ln in @(Get-Content -LiteralPath $hp -ErrorAction SilentlyContinue)) {
    $x = $ln.Trim()
    if ($x -eq '' -or $x.StartsWith('#')) { continue }
    if ($x -match '^(127\.0\.0\.1|::1)\s+localhost\s*$') { continue }
    $hostsHit++
    if ($x -match '^(127\.0\.0\.1|0\.0\.0\.0|::1)\s') { "  [?]  $x   ($($S.hostsBlock))" }
    else { $sus++; "  [!!] $x   ($($S.hostsRedirect))" }
  }
  if ($hostsHit -eq 0) { "  [OK] $($S.none)" }
  ""
  "== $($S.chkProxy) =="
  $is = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings' -ErrorAction SilentlyContinue
  if ($is.ProxyEnable -eq 1) { $sus++; "  [!!] $($S.proxyOn): $($is.ProxyServer)" }
  elseif ($is.AutoConfigURL) { $sus++; "  [!!] $($S.pacOn): $($is.AutoConfigURL)" }
  else { "  [OK] $($S.proxyOff)" }
  ""
  "== $($S.chkExcl) =="
  try {
    $pref = Get-MpPreference -ErrorAction Stop
    $ex = @($pref.ExclusionPath) + @($pref.ExclusionProcess) + @($pref.ExclusionExtension) | Where-Object { $_ }
    if ($ex.Count) { $sus++; "  [!!] $($S.exclFound)"; foreach ($e in $ex) { "       $e" } }
    else { "  [OK] $($S.none)" }
  } catch { "  [?]  $($S.defMissing)" }
  ""
  if ($sus -eq 0) { "[OK] $($S.traceOk)" } else { "[!!] $sus $($S.traceWarn)" }
}

$global:JobClean = {
  param($S, $Recycle, $Browser, $Diag)
  function Fmt([double]$b) { if ($b -ge 1GB) { '{0:N2} GB' -f ($b / 1GB) } else { '{0:N1} MB' -f ($b / 1MB) } }
  function Size($p) {
    $s = (Get-ChildItem -LiteralPath $p -Recurse -Force -File -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum
    if ($s) { [double]$s } else { [double]0 }
  }
  function Wipe-Dir([string]$root, [string[]]$allowed) {
    # Deletes the CONTENTS of $root and returns the bytes freed.
    # Safety: the path must be inside an allowed root, the root must not be a junction/symlink,
    # and junctions/symlinks found inside are never followed and never deleted.
    $freed = [double]0
    if (-not $root) { return $freed }
    try { $full = [IO.Path]::GetFullPath($root).TrimEnd('\') } catch { return $freed }
    $ok = $false
    foreach ($a in @($allowed)) {
      if (-not $a) { continue }
      $af = [IO.Path]::GetFullPath($a).TrimEnd('\')
      if ($full.Equals($af, [StringComparison]::OrdinalIgnoreCase) -or $full.StartsWith($af + '\', [StringComparison]::OrdinalIgnoreCase)) { $ok = $true }
    }
    if (-not $ok) { return $freed }
    $di = New-Object System.IO.DirectoryInfo $full
    if (-not $di.Exists) { return $freed }
    if ($di.Attributes -band [IO.FileAttributes]::ReparsePoint) { return $freed }
    $stack = New-Object System.Collections.Stack
    $dirs = New-Object System.Collections.ArrayList
    $stack.Push($di)
    while ($stack.Count -gt 0) {
      $d = $stack.Pop()
      $items = $null
      try { $items = $d.GetFileSystemInfos() } catch { continue }
      foreach ($it in $items) {
        if ($it.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        if ($it -is [System.IO.DirectoryInfo]) { $stack.Push($it); [void]$dirs.Add($it.FullName) }
        else {
          $len = [double]$it.Length
          try { if ($it.IsReadOnly) { $it.IsReadOnly = $false }; $it.Delete(); $freed += $len } catch {}
        }
      }
    }
    for ($i = $dirs.Count - 1; $i -ge 0; $i--) { try { [IO.Directory]::Delete($dirs[$i], $false) } catch {} }
    $freed
  }
  # Only the profile of the current user is cleaned (files of other users are never touched).
  $me = $env:USERPROFILE
  $local = Join-Path $me 'AppData\Local'
  $allowed = @((Join-Path $local 'Temp'), (Join-Path $local 'Microsoft\Windows\INetCache'), (Join-Path $local 'CrashDumps'),
               (Join-Path $local 'Google\Chrome\User Data'), (Join-Path $local 'Microsoft\Edge\User Data'),
               (Join-Path $local 'BraveSoftware\Brave-Browser\User Data'), (Join-Path $local 'Vivaldi\User Data'),
               (Join-Path $local 'Opera Software'), (Join-Path $local 'Mozilla\Firefox\Profiles'),
               "$env:windir\Temp", "$env:windir\SoftwareDistribution\Download",
               "$env:ProgramData\Microsoft\Windows\WER\ReportArchive", "$env:ProgramData\Microsoft\Windows\WER\ReportQueue")
  function Wipe($paths) { $f = [double]0; foreach ($p in @($paths)) { $f += (Wipe-Dir $p $allowed) }; $f }
  $total = [double]0

  $r = Wipe @(Join-Path $local 'Temp'); $total += $r; "  $($S.cTemp): $(Fmt $r)"
  $r = Wipe @("$env:windir\Temp"); $total += $r; "  $($S.cWin): $(Fmt $r)"
  $r = Wipe @(Join-Path $local 'Microsoft\Windows\INetCache'); $total += $r; "  $($S.cIE): $(Fmt $r)"

  # Windows Update cache: skipped while an update is being installed; services return to their previous state.
  $busy = $false
  try { $busy = [bool](New-Object -ComObject Microsoft.Update.Installer).IsBusy } catch {}
  if (Get-Process -Name TiWorker -ErrorAction SilentlyContinue) { $busy = $true }
  if ((Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
      (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')) { $busy = $true }
  if ($busy) { "  $($S.cUpdate): $($S.cSkipBusy)" }
  else {
    $was = @()
    foreach ($sn in 'wuauserv', 'bits') {
      $sv = Get-Service -Name $sn -ErrorAction SilentlyContinue
      if ($sv -and $sv.Status -eq 'Running') { $was += $sn; Stop-Service -Name $sn -Force -ErrorAction SilentlyContinue }
    }
    $r = Wipe @("$env:windir\SoftwareDistribution\Download")
    foreach ($sn in $was) { Start-Service -Name $sn -ErrorAction SilentlyContinue }
    $total += $r; "  $($S.cUpdate): $(Fmt $r)"
  }

  # Diagnostic records (crash dumps, error reports) are kept unless the user ticked the option,
  # and dumps newer than 30 days are always kept.
  if ($Diag) {
    $r = Wipe @("$env:ProgramData\Microsoft\Windows\WER\ReportArchive", "$env:ProgramData\Microsoft\Windows\WER\ReportQueue")
    $cut = (Get-Date).AddDays(-30); $kept = 0
    $old = @(Get-ChildItem -LiteralPath "$env:windir\Minidump" -File -Force -ErrorAction SilentlyContinue)
    $old += @(Get-ChildItem -LiteralPath (Join-Path $local 'CrashDumps') -File -Force -ErrorAction SilentlyContinue)
    $old += @(Get-Item -LiteralPath "$env:windir\MEMORY.DMP" -Force -ErrorAction SilentlyContinue)
    foreach ($mf in $old) {
      if (-not $mf) { continue }
      if ($mf.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
      if ($mf.LastWriteTime -ge $cut) { $kept++; continue }
      $sz = $mf.Length
      Remove-Item -LiteralPath $mf.FullName -Force -ErrorAction SilentlyContinue
      if (-not (Test-Path -LiteralPath $mf.FullName)) { $r += $sz }
    }
    $total += $r; "  $($S.cErr): $(Fmt $r)"
    if ($kept -gt 0) { "     $($S.cDumpKept)" }
  } else { "  $($S.cErr): $($S.cDiagKept)" }

  if (Get-Command Delete-DeliveryOptimizationCache -ErrorAction SilentlyContinue) {
    $dop = "$env:windir\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"
    $b = Size $dop
    Delete-DeliveryOptimizationCache -Force -ErrorAction SilentlyContinue
    $r = [math]::Max(0, $b - (Size $dop)); $total += $r; "  $($S.cDO): $(Fmt $r)"
  }

  if ($Browser) {
    $bp = @()
    $bases = @((Join-Path $local 'Google\Chrome\User Data'), (Join-Path $local 'Microsoft\Edge\User Data'),
               (Join-Path $local 'BraveSoftware\Brave-Browser\User Data'), (Join-Path $local 'Vivaldi\User Data'))
    foreach ($base in $bases) {
      if (-not (Test-Path -LiteralPath $base)) { continue }
      foreach ($pr in @(Get-ChildItem -LiteralPath $base -Directory -Force -ErrorAction SilentlyContinue)) {
        if ($pr.Name -match '^(Default|Profile \d+|Guest Profile)$') {
          $bp += "$($pr.FullName)\Cache"; $bp += "$($pr.FullName)\Code Cache"; $bp += "$($pr.FullName)\GPUCache"
        }
      }
    }
    $bp += (Join-Path $local 'Opera Software\Opera Stable\Cache')
    $bp += (Join-Path $local 'Opera Software\Opera GX Stable\Cache')
    foreach ($fx in @(Get-ChildItem (Join-Path $local 'Mozilla\Firefox\Profiles') -Directory -ErrorAction SilentlyContinue)) {
      $bp += "$($fx.FullName)\cache2"
    }
    $r = Wipe $bp; $total += $r; "  $($S.cBrowser): $(Fmt $r)"
  }

  if ($Recycle) {
    $drives = @(Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3' | ForEach-Object { $_.DeviceID + '\$Recycle.Bin' })
    $b = [double]0; foreach ($d in $drives) { $b += Size $d }
    Clear-RecycleBin -Force -ErrorAction SilentlyContinue
    $a = [double]0; foreach ($d in $drives) { $a += Size $d }
    $r = [math]::Max(0, $b - $a); $total += $r; "  $($S.cRecycle): $(Fmt $r)"
  }
  ""
  "[OK] $($S.freed): $(Fmt $total)"
  "     $($S.inUse)"
}

$global:JobSpeed = {
  param($S)
  ipconfig /flushdns | Out-Null
  "[OK] $($S.dns)"
  $bat = Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue
  if ($bat) { "[--] $($S.powerLaptop)" }
  else {
    powercfg /setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) { "[OK] $($S.power)" } else { "[--] $($S.powerNA)" }
  }
  foreach ($v in @(Get-Volume -ErrorAction SilentlyContinue | Where-Object { $_.DriveType -eq 'Fixed' -and $_.DriveLetter -and $_.FileSystem -eq 'NTFS' })) {
    try { Optimize-Volume -DriveLetter $v.DriveLetter -ErrorAction Stop; "[OK] $($S.optimize): $($v.DriveLetter):" }
    catch { "[?]  $($v.DriveLetter): $($_.Exception.Message)" }
  }
  $cnt = @(Get-CimInstance Win32_StartupCommand -ErrorAction SilentlyContinue).Count
  "$($S.startupCount): $cnt"
  if ($cnt -gt 8) { "  [?] $($S.startupMany)" }
  ""
  "$($S.topRam):"
  Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 8 | ForEach-Object {
    "  {0,-32} {1,8:N0} MB" -f $_.ProcessName, ($_.WorkingSet64 / 1MB)
  }
}

$global:JobRestore = {
  param($S)
  try {
    Enable-ComputerRestore -Drive "$env:SystemDrive\" -ErrorAction SilentlyContinue
    $w = $null
    Checkpoint-Computer -Description 'MahmutCandan PC Care' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop -WarningAction SilentlyContinue -WarningVariable w
    if ($w) { "[OK] $($S.rpSkip)" } else { "[OK] $($S.rpOk)" }
  } catch {
    "[!!] $($S.rpFail): $($_.Exception.Message)"
    "[!!] $($S.rpWarn)"
  }
  "     $($S.rpNote)"
}

$global:JobRepair = {
  param($S)
  $S.dism
  $o = & "$env:windir\System32\Dism.exe" /Online /Cleanup-Image /RestoreHealth 2>&1
  $c = $LASTEXITCODE
  $o | ForEach-Object { ([string]$_) -replace "`0", '' } | Where-Object { $_ -match '\w' -and $_ -notmatch '\[=' } | Select-Object -Last 2 | ForEach-Object { "     $_" }
  if ($c -eq 0) { "[OK] DISM: $($S.repairOk)" } else { "[!!] DISM: $($S.repairFail) $c" }
  ""
  $S.sfc
  $o = & "$env:windir\System32\sfc.exe" /scannow 2>&1
  $c = $LASTEXITCODE
  $o | ForEach-Object { ([string]$_) -replace "`0", '' } | Where-Object { $_ -match '\w' } | Select-Object -Last 3 | ForEach-Object { "     $_" }
  if ($c -eq 0) { "[OK] SFC: $($S.repairOk)" } else { "[?]  SFC: $($S.repairFail) $c" }
}

$global:JobDisk = {
  param($S)
  "$($S.diskTitle):"
  foreach ($p in @(Get-PhysicalDisk -ErrorAction SilentlyContinue)) {
    "  {0} | {1} | {2} GB | {3}: {4}" -f $p.FriendlyName, $p.MediaType, [math]::Round($p.Size / 1GB), $S.health, $p.HealthStatus
    try {
      $rc = Get-StorageReliabilityCounter -PhysicalDisk $p -ErrorAction Stop
      if ($rc.Temperature) { "      $($S.temp): $($rc.Temperature) C" }
      if ($rc.Wear) { "      $($S.wear): $($rc.Wear)%" }
    } catch {}
    if ([string]$p.HealthStatus -ne 'Healthy') { "  [!!] $($S.diskWarn)" }
  }
}

$global:JobWingetList = {
  param($S)
  if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { "[!!] $($S.wgMissing)"; return }
  function Parse-WingetTable([string[]]$lines) {
    # Rows are read from the right: ... <id> <version> <available> <source>. This does not depend on
    # the (localized) header. Rows whose id is truncated or unreadable are reported as skipped.
    $res = New-Object System.Collections.ArrayList
    $skip = 0
    $start = 0
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -match '^-{10,}\s*$') { $start = $i + 1; break } }
    for ($j = $start; $j -lt $lines.Count; $j++) {
      $ln = ([string]$lines[$j]).TrimEnd()
      if ($ln -notmatch '\s(winget|msstore)$') { continue }
      $tk = @($ln -split '\s+' | Where-Object { $_ })
      if ($tk.Count -lt 5) { continue }
      $n = $tk.Count
      $new = $tk[$n - 2]; $cur = $tk[$n - 3]; $idIx = $n - 4
      if ($tk[$idIx] -eq '<' -and $idIx -ge 2) { $cur = '< ' + $cur; $idIx-- }
      $id = $tk[$idIx]
      if ($id -notmatch '^[A-Za-z0-9][A-Za-z0-9_+\-]*(\.[A-Za-z0-9_+\-]+)+$' -and $id -notmatch '^[A-Z0-9]{12}$') { $skip++; continue }
      $name = ($tk[0..($idIx - 1)] -join ' ')
      [void]$res.Add(('{0}|{1}|{2}|{3}|{4}' -f $name, $id, $cur, $new, $tk[$n - 1]))
    }
    [void]$res.Add("SKIP|$skip")
    , $res.ToArray()
  }
  & winget source update --disable-interactivity 2>&1 | Out-Null
  $raw = @(& winget upgrade --include-unknown --accept-source-agreements --disable-interactivity 2>&1 | ForEach-Object { [string]$_ })
  $S.wgList
  foreach ($l in $raw) {
    $t = $l.TrimEnd()
    if ($t.Trim() -and $t -notmatch '^[\s\\|/\-]*$' -and $t -notmatch ('[' + [char]0x2580 + '-' + [char]0x259F + ']')) { "  $t" }
  }
  foreach ($p in (Parse-WingetTable $raw)) { "@@PKG|$p" }
}

$global:JobWingetSel = {
  param($S, $List)
  if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { "[!!] $($S.wgMissing)"; return }
  filter Clean {
    $t = ([string]$_).TrimEnd()
    if ($t.Trim() -and $t -notmatch '^[\s\\|/\-]*$' -and $t -notmatch ('[' + [char]0x2580 + '-' + [char]0x259F + ']')) { "     $t" }
  }
  foreach ($item in @(([string]$List) -split ';')) {
    $p = $item -split '\|'
    if ($p.Count -lt 3) { continue }
    ">> $($p[0])"
    $wa = @('upgrade', '--id', $p[1], '-e', '--source', $p[2], '--include-unknown', '--silent', '--accept-source-agreements', '--accept-package-agreements', '--disable-interactivity')
    & winget @wa 2>&1 | Clean
    $c = $LASTEXITCODE
    if ($c -eq 0 -or $c -eq -1978335189) { '[OK] {0}: {1}' -f $p[0], $S.wgPkgOk }
    else { '[!!] {0}: {1} {2}' -f $p[0], $S.wgPkgFail, $c }
  }
}

$global:JobWU = {
  param($S)
  try {
    $ses = New-Object -ComObject Microsoft.Update.Session
    $ses.ClientApplicationID = 'MahmutCandan PC Care'
    $S.wuSearch
    $res = $ses.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0 and Type='Software' and BrowseOnly=0")
    if ($res.Updates.Count -eq 0) { "[OK] $($S.wuNone)"; return }
    $col = New-Object -ComObject Microsoft.Update.UpdateColl
    foreach ($u in $res.Updates) {
      "   - $($u.Title)"
      if (-not $u.EulaAccepted) { $u.AcceptEula() }
      [void]$col.Add($u)
    }
    $S.wuDown
    $dl = $ses.CreateUpdateDownloader(); $dl.Updates = $col; [void]$dl.Download()
    $S.wuInst
    $ins = $ses.CreateUpdateInstaller(); $ins.Updates = $col; $ir = $ins.Install()
    $rc = [int]$ir.ResultCode
    if ($rc -eq 2) { "[OK] $($S.wuDone): $($col.Count)" }
    elseif ($rc -eq 3) { "[?]  $($S.wuPartial)" }
    else { "[!!] $($S.wuFail): $rc" }
    if ($ir.RebootRequired) { "[?]  $($S.wuReboot)" }
  } catch {
    "[?]  $($S.wuFail): $($_.Exception.Message)"
    try { Start-Process 'ms-settings:windowsupdate'; "     $($S.wuOpen)" } catch {}
  }
}

$global:JobCrash = {
  param($S)
  $now = Get-Date; $from = $now.AddDays(-14)
  $bugNames = @{
    0x0A='IRQL_NOT_LESS_OR_EQUAL'; 0x1A='MEMORY_MANAGEMENT'; 0x1E='KMODE_EXCEPTION_NOT_HANDLED'
    0x3B='SYSTEM_SERVICE_EXCEPTION'; 0x50='PAGE_FAULT_IN_NONPAGED_AREA'; 0x7A='KERNEL_DATA_INPAGE_ERROR'
    0x7E='SYSTEM_THREAD_EXCEPTION_NOT_HANDLED'; 0x9F='DRIVER_POWER_STATE_FAILURE'; 0xA0='INTERNAL_POWER_ERROR'
    0xC2='BAD_POOL_CALLER'; 0xD1='DRIVER_IRQL_NOT_LESS_OR_EQUAL'; 0xEF='CRITICAL_PROCESS_DIED'
    0x101='CLOCK_WATCHDOG_TIMEOUT'; 0x116='VIDEO_TDR_FAILURE'; 0x119='VIDEO_SCHEDULER_INTERNAL_ERROR'
    0x124='WHEA_UNCORRECTABLE_ERROR'; 0x133='DPC_WATCHDOG_VIOLATION'; 0x139='KERNEL_SECURITY_CHECK_FAILURE'
    0x13A='KERNEL_MODE_HEAP_CORRUPTION'; 0x141='VIDEO_ENGINE_TIMEOUT_DETECTED'; 0x154='UNEXPECTED_STORE_EXCEPTION'
  }
  function Short([string]$m, [int]$n) { $m = $m -replace '\s+', ' '; if ($m.Length -gt $n) { $m.Substring(0, $n) + '...' } else { $m } }
  function Show([string]$title, [hashtable]$filter, [int]$max) {
    $ev = @()
    $provs = @($filter['ProviderName'])
    if ($provs.Count -gt 1) {
      # one query per provider: a provider name missing on this PC must not cancel the others
      foreach ($p in $provs) { $f2 = $filter.Clone(); $f2['ProviderName'] = $p; $ev += @(Get-WinEvent -FilterHashtable $f2 -MaxEvents $max -ErrorAction SilentlyContinue) }
      $ev = @($ev | Sort-Object TimeCreated -Descending | Select-Object -First $max)
    } else { $ev = @(Get-WinEvent -FilterHashtable $filter -MaxEvents $max -ErrorAction SilentlyContinue) }
    if ($ev.Count -eq 0) { return }
    ""
    "== $title =="
    foreach ($e in $ev) { "  {0:yyyy-MM-dd HH:mm}  [{1} {2}]  {3}" -f $e.TimeCreated, $e.ProviderName, $e.Id, (Short ([string]$e.Message) 260) }
  }
  $os = Get-CimInstance Win32_OperatingSystem
  "$($S.crLastBoot): $($os.LastBootUpTime.ToString('yyyy-MM-dd HH:mm'))"
  ""
  "== $($S.crKp) =="
  $kp = @(Get-WinEvent -FilterHashtable @{LogName='System'; ProviderName='Microsoft-Windows-Kernel-Power'; Id=41; StartTime=$from} -MaxEvents 15 -ErrorAction SilentlyContinue)
  if ($kp.Count -eq 0) { "  [OK] $($S.crNone)" }
  foreach ($e in $kp) {
    $d = @{}
    try { foreach ($n in ([xml]$e.ToXml()).Event.EventData.Data) { $d[[string]$n.Name] = [string]$n.'#text' } } catch {}
    $bc = 0; $pb = 0; $sl = $false
    try { $bc = [int64]$d['BugcheckCode'] } catch {}
    try { $pb = [int64]$d['PowerButtonTimestamp'] } catch {}
    if ($d['SleepInProgress'] -and $d['SleepInProgress'] -notmatch '^(0|false)$') { $sl = $true }
    "  [!!] {0:yyyy-MM-dd HH:mm:ss}" -f $e.TimeCreated
    if ($bc -ne 0) {
      $nm = if ($bugNames.ContainsKey([int]$bc)) { $bugNames[[int]$bc] } else { '' }
      "       $($S.crBsod): 0x{0:X} {1}" -f $bc, $nm
    } elseif ($pb -ne 0) { "       $($S.crButton)" }
    else { "       $($S.crPower)" }
    if ($sl) { "       $($S.crSleep)" }
  }
  Show $S.crBug @{LogName='System'; ProviderName='Microsoft-Windows-WER-SystemErrorReporting'; StartTime=$from} 8
  Show $S.crWhea @{LogName='System'; ProviderName='Microsoft-Windows-WHEA-Logger'; StartTime=$from} 10
  Show $S.crGpu @{LogName='System'; ProviderName='Display','nvlddmkm','amdkmdag','amdwddmg','igfx'; StartTime=$from} 10
  Show $S.crDisk @{LogName='System'; ProviderName='disk','Ntfs','volmgr','stornvme','storahci'; Level=1,2; StartTime=$from} 10
  Show $S.crPlanned @{LogName='System'; Id=1074; StartTime=$now.AddDays(-3)} 8
  ""
  "== $($S.crDumps) =="
  $df = @(Get-ChildItem -LiteralPath "$env:windir\Minidump" -File -Force -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 8)
  $df += @(Get-Item -LiteralPath "$env:windir\MEMORY.DMP" -Force -ErrorAction SilentlyContinue)
  $dn = 0
  foreach ($f in $df) { if ($f) { $dn++; "  {0}  ({1:yyyy-MM-dd HH:mm}, {2:N0} KB)" -f $f.FullName, $f.LastWriteTime, ($f.Length / 1KB) } }
  if ($dn -eq 0) { "  -" }
  ""
  "== $($S.crDrv) =="
  foreach ($g in @(Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue)) {
    $dd = if ($g.DriverDate) { $g.DriverDate.ToString('yyyy-MM-dd') } else { '?' }
    "  $($g.Name)  |  $($g.DriverVersion)  ($dd)"
    if ($g.DriverDate -and ($now - $g.DriverDate).TotalDays -gt 180) { "  [?] $($S.crDrvOld)" }
  }
  ""
  if ($kp.Count -eq 0) { "[OK] $($S.crSum): $($S.crSumOk)" } else { "[!!] $($S.crSum): $($kp.Count) $($S.crSumBad)" }
}

$global:JobExtras = {
  param($S)
  try {
    $mdm = Get-CimInstance -Namespace 'root\cimv2\mdm\dmmap' -ClassName 'MDM_EnterpriseModernAppManagement_AppManagement01' -ErrorAction Stop
    $null = $mdm | Invoke-CimMethod -MethodName UpdateScanMethod -ErrorAction Stop
    "[OK] $($S.exStore)"
  } catch { "[?]  $($S.exStoreFail)" }
  $c2r = Join-Path $env:CommonProgramFiles 'microsoft shared\ClickToRun\OfficeC2RClient.exe'
  if (Test-Path -LiteralPath $c2r) {
    try { Start-Process -FilePath $c2r -ArgumentList '/update user displaylevel=false forceappshutdown=false' -ErrorAction Stop; "[OK] $($S.exOffice)" }
    catch { "[?]  Office: $($_.Exception.Message)" }
  } else { "[--] $($S.exNoOffice)" }
  try { Update-MpSignature -ErrorAction Stop; "[OK] $($S.exDef)" } catch { "[?]  $($S.sigFail)" }
}

$global:JobPending = {
  param($S)
  $p = (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
       (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
  if ($p) { "[?]  $($S.wuReboot)" } else { "[OK] $($S.noReboot)" }
}

$global:JobInstall = {
  param($S, $List)
  if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { "[!!] $($S.wgMissing)"; return }
  filter Clean {
    $t = ([string]$_).TrimEnd()
    if ($t.Trim() -and $t -notmatch '^[\s\\|/\-]*$' -and $t -notmatch ('[' + [char]0x2580 + '-' + [char]0x259F + ']')) { "     $t" }
  }
  foreach ($item in @(([string]$List) -split ';')) {
    $p = $item -split '\|'
    if ($p.Count -lt 3) { continue }
    $n = $p[0]
    ">> $n"
    $wa = @('install', '--id', $p[1], '-e', '--source', $p[2], '--silent', '--accept-source-agreements', '--accept-package-agreements', '--disable-interactivity')
    & winget @wa 2>&1 | Clean
    $c = $LASTEXITCODE
    if ($c -eq 0) { '[OK] {0}: {1}' -f $n, $S.appsOk }
    elseif ($c -eq -1978335189) { '[OK] {0}: {1}' -f $n, $S.appsSame }
    else { '[!!] {0}: {1} {2}' -f $n, $S.appsFail, $c }
  }
}

$global:JobHealth = {
  param($S)
  $score = 100; $tot = 0; $unk = 0
  $os = Get-CimInstance Win32_OperatingSystem
  $tot += 3   # disk space, uptime, RAM
  foreach ($d in @(Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3')) {
    if (-not $d.Size) { continue }
    $p = [math]::Round($d.FreeSpace * 100 / $d.Size)
    if ($p -lt 10) { $score -= 15; $m = '[!!]' } elseif ($p -lt 20) { $score -= 5; $m = '[?] ' } else { $m = '[OK]' }
    '{0} {1} {2} %{3}' -f $m, $S.hsDisk, $d.DeviceID, $p
  }
  $tot++
  $pds = @(Get-PhysicalDisk -ErrorAction SilentlyContinue)
  if ($pds.Count -eq 0) { $unk++; '[--] {0}: {1}' -f $S.hsDiskHealth, $S.hsUnknown }
  foreach ($pd in $pds) {
    $hs = [string]$pd.HealthStatus
    if ($hs -eq 'Healthy') { $m = '[OK]' } elseif ($hs -eq '' -or $hs -eq 'Unknown') { $unk++; $m = '[--]'; $hs = $S.hsUnknown } else { $score -= 30; $m = '[!!]' }
    '{0} {1}: {2} ({3})' -f $m, $S.hsDiskHealth, $hs, $pd.FriendlyName
  }
  $up = [int][math]::Floor(((Get-Date) - $os.LastBootUpTime).TotalDays)
  if ($up -ge 7) { $score -= 5; $m = '[?] ' } else { $m = '[OK]' }
  '{0} {1}: {2}' -f $m, $S.hsUptime, $up
  $ram = [math]::Round(100 - ($os.FreePhysicalMemory * 100 / $os.TotalVisibleMemorySize))
  if ($ram -gt 85) { $score -= 5; $m = '[?] ' } else { $m = '[OK]' }
  '{0} {1}: %{2}' -f $m, $S.hsRam, $ram
  $tot += 2
  try {
    $mp = Get-MpComputerStatus -ErrorAction Stop
    if ($mp.AntivirusEnabled) {
      if ($mp.RealTimeProtectionEnabled) { $m = '[OK]'; $v = $S.on } else { $score -= 15; $m = '[!!]'; $v = $S.off }
      '{0} {1}: {2}' -f $m, $S.hsDef, $v
      if ($mp.AntivirusSignatureLastUpdated) {
        $age = [int][math]::Floor(((Get-Date) - $mp.AntivirusSignatureLastUpdated).TotalDays)
        if ($age -gt 3) { $score -= 5; $m = '[?] ' } else { $m = '[OK]' }
        '{0} {1}: {2}' -f $m, $S.hsSig, $age
      } else { $unk++; '[--] {0}: {1}' -f $S.hsSig, $S.hsUnknown }
    } else { $unk += 2; '[--] {0}: {1}' -f $S.hsDef, $S.hsOtherAv }
  } catch { $unk += 2; '[--] {0}: {1}' -f $S.hsDef, $S.hsUnknown }
  $tot++
  try {
    $fwOff = @(Get-NetFirewallProfile -ErrorAction Stop | Where-Object { -not $_.Enabled }).Count
    if ($fwOff -gt 0) { $score -= 10; $m = '[!!]'; $v = $S.off } else { $m = '[OK]'; $v = $S.on }
    '{0} {1}: {2}' -f $m, $S.hsFw, $v
  } catch { $unk++; '[--] {0}: {1}' -f $S.hsFw, $S.hsUnknown }
  $pend = (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
          (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
  if ($pend) { $score -= 5; $m = '[?] '; $v = $S.hsYes } else { $m = '[OK]'; $v = $S.hsNo }
  '{0} {1}: {2}' -f $m, $S.hsReboot, $v
  $tot += 3   # pending restart, unexpected shutdowns, startup count
  $kp = 0; $kpRead = $true
  try { $kp = @(Get-WinEvent -FilterHashtable @{LogName='System'; ProviderName='Microsoft-Windows-Kernel-Power'; Id=41; StartTime=(Get-Date).AddDays(-14)} -MaxEvents 20 -ErrorAction Stop).Count }
  catch { if ($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound*') { $kpRead = $false } }
  if (-not $kpRead) { $unk++; '[--] {0}: {1}' -f $S.hsCrash, $S.hsUnknown }
  else {
    if ($kp -gt 0) { $score -= [math]::Min(30, 10 * $kp); $m = '[!!]' } else { $m = '[OK]' }
    '{0} {1}: {2}' -f $m, $S.hsCrash, $kp
  }
  $st = @(Get-CimInstance Win32_StartupCommand -ErrorAction SilentlyContinue).Count
  if ($st -gt 12) { $score -= 5; $m = '[?] ' } else { $m = '[OK]' }
  '{0} {1}: {2}' -f $m, $S.hsStartup, $st
  $hasBat = [bool](Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue)
  if ($hasBat) { $tot++ }
  try {
    $full = (Get-CimInstance -Namespace 'root\wmi' -ClassName BatteryFullChargedCapacity -ErrorAction Stop | Select-Object -First 1).FullChargedCapacity
    $des  = (Get-CimInstance -Namespace 'root\wmi' -ClassName BatteryStaticData -ErrorAction Stop | Select-Object -First 1).DesignedCapacity
    if ($full -and $des) {
      $bh = [math]::Min(100, [math]::Round($full * 100 / $des))
      if ($bh -lt 60) { $score -= 5; $m = '[?] ' } else { $m = '[OK]' }
      '{0} {1}: %{2}' -f $m, $S.hsBat, $bh
    } elseif ($hasBat) { $unk++; '[--] {0}: {1}' -f $S.hsBat, $S.hsUnknown }
  } catch { if ($hasBat) { $unk++; '[--] {0}: {1}' -f $S.hsBat, $S.hsUnknown } }
  if ($score -lt 0) { $score = 0 }
  ""
  '{0}: {1} / 100' -f $S.hsTitle, $score
  '{0}: {1} / {2}' -f $S.hsCoverage, ($tot - $unk), $tot
  if ($score -ge 85) { "[OK] $($S.hsGood)" } elseif ($score -ge 65) { "[?]  $($S.hsMid)" } else { "[!!] $($S.hsBad)" }
}

$global:JobBig = {
  param($S)
  "$($S.bigTitle):"
  $f = @(Get-ChildItem -LiteralPath "$env:SystemDrive\Users" -Recurse -File -Force -ErrorAction SilentlyContinue |
         Where-Object { $_.Length -gt 200MB } | Sort-Object Length -Descending | Select-Object -First 25)
  if ($f.Count -eq 0) { "  [OK] $($S.bigNone)"; return }
  foreach ($x in $f) { '  {0,8:N0} MB  {1}' -f ($x.Length / 1MB), $x.FullName }
  ""
  "  $($S.bigTip)"
}

$global:JobNet = {
  param($S, $DataDir)
  try {
    $bk = Join-Path $DataDir 'backups'
    $null = New-Item -ItemType Directory -Path $bk -Force -ErrorAction Stop
    $file = Join-Path $bk ('network-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.txt')
    $dump = @(& ipconfig /all 2>&1) + @('', '===== netsh interface ip show config =====') + @(& netsh interface ip show config 2>&1) + @('', '===== netsh winhttp show proxy =====') + @(& netsh winhttp show proxy 2>&1)
    [IO.File]::WriteAllLines($file, [string[]]($dump | ForEach-Object { [string]$_ }), (New-Object Text.UTF8Encoding $true))
    "[OK] $($S.netSaved): $file"
  } catch { "[?]  $($S.netSaved): -  ($($_.Exception.Message))" }
  $bad = 0
  & netsh winsock reset 2>&1 | Out-Null; $c = $LASTEXITCODE
  if ($c -eq 0) { '[OK] netsh winsock reset' } else { $bad++; '[!!] netsh winsock reset: {0}' -f $c }
  & netsh int ip reset 2>&1 | Out-Null; $c = $LASTEXITCODE
  if ($c -eq 0) { '[OK] netsh int ip reset' } else { $bad++; '[?]  netsh int ip reset: {0}' -f $c }
  & ipconfig /flushdns 2>&1 | Out-Null; $c = $LASTEXITCODE
  if ($c -eq 0) { '[OK] ipconfig /flushdns' } else { $bad++; '[!!] ipconfig /flushdns: {0}' -f $c }
  if ($bad -eq 0) { "[OK] $($S.netDone)" } else { "[?]  $($S.netPartial)" }
}

$global:JobBattery = {
  param($S)
  if (-not (Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue)) { "[--] $($S.batNone)"; return }
  $out = Join-Path $env:TEMP 'MahmutCandan_Battery_Report.html'
  & powercfg /batteryreport /output $out 2>&1 | Out-Null
  if (Test-Path -LiteralPath $out) { try { Start-Process -FilePath $out } catch {}; "[OK] $($S.batOk): $out" }
  else { "[?]  powercfg: $LASTEXITCODE" }
}

$global:JobBackup = {
  param($S)
  $dest = Join-Path ([Environment]::GetFolderPath('Desktop')) ('PC-Care-Yedek-' + (Get-Date -Format 'yyyyMMdd-HHmm'))
  $drv = Join-Path $dest 'Suruculer'
  try { $null = New-Item -ItemType Directory -Path $drv -Force -ErrorAction Stop } catch { "[!!] $($_.Exception.Message)"; return }
  $S.bkDrivers
  try {
    $n = @(Export-WindowsDriver -Online -Destination $drv -ErrorAction Stop).Count
    "[OK] $($S.bkDrvOk): $n"
  } catch { "[?]  $($S.bkDrvFail): $($_.Exception.Message)" }
  $json = Join-Path $dest 'programlar-winget.json'
  if (Get-Command winget -ErrorAction SilentlyContinue) {
    & winget export -o $json --accept-source-agreements --disable-interactivity 2>&1 | Out-Null
  }
  try {
    $keys = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'
    $lst = @(Get-ItemProperty $keys -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName } | Sort-Object DisplayName -Unique | ForEach-Object { '{0}  |  {1}' -f $_.DisplayName, $_.DisplayVersion })
    [IO.File]::WriteAllLines((Join-Path $dest 'programlar.txt'), [string[]]$lst, (New-Object Text.UTF8Encoding $true))
    "[OK] $($S.bkApps): $($lst.Count)"
  } catch { "[?]  $($S.bkAppsFail)" }
  "[OK] $($S.bkDone): $dest"
  "     $($S.bkTip)"
}

$global:JobUpdate = {
  param($Base, $Local)
  try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $wc = New-Object Net.WebClient
    $wc.Headers.Add('Cache-Control', 'no-cache')
    $rv = $wc.DownloadString("$Base/version.txt?nc=$([DateTime]::UtcNow.Ticks)").Trim()
    if ($rv -notmatch '^\d+(\.\d+){1,3}$') { return 'ERR' }
    if ([version]$rv -le [version]$Local) { return "SAME|$rv" }
    "NEW|$rv"
  } catch { 'ERR' }
}

# ---------------------------------------------------------------------
#  USER INTERFACE
# ---------------------------------------------------------------------
$cBg     = [System.Drawing.Color]::FromArgb(18, 22, 33)
$cPanel  = [System.Drawing.Color]::FromArgb(26, 31, 46)
$cBtn    = [System.Drawing.Color]::FromArgb(40, 48, 70)
$cBtnHov = [System.Drawing.Color]::FromArgb(58, 70, 100)
$cAccent = [System.Drawing.Color]::FromArgb(0, 120, 212)
$cGreen  = [System.Drawing.Color]::FromArgb(0, 150, 100)
$cText   = [System.Drawing.Color]::FromArgb(235, 238, 245)

$form = New-Object System.Windows.Forms.Form
$form.Text = "$global:AppName  v$global:AppVersion"
$form.Size = New-Object System.Drawing.Size(1050, 720)
$form.MinimumSize = New-Object System.Drawing.Size(900, 600)
$form.StartPosition = 'CenterScreen'
$form.BackColor = $cBg
$form.ForeColor = $cText
$form.Font = New-Object System.Drawing.Font('Segoe UI', 9.5)
$form.Icon = [System.Drawing.SystemIcons]::Shield

# PrtSc fix: Windows ignores the Print Screen key while an admin window is focused,
# so the program opens the screen capture tool itself.
$form.KeyPreview = $true
$form.Add_KeyUp({
  param($s, $e)
  if ($e.KeyCode -ne [System.Windows.Forms.Keys]::PrintScreen) { return }
  $snip = $null
  try { $snip = (Get-ItemProperty 'HKCU:\Control Panel\Keyboard' -Name PrintScreenKeyForSnippingEnabled -ErrorAction Stop).PrintScreenKeyForSnippingEnabled } catch {}
  if ($null -eq $snip) { $snip = if ([Environment]::OSVersion.Version.Build -ge 22000) { 1 } else { 0 } }
  if ($snip -eq 1) { try { Start-Process 'ms-screenclip:' } catch {} }
})

$global:UI = New-Object System.Collections.ArrayList
$global:Actions = New-Object System.Collections.ArrayList
$global:BtnMap = @{}
$global:CurKey = ''

# Log area (Fill - added first)
$global:LogBox = New-Object System.Windows.Forms.TextBox
$LogBox.Multiline = $true
$LogBox.ScrollBars = 'Vertical'
$LogBox.ReadOnly = $true
$LogBox.Dock = 'Fill'
$LogBox.BorderStyle = 'None'
$LogBox.BackColor = [System.Drawing.Color]::FromArgb(10, 13, 20)
$LogBox.ForeColor = [System.Drawing.Color]::FromArgb(190, 235, 200)
$LogBox.Font = New-Object System.Drawing.Font('Consolas', 10)
$form.Controls.Add($LogBox)

# Left menu
$left = New-Object System.Windows.Forms.FlowLayoutPanel
$left.Dock = 'Left'
$left.Width = 320
$left.FlowDirection = 'TopDown'
$left.WrapContents = $false
$left.AutoScroll = $true
$left.Padding = New-Object System.Windows.Forms.Padding(14, 6, 8, 10)
$left.BackColor = $cPanel
$form.Controls.Add($left)

# Header
$header = New-Object System.Windows.Forms.Panel
$header.Dock = 'Top'
$header.Size = New-Object System.Drawing.Size($form.ClientSize.Width, 74)
$header.BackColor = $cAccent
$lblTitle = New-Object System.Windows.Forms.Label
$lblTitle.Text = $global:AppName
$lblTitle.Font = New-Object System.Drawing.Font('Segoe UI', 18, [System.Drawing.FontStyle]::Bold)
$lblTitle.ForeColor = [System.Drawing.Color]::White
$lblTitle.AutoSize = $true
$lblTitle.Location = New-Object System.Drawing.Point(16, 6)
$header.Controls.Add($lblTitle)
$lblSub = New-Object System.Windows.Forms.Label
$lblSub.ForeColor = [System.Drawing.Color]::FromArgb(220, 235, 255)
$lblSub.AutoSize = $true
$lblSub.Location = New-Object System.Drawing.Point(19, 46)
$header.Controls.Add($lblSub)
[void]$global:UI.Add(@{ C = $lblSub; K = 'sub' })
$btnLang = New-Object System.Windows.Forms.Button
$btnLang.Size = New-Object System.Drawing.Size(56, 30)
$btnLang.Location = New-Object System.Drawing.Point(($header.Width - 76), 22)
$btnLang.Anchor = 'Top, Right'
$btnLang.FlatStyle = 'Flat'
$btnLang.FlatAppearance.BorderColor = [System.Drawing.Color]::White
$btnLang.ForeColor = [System.Drawing.Color]::White
$btnLang.BackColor = $cAccent
$btnLang.Cursor = 'Hand'
$header.Controls.Add($btnLang)
$form.Controls.Add($header)

# Status bar
$statusBar = New-Object System.Windows.Forms.Panel
$statusBar.Dock = 'Bottom'
$statusBar.Height = 32
$statusBar.BackColor = $cPanel
$global:StatusLbl = New-Object System.Windows.Forms.Label
$StatusLbl.Dock = 'Fill'
$StatusLbl.TextAlign = 'MiddleLeft'
$StatusLbl.Padding = New-Object System.Windows.Forms.Padding(12, 0, 0, 0)
$statusBar.Controls.Add($StatusLbl)
$global:Progress = New-Object System.Windows.Forms.ProgressBar
$Progress.Dock = 'Right'
$Progress.Width = 240
$Progress.MarqueeAnimationSpeed = 0
$statusBar.Controls.Add($Progress)
$form.Controls.Add($statusBar)

# ---- helpers ----
function Add-Line([string]$text) {
  $global:LogBox.AppendText($text + "`r`n")
  try { [IO.File]::AppendAllText((Join-Path $global:DataDir ('logs\' + (Get-Date -Format 'yyyy-MM') + '.log')), ((Get-Date -Format 'yyyy-MM-dd HH:mm:ss') + '  ' + $text + "`r`n"), [Text.Encoding]::UTF8) } catch {}
}
function Get-TaskResult([string]$state, [string[]]$lines, [int]$errCount) {
  # Maps a finished job to a result key. A failed or stopped job is never reported as done.
  if ($state -eq 'Failed') { return 'stFail' }
  if ($state -eq 'Stopped') { return 'stStopped' }
  if ($errCount -gt 0) { return 'stProblem' }
  foreach ($l in @($lines)) { if ($l -match '^\s*\[!!\]') { return 'stProblem' } }
  foreach ($l in @($lines)) { if ($l -match '^\s*\[\?\]') { return 'stPartial' } }
  'done'
}
function Fmt-Time([int]$s) { '{0:D2}:{1:D2}' -f [int][math]::Floor($s / 60), ($s % 60) }
function Ask([string]$msg) {
  [System.Windows.Forms.MessageBox]::Show($msg, (L 'confTitle'), 'YesNo', 'Question') -eq [System.Windows.Forms.DialogResult]::Yes
}
function New-Section([string]$key) {
  $l = New-Object System.Windows.Forms.Label
  $l.AutoSize = $false; $l.Width = 280; $l.Height = 28
  $l.TextAlign = 'BottomLeft'
  $l.ForeColor = [System.Drawing.Color]::FromArgb(120, 180, 255)
  $l.Font = New-Object System.Drawing.Font('Segoe UI', 8.5, [System.Drawing.FontStyle]::Bold)
  $left.Controls.Add($l)
  [void]$global:UI.Add(@{ C = $l; K = $key })
}
function New-Btn([string]$key, [scriptblock]$onClick, [bool]$primary = $false) {
  $b = New-Object System.Windows.Forms.Button
  $b.Width = 280; $b.Height = if ($primary) { 46 } else { 36 }
  $b.FlatStyle = 'Flat'
  $b.FlatAppearance.BorderSize = 0
  $b.BackColor = if ($primary) { $cGreen } else { $cBtn }
  $b.FlatAppearance.MouseOverBackColor = if ($primary) { [System.Drawing.Color]::FromArgb(0, 175, 120) } else { $cBtnHov }
  $b.ForeColor = [System.Drawing.Color]::White
  if ($primary) { $b.Font = New-Object System.Drawing.Font('Segoe UI', 10.5, [System.Drawing.FontStyle]::Bold) }
  $b.TextAlign = 'MiddleLeft'
  $b.Padding = New-Object System.Windows.Forms.Padding(10, 0, 0, 0)
  $b.Margin = New-Object System.Windows.Forms.Padding(0, 3, 0, 3)
  $b.Cursor = 'Hand'
  $b.Tag = $b.BackColor
  $b.Add_Click($onClick)
  $left.Controls.Add($b)
  $global:BtnMap[$key] = $b
  [void]$global:UI.Add(@{ C = $b; K = $key })
  [void]$global:Actions.Add($b)
  $b
}
function New-Chk([string]$key) {
  $c = New-Object System.Windows.Forms.CheckBox
  $c.Width = 280; $c.Height = 24
  $c.ForeColor = [System.Drawing.Color]::FromArgb(200, 205, 220)
  $c.Margin = New-Object System.Windows.Forms.Padding(6, 0, 0, 0)
  $left.Controls.Add($c)
  [void]$global:UI.Add(@{ C = $c; K = $key })
  [void]$global:Actions.Add($c)
  $c
}

# ---- task queue ----
$global:Queue = New-Object System.Collections.Queue
$global:Cur = $null
$global:CurName = ''
$global:CurStart = Get-Date
$global:CurOut = New-Object System.Collections.ArrayList
$global:CurErr = 0
$global:CurDone = $null
$global:Timer = New-Object System.Windows.Forms.Timer
$Timer.Interval = 700

function Set-Busy([bool]$busy) {
  if ($busy) { $global:Progress.Style = 'Marquee'; $global:Progress.MarqueeAnimationSpeed = 30 }
  else { $global:Progress.Style = 'Blocks'; $global:Progress.MarqueeAnimationSpeed = 0; $global:Progress.Value = 0; $global:StatusLbl.Text = (L 'ready') }
}
function Queue-Task([string]$nameKey, [scriptblock]$script, [object[]]$extra, [scriptblock]$onDone) {
  $dup = ($global:Cur -and $global:CurKey -eq $nameKey)
  foreach ($q in $global:Queue) { if ($q.N -eq $nameKey) { $dup = $true } }
  if ($dup) { Add-Line ('[{0}] {1}: {2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'already'), (L $nameKey)); return }
  if ($global:Timer.Enabled) { Add-Line ('[{0}] {1}: {2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'queued'), (L $nameKey)) }
  $argList = New-Object System.Collections.ArrayList
  [void]$argList.Add($global:T[$global:Lang])
  if ($extra) { foreach ($e in $extra) { [void]$argList.Add($e) } }
  $global:Queue.Enqueue(@{ N = $nameKey; S = $script; A = $argList.ToArray(); D = $onDone })
  if (-not $global:Timer.Enabled) { Set-Busy $true; $global:Timer.Start() }
}

$Timer.Add_Tick({
  try {
    if ($global:Cur) {
      $ev = $null
      $out = Receive-Job -Job $global:Cur -ErrorAction SilentlyContinue -ErrorVariable ev
      foreach ($o in @($out)) {
        $line = [string]$o
        [void]$global:CurOut.Add($line)
        if (-not $line.StartsWith('@@')) { Add-Line ('   ' + $line) }
      }
      foreach ($e in @($ev)) { if ($e) { $global:CurErr++; Add-Line ('   [!] ' + $e.ToString()) } }
      $el = [int]((Get-Date) - $global:CurStart).TotalSeconds
      $state = [string]$global:Cur.State
      if (@('Completed', 'Failed', 'Stopped') -contains $state) {
        if ($state -eq 'Failed') { try { $rs = $global:Cur.ChildJobs[0].JobStateInfo.Reason; if ($rs) { Add-Line ('   [!!] ' + $rs.Message) } } catch {} }
        $lines = [string[]]$global:CurOut.ToArray()
        $resKey = Get-TaskResult $state $lines $global:CurErr
        Add-Line ('[{0}] << {1}: {2}  ({3})' -f (Get-Date -Format 'HH:mm:ss'), (L $resKey), $global:CurName, (Fmt-Time $el))
        Add-Line ''
        Remove-Job -Job $global:Cur -Force -ErrorAction SilentlyContinue
        $global:Cur = $null
        try { Remove-Item -LiteralPath $global:StateFile -Force -ErrorAction SilentlyContinue } catch {}
        if ($global:BtnMap.ContainsKey($global:CurKey)) { $global:BtnMap[$global:CurKey].BackColor = $global:BtnMap[$global:CurKey].Tag }
        $global:CurKey = ''
        $hook = $global:CurDone; $global:CurDone = $null
        if ($hook) {
          # The hook may open a dialog: pause the timer so ticks cannot re-enter meanwhile.
          $global:Timer.Stop()
          try { & $hook $lines $resKey } catch { Add-Line ('   [!] ' + $_.Exception.Message) }
          if ($global:Queue.Count -gt 0) { $global:Timer.Start() } else { Set-Busy $false }
          return
        }
      } else {
        $global:StatusLbl.Text = '{0}: {1}    {2}' -f (L 'running'), $global:CurName, (Fmt-Time $el)
        return
      }
    }
    if ($global:Queue.Count -gt 0) {
      $t = $global:Queue.Dequeue()
      $global:CurName = L $t.N
      $global:CurKey = $t.N
      $global:CurDone = $t.D
      $global:CurOut.Clear(); $global:CurErr = 0
      if ($global:BtnMap.ContainsKey($t.N)) { $global:BtnMap[$t.N].BackColor = $cAccent }
      $global:CurStart = Get-Date
      Add-Line ('[{0}] >> {1}' -f (Get-Date -Format 'HH:mm:ss'), $global:CurName)
      # Remembered on disk so an unexpected shutdown in the middle of a task is reported next time.
      try { [IO.File]::WriteAllText($global:StateFile, ($global:CurName + '|' + (Get-Date -Format 'yyyy-MM-dd HH:mm')), [Text.Encoding]::UTF8) } catch {}
      $global:Cur = Start-Job -ScriptBlock $t.S -ArgumentList $t.A
      $global:StatusLbl.Text = '{0}: {1}' -f (L 'running'), $global:CurName
    } else {
      $global:Timer.Stop()
      Set-Busy $false
    }
  } catch { Add-Line ('   [!] ' + $_.Exception.Message) }
})

# ---- pickers ----
function Show-Picker([string]$title, [string]$hintText, [string]$okText, [string[]]$items, [bool]$checked) {
  # Returns the indices the user ticked (empty array when cancelled).
  $dlg = New-Object System.Windows.Forms.Form
  $dlg.Text = $title
  $dlg.Size = New-Object System.Drawing.Size(560, 680)
  $dlg.StartPosition = 'CenterParent'
  $dlg.FormBorderStyle = 'FixedDialog'
  $dlg.MaximizeBox = $false; $dlg.MinimizeBox = $false
  $dlg.BackColor = $cBg; $dlg.ForeColor = $cText; $dlg.Font = $form.Font
  $clb = New-Object System.Windows.Forms.CheckedListBox
  $clb.Dock = 'Fill'; $clb.CheckOnClick = $true; $clb.BorderStyle = 'None'
  $clb.BackColor = $cPanel; $clb.ForeColor = $cText
  foreach ($it in $items) { [void]$clb.Items.Add($it, $checked) }
  $dlg.Controls.Add($clb)
  $hint = New-Object System.Windows.Forms.Label
  $hint.Dock = 'Top'; $hint.Height = 62; $hint.Text = $hintText
  $hint.Padding = New-Object System.Windows.Forms.Padding(8, 8, 8, 4)
  $dlg.Controls.Add($hint)
  $ok = New-Object System.Windows.Forms.Button
  $ok.Dock = 'Bottom'; $ok.Height = 44; $ok.Text = $okText
  $ok.FlatStyle = 'Flat'; $ok.FlatAppearance.BorderSize = 0
  $ok.BackColor = $cGreen; $ok.ForeColor = [System.Drawing.Color]::White
  $ok.DialogResult = [System.Windows.Forms.DialogResult]::OK
  $dlg.Controls.Add($ok)
  $dlg.AcceptButton = $ok
  $sel = @()
  if ($dlg.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) { foreach ($i in $clb.CheckedIndices) { $sel += [int]$i } }
  $dlg.Dispose()
  , $sel
}
function Show-AppPicker {
  $names = [string[]]@($global:AppCatalog | ForEach-Object { $_.N })
  $sel = @()
  foreach ($i in (Show-Picker (L 'btnApps') (L 'appsHint') (L 'appsInstall') $names $false)) { $a = $global:AppCatalog[$i]; $sel += ('{0}|{1}|{2}' -f $a.N, $a.I, $a.S) }
  ($sel -join ';')
}
function Pick-WingetUpdates([string[]]$lines) {
  # $lines = output of JobWingetList. Returns 'name|id|source;...' for the ticked packages ('' when none).
  $pk = @()
  foreach ($l in @($lines)) {
    if ($l -like '@@PKG|SKIP|*') { $n = [int](($l -split '\|')[2]); if ($n -gt 0) { Add-Line ('   [?] {0} {1}' -f $n, (L 'wgSkipped')) } }
    elseif ($l -like '@@PKG|*') { $f = $l -split '\|'; if ($f.Count -ge 6) { $pk += , @($f[1], $f[2], $f[3], $f[4], $f[5]) } }
  }
  if ($pk.Count -eq 0) { return '' }
  $labels = [string[]]@($pk | ForEach-Object { '{0}   ({1}  >  {2})' -f $_[0], $_[2], $_[3] })
  $sel = @()
  foreach ($i in (Show-Picker (L 'btnWinget') (L 'wgPickHint') (L 'wgPickOk') $labels $true)) { $sel += ('{0}|{1}|{2}' -f $pk[$i][0], $pk[$i][1], $pk[$i][4]) }
  ($sel -join ';')
}

# ---- menu ----
New-Section 'secAll'
[void](New-Btn 'btnAll' {
  $rb = $chkRecycle.Checked
  if ($rb -and -not (Ask (L 'confRecycle'))) { $rb = $false }
  Queue-Task 'btnRestore' $global:JobRestore
  Queue-Task 'btnInfo'    $global:JobInfo
  Queue-Task 'btnQuick'   $global:JobScan @('QuickScan')
  Queue-Task 'btnTrace'   $global:JobTrace
  Queue-Task 'btnClean'   $global:JobClean @($rb, $chkBrowser.Checked, $chkDiag.Checked)
  Queue-Task 'btnSpeed'   $global:JobSpeed
} $true)
[void](New-Btn 'btnHealth' { Queue-Task 'btnHealth' $global:JobHealth })

New-Section 'secSec'
[void](New-Btn 'btnQuick'   { Queue-Task 'btnQuick' $global:JobScan @('QuickScan') })
[void](New-Btn 'btnFull'    { if (Ask (L 'confFull')) { Queue-Task 'btnFull' $global:JobScan @('FullScan') } })
[void](New-Btn 'btnOffline' { if (Ask (L 'confOffline')) { Queue-Task 'btnOffline' $global:JobOffline } })
[void](New-Btn 'btnTrace'   { Queue-Task 'btnTrace' $global:JobTrace })
[void](New-Btn 'btnHistory' { Queue-Task 'btnHistory' $global:JobHistory })

New-Section 'secClean'
[void](New-Btn 'btnClean' {
  $rb = $chkRecycle.Checked
  if ($rb -and -not (Ask (L 'confRecycle'))) { $rb = $false }
  Queue-Task 'btnClean' $global:JobClean @($rb, $chkBrowser.Checked, $chkDiag.Checked)
})
$global:chkBrowser = New-Chk 'chkBrowser'
$chkBrowser.Checked = $true
$global:chkRecycle = New-Chk 'chkRecycle'
$global:chkDiag = New-Chk 'chkDiag'
[void](New-Btn 'btnBig' { Queue-Task 'btnBig' $global:JobBig })

New-Section 'secSpeed'
[void](New-Btn 'btnSpeed'   { Queue-Task 'btnSpeed' $global:JobSpeed })
[void](New-Btn 'btnStartup' {
  try { Start-Process -FilePath "$env:windir\System32\Taskmgr.exe" -ArgumentList '/0', '/startup' } catch {}
  Add-Line ('[{0}] {1}' -f (Get-Date -Format 'HH:mm:ss'), (L 'startupTip'))
  Add-Line ''
})

[void](New-Btn 'btnNet' { if (Ask (L 'confNet')) { Queue-Task 'btnNet' $global:JobNet @($global:DataDir) } })

New-Section 'secUpdate'
[void](New-Btn 'btnUpdAll' {
  if (-not (Ask (L 'confUpdAll'))) { return }
  Queue-Task 'btnWinget' $global:JobWingetList $null {
    param($lines, $res)
    $pick = Pick-WingetUpdates $lines
    Queue-Task 'btnRestore' $global:JobRestore
    if ($pick) { Queue-Task 'tskWingetSel' $global:JobWingetSel @($pick) }
    Queue-Task 'tskExtras'  $global:JobExtras
    Queue-Task 'btnWU'      $global:JobWU
    Queue-Task 'tskPending' $global:JobPending
  }
} $true)
[void](New-Btn 'btnWinget' {
  Queue-Task 'btnWinget' $global:JobWingetList $null {
    param($lines, $res)
    $pick = Pick-WingetUpdates $lines
    if ($pick) { Queue-Task 'tskWingetSel' $global:JobWingetSel @($pick) }
    elseif ($res -ne 'stProblem' -and $res -ne 'stFail') { Add-Line ('   ' + (L 'wgNone')); Add-Line '' }
  }
})
[void](New-Btn 'btnWU'     { if (Ask (L 'confWU')) { Queue-Task 'btnWU' $global:JobWU } })
[void](New-Btn 'btnApps' {
  $pick = Show-AppPicker
  if ($pick) { Queue-Task 'btnApps' $global:JobInstall @($pick) }
})

New-Section 'secRepair'
[void](New-Btn 'btnCrash'   { Queue-Task 'btnCrash' $global:JobCrash })
[void](New-Btn 'btnInfo'    { Queue-Task 'btnInfo' $global:JobInfo })
[void](New-Btn 'btnDisk'    { Queue-Task 'btnDisk' $global:JobDisk })
[void](New-Btn 'btnBattery' { Queue-Task 'btnBattery' $global:JobBattery })
[void](New-Btn 'btnRestore' { Queue-Task 'btnRestore' $global:JobRestore })
[void](New-Btn 'btnBackup'  { if (Ask (L 'confBackup')) { Queue-Task 'btnBackup' $global:JobBackup } })
[void](New-Btn 'btnRepair'  { if (Ask (L 'confRepair')) { Queue-Task 'btnRepair' $global:JobRepair } })
[void](New-Btn 'btnSave' {
  $dlg = New-Object System.Windows.Forms.SaveFileDialog
  $dlg.Filter = 'Text (*.txt)|*.txt'
  $dlg.InitialDirectory = [Environment]::GetFolderPath('Desktop')
  $dlg.FileName = 'MahmutCandan_PC_Care_' + (Get-Date -Format 'yyyyMMdd_HHmm') + '.txt'
  if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {
    [IO.File]::WriteAllText($dlg.FileName, $global:LogBox.Text, [Text.Encoding]::UTF8)
    Add-Line ('[{0}] {1}: {2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'saved'), $dlg.FileName)
  }
})

# ---- language ----
function Apply-Lang {
  foreach ($i in $global:UI) { $i.C.Text = L $i.K }
  $btnLang.Text = if ($global:Lang -eq 'tr') { 'EN' } else { 'TR' }
  if (-not $global:Timer.Enabled) { $global:StatusLbl.Text = L 'ready' }
}
$btnLang.Add_Click({
  $global:Lang = if ($global:Lang -eq 'tr') { 'en' } else { 'tr' }
  Apply-Lang
})

$form.Add_FormClosing({
  param($s, $e)
  if ($global:Timer.Enabled) {
    if (-not (Ask (L 'busyClose'))) { $e.Cancel = $true; return }
  }
  $global:Timer.Stop()
  Get-Job | Stop-Job -ErrorAction SilentlyContinue
  Get-Job | Remove-Job -Force -ErrorAction SilentlyContinue
})

# ---- update check (notify only) ----
$global:UpdJob = $null
$global:UpdTimer = New-Object System.Windows.Forms.Timer
$UpdTimer.Interval = 1000
$UpdTimer.Add_Tick({
  try {
    if (-not $global:UpdJob) { $global:UpdTimer.Stop(); return }
    if (@('Completed', 'Failed', 'Stopped') -notcontains [string]$global:UpdJob.State) { return }
    $global:UpdTimer.Stop()
    $r = [string](Receive-Job -Job $global:UpdJob -ErrorAction SilentlyContinue | Select-Object -Last 1)
    Remove-Job -Job $global:UpdJob -Force -ErrorAction SilentlyContinue
    $global:UpdJob = $null
    $parts = $r -split '\|'
    if ($parts[0] -eq 'SAME') {
      Add-Line ('[{0}] {1} (v{2})' -f (Get-Date -Format 'HH:mm:ss'), (L 'updLatest'), $global:AppVersion)
    } elseif ($parts[0] -eq 'NEW') {
      Add-Line ('[{0}] {1}: v{2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'updFound'), $parts[1])
      Add-Line ('   {0}: {1}' -f (L 'updManual'), $global:ReleaseUrl)
      # explorer.exe opens the page with the normal (non-administrator) browser session.
      if (Ask (L 'updAsk')) { try { Start-Process -FilePath "$env:windir\explorer.exe" -ArgumentList $global:ReleaseUrl } catch {} }
    }
  } catch {}
})
$form.Add_Shown({
  try {
    $global:UpdJob = Start-Job -ScriptBlock $global:JobUpdate -ArgumentList $global:UpdateBase, $global:AppVersion
    $global:UpdTimer.Start()
  } catch {}
})

Apply-Lang
Add-Line ('  ' + (L 'welcome1'))
Add-Line ('  ' + (L 'welcome2'))
Add-Line ('  ' + (L 'welcome3'))
Add-Line ''
if (Test-Path -LiteralPath $global:StateFile) {
  try {
    $st = ([IO.File]::ReadAllText($global:StateFile, [Text.Encoding]::UTF8)) -split '\|'
    Add-Line ('  [!!] {0}: {1}  ({2})' -f (L 'crashRecover'), $st[0], $st[1])
    Add-Line ('       ' + (L 'crashRecover2'))
    Add-Line ''
    Remove-Item -LiteralPath $global:StateFile -Force -ErrorAction SilentlyContinue
  } catch {}
}
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) { Add-Line ('  ' + (L 'notAdmin')); Add-Line '' }

if ($global:TestMode) { "UI_OK buttons=$($global:BtnMap.Count) controls=$($global:UI.Count)" }
else {
  [void]$form.ShowDialog()
  try { if ($global:Mutex) { $global:Mutex.ReleaseMutex() } } catch {}
}
}
catch {
  if ($global:TestMode) { "UI_FAIL: $($_.Exception.Message) @ line $($_.InvocationInfo.ScriptLineNumber)"; return }
  try { [System.Windows.Forms.MessageBox]::Show("MahmutCandan PC Care`r`n`r`n" + $_.Exception.Message, 'Error', 'OK', 'Error') | Out-Null } catch {}
}
