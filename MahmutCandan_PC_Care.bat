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
#  MahmutCandan PC Care  v1.3
#  Virus/Trojan scan - Junk cleanup - Speed up - Repair - System info
#  Windows 10 / 11  |  Double-click to run (asks for admin permission)
# =====================================================================

try {
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$global:AppName    = 'MahmutCandan PC Care'
$global:AppVersion = '1.3'
# Auto-update source (public GitHub repo). version.txt holds the latest version number.
$global:UpdateBase = 'https://raw.githubusercontent.com/TheTrendTutor/MahmutCandan-PC-Care/main'
$global:PendingUpdate = $null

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
  $before = @(Get-MpThreatDetection -ErrorAction SilentlyContinue | ForEach-Object { $_.DetectionID })
  "$($S.scanStart)..."
  try { Start-MpScan -ScanType $Type -ErrorAction Stop } catch { "[!!] $($_.Exception.Message)"; return }
  $new = @(Get-MpThreatDetection -ErrorAction SilentlyContinue | Where-Object { $before -notcontains $_.DetectionID })
  $act = @(Get-MpThreat -ErrorAction SilentlyContinue | Where-Object { $_.IsActive })
  if ($new.Count -eq 0 -and $act.Count -eq 0) { "[OK] $($S.clean)"; return }
  $all = @(Get-MpThreat -ErrorAction SilentlyContinue)
  "[!!] $($S.found): $($new.Count)"
  foreach ($d in $new) {
    $n = ($all | Where-Object { $_.ThreatID -eq $d.ThreatID } | Select-Object -First 1).ThreatName
    "     - $n"
    foreach ($r in @($d.Resources)) { "       $r" }
  }
  if ($act.Count -gt 0) {
    foreach ($a in $act) { "[!!] $($S.active): $($a.ThreatName)" }
    try { Remove-MpThreat -ErrorAction Stop; "[OK] $($S.removed)" } catch { "[!!] $($S.removeTip)" }
  } else { "[OK] $($S.removed)" }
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
  param($S, $Recycle, $Browser)
  function Fmt([double]$b) { if ($b -ge 1GB) { '{0:N2} GB' -f ($b / 1GB) } else { '{0:N1} MB' -f ($b / 1MB) } }
  function Size($p) {
    $s = (Get-ChildItem -LiteralPath $p -Recurse -Force -File -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum
    if ($s) { [double]$s } else { [double]0 }
  }
  function Wipe($paths) {
    $f = [double]0
    foreach ($p in @($paths)) {
      if ($p -and (Test-Path -LiteralPath $p -ErrorAction SilentlyContinue)) {
        $b = Size $p
        Get-ChildItem -LiteralPath $p -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
        $f += [math]::Max(0, $b - (Size $p))
      }
    }
    $f
  }
  $users = @()
  foreach ($u in @(Get-ChildItem "$env:SystemDrive\Users" -Directory -Force -ErrorAction SilentlyContinue)) {
    if (Test-Path -LiteralPath (Join-Path $u.FullName 'AppData\Local')) { $users += $u.FullName }
  }
  $total = [double]0

  $r = Wipe ($users | ForEach-Object { "$_\AppData\Local\Temp" }); $total += $r; "  $($S.cTemp): $(Fmt $r)"
  $r = Wipe @("$env:windir\Temp"); $total += $r; "  $($S.cWin): $(Fmt $r)"
  $r = Wipe ($users | ForEach-Object { "$_\AppData\Local\Microsoft\Windows\INetCache" }); $total += $r; "  $($S.cIE): $(Fmt $r)"

  Stop-Service -Name wuauserv, bits -Force -ErrorAction SilentlyContinue
  $r = Wipe @("$env:windir\SoftwareDistribution\Download")
  Start-Service -Name bits, wuauserv -ErrorAction SilentlyContinue
  $total += $r; "  $($S.cUpdate): $(Fmt $r)"

  $dumps = @("$env:ProgramData\Microsoft\Windows\WER\ReportArchive", "$env:ProgramData\Microsoft\Windows\WER\ReportQueue", "$env:windir\Minidump")
  $dumps += ($users | ForEach-Object { "$_\AppData\Local\CrashDumps" })
  $r = Wipe $dumps
  $md = "$env:windir\MEMORY.DMP"
  if (Test-Path -LiteralPath $md) {
    $sz = (Get-Item -LiteralPath $md -Force).Length
    Remove-Item -LiteralPath $md -Force -ErrorAction SilentlyContinue
    if (-not (Test-Path -LiteralPath $md)) { $r += $sz }
  }
  $total += $r; "  $($S.cErr): $(Fmt $r)"

  if (Get-Command Delete-DeliveryOptimizationCache -ErrorAction SilentlyContinue) {
    $dop = "$env:windir\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"
    $b = Size $dop
    Delete-DeliveryOptimizationCache -Force -ErrorAction SilentlyContinue
    $r = [math]::Max(0, $b - (Size $dop)); $total += $r; "  $($S.cDO): $(Fmt $r)"
  }

  if ($Browser) {
    $bp = @()
    foreach ($u in $users) {
      $bases = @("$u\AppData\Local\Google\Chrome\User Data", "$u\AppData\Local\Microsoft\Edge\User Data",
                 "$u\AppData\Local\BraveSoftware\Brave-Browser\User Data", "$u\AppData\Local\Vivaldi\User Data")
      foreach ($base in $bases) {
        if (-not (Test-Path -LiteralPath $base)) { continue }
        foreach ($pr in @(Get-ChildItem -LiteralPath $base -Directory -Force -ErrorAction SilentlyContinue)) {
          if ($pr.Name -match '^(Default|Profile \d+|Guest Profile)$') {
            $bp += "$($pr.FullName)\Cache"; $bp += "$($pr.FullName)\Code Cache"; $bp += "$($pr.FullName)\GPUCache"
          }
        }
      }
      $bp += "$u\AppData\Local\Opera Software\Opera Stable\Cache"
      $bp += "$u\AppData\Local\Opera Software\Opera GX Stable\Cache"
      foreach ($fx in @(Get-ChildItem "$u\AppData\Local\Mozilla\Firefox\Profiles" -Directory -ErrorAction SilentlyContinue)) {
        $bp += "$($fx.FullName)\cache2"
      }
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
  } catch { "[?]  $($S.rpFail): $($_.Exception.Message)" }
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

$global:JobUpdate = {
  param($Base, $Local)
  try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $nc = [DateTime]::UtcNow.Ticks
    $wc = New-Object Net.WebClient
    $wc.Headers.Add('Cache-Control', 'no-cache')
    $rv = $wc.DownloadString("$Base/version.txt?nc=$nc").Trim()
    if ($rv -notmatch '^\d+(\.\d+){1,3}$') { return 'ERR' }
    if ([version]$rv -le [version]$Local) { return "SAME|$rv" }
    $wc2 = New-Object Net.WebClient
    $wc2.Headers.Add('Cache-Control', 'no-cache')
    $bytes = $wc2.DownloadData("$Base/MahmutCandan_PC_Care.bat?nc=$nc")
    $txt = [Text.Encoding]::UTF8.GetString($bytes)
    if (-not $txt.StartsWith('<# :') -or $txt -notmatch [regex]::Escape("`$global:AppVersion = '$rv'")) { return 'ERR' }
    $tmp = Join-Path $env:TEMP "MahmutCandan_PC_Care_$rv.bat"
    [IO.File]::WriteAllBytes($tmp, $bytes)
    "NEW|$rv|$tmp"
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
function Add-Line([string]$text) { $global:LogBox.AppendText($text + "`r`n") }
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
$global:Timer = New-Object System.Windows.Forms.Timer
$Timer.Interval = 700

function Set-Busy([bool]$busy) {
  if ($busy) { $global:Progress.Style = 'Marquee'; $global:Progress.MarqueeAnimationSpeed = 30 }
  else { $global:Progress.Style = 'Blocks'; $global:Progress.MarqueeAnimationSpeed = 0; $global:Progress.Value = 0; $global:StatusLbl.Text = (L 'ready') }
}
function Queue-Task([string]$nameKey, [scriptblock]$script, [object[]]$extra) {
  $dup = ($global:Cur -and $global:CurKey -eq $nameKey)
  foreach ($q in $global:Queue) { if ($q.N -eq $nameKey) { $dup = $true } }
  if ($dup) { Add-Line ('[{0}] {1}: {2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'already'), (L $nameKey)); return }
  if ($global:Timer.Enabled) { Add-Line ('[{0}] {1}: {2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'queued'), (L $nameKey)) }
  $argList = New-Object System.Collections.ArrayList
  [void]$argList.Add($global:T[$global:Lang])
  if ($extra) { foreach ($e in $extra) { [void]$argList.Add($e) } }
  $global:Queue.Enqueue(@{ N = $nameKey; S = $script; A = $argList.ToArray() })
  if (-not $global:Timer.Enabled) { Set-Busy $true; $global:Timer.Start() }
}

$Timer.Add_Tick({
  try {
    if ($global:Cur) {
      $ev = $null
      $out = Receive-Job -Job $global:Cur -ErrorAction SilentlyContinue -ErrorVariable ev
      foreach ($o in @($out)) { Add-Line ('   ' + [string]$o) }
      foreach ($e in @($ev)) { if ($e) { Add-Line ('   [!] ' + $e.ToString()) } }
      $el = [int]((Get-Date) - $global:CurStart).TotalSeconds
      if (@('Completed', 'Failed', 'Stopped') -contains [string]$global:Cur.State) {
        Add-Line ('[{0}] << {1}: {2}  ({3})' -f (Get-Date -Format 'HH:mm:ss'), (L 'done'), $global:CurName, (Fmt-Time $el))
        Add-Line ''
        Remove-Job -Job $global:Cur -Force -ErrorAction SilentlyContinue
        $global:Cur = $null
        if ($global:BtnMap.ContainsKey($global:CurKey)) { $global:BtnMap[$global:CurKey].BackColor = $global:BtnMap[$global:CurKey].Tag }
        $global:CurKey = ''
      } else {
        $global:StatusLbl.Text = '{0}: {1}    {2}' -f (L 'running'), $global:CurName, (Fmt-Time $el)
        return
      }
    }
    if ($global:Queue.Count -gt 0) {
      $t = $global:Queue.Dequeue()
      $global:CurName = L $t.N
      $global:CurKey = $t.N
      if ($global:BtnMap.ContainsKey($t.N)) { $global:BtnMap[$t.N].BackColor = $cAccent }
      $global:CurStart = Get-Date
      Add-Line ('[{0}] >> {1}' -f (Get-Date -Format 'HH:mm:ss'), $global:CurName)
      $global:Cur = Start-Job -ScriptBlock $t.S -ArgumentList $t.A
      $global:StatusLbl.Text = '{0}: {1}' -f (L 'running'), $global:CurName
    } else {
      $global:Timer.Stop()
      Set-Busy $false
      if ($global:PendingUpdate) { Apply-Update }
    }
  } catch { Add-Line ('   [!] ' + $_.Exception.Message) }
})

# ---- menu ----
New-Section 'secAll'
[void](New-Btn 'btnAll' {
  $rb = $chkRecycle.Checked
  if ($rb -and -not (Ask (L 'confRecycle'))) { $rb = $false }
  Queue-Task 'btnRestore' $global:JobRestore
  Queue-Task 'btnInfo'    $global:JobInfo
  Queue-Task 'btnQuick'   $global:JobScan @('QuickScan')
  Queue-Task 'btnTrace'   $global:JobTrace
  Queue-Task 'btnClean'   $global:JobClean @($rb, $chkBrowser.Checked)
  Queue-Task 'btnSpeed'   $global:JobSpeed
} $true)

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
  Queue-Task 'btnClean' $global:JobClean @($rb, $chkBrowser.Checked)
})
$global:chkBrowser = New-Chk 'chkBrowser'
$chkBrowser.Checked = $true
$global:chkRecycle = New-Chk 'chkRecycle'

New-Section 'secSpeed'
[void](New-Btn 'btnSpeed'   { Queue-Task 'btnSpeed' $global:JobSpeed })
[void](New-Btn 'btnStartup' {
  try { Start-Process -FilePath "$env:windir\System32\Taskmgr.exe" -ArgumentList '/0', '/startup' } catch {}
  Add-Line ('[{0}] {1}' -f (Get-Date -Format 'HH:mm:ss'), (L 'startupTip'))
  Add-Line ''
})

New-Section 'secRepair'
[void](New-Btn 'btnInfo'    { Queue-Task 'btnInfo' $global:JobInfo })
[void](New-Btn 'btnDisk'    { Queue-Task 'btnDisk' $global:JobDisk })
[void](New-Btn 'btnRestore' { Queue-Task 'btnRestore' $global:JobRestore })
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

# ---- auto update ----
function Apply-Update {
  $src = $global:PendingUpdate
  $global:PendingUpdate = $null
  if (-not $src -or -not $env:MC_SELF -or -not (Test-Path -LiteralPath $src)) { return }
  try {
    Copy-Item -LiteralPath $env:MC_SELF -Destination (Join-Path $env:TEMP 'MahmutCandan_PC_Care_backup.bat') -Force -ErrorAction SilentlyContinue
    Copy-Item -LiteralPath $src -Destination $env:MC_SELF -Force -ErrorAction Stop
    Add-Line ('[{0}] {1}' -f (Get-Date -Format 'HH:mm:ss'), (L 'updRestart'))
    [System.Windows.Forms.Application]::DoEvents()
    Start-Sleep -Milliseconds 1200
    Start-Process -FilePath $env:MC_SELF
    $form.Close()
  } catch { Add-Line ('[{0}] {1}: {2}' -f (Get-Date -Format 'HH:mm:ss'), (L 'updFail'), $_.Exception.Message) }
}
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
      $global:PendingUpdate = $parts[2]
      if ($global:Timer.Enabled) { Add-Line ('   ' + (L 'updAfter')) } else { Apply-Update }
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
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) { Add-Line ('  ' + (L 'notAdmin')); Add-Line '' }

[void]$form.ShowDialog()
}
catch {
  try { [System.Windows.Forms.MessageBox]::Show("MahmutCandan PC Care`r`n`r`n" + $_.Exception.Message, 'Error', 'OK', 'Error') | Out-Null } catch {}
}
