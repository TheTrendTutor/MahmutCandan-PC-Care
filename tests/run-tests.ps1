# MahmutCandan PC Care - automated tests (Windows PowerShell 5.1)
# Run:  powershell -NoProfile -ExecutionPolicy Bypass -File tests\run-tests.ps1
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$bat  = Join-Path $root 'MahmutCandan_PC_Care.bat'
$out  = Join-Path $root 'TEST-RESULTS.txt'
$R = New-Object System.Collections.Generic.List[string]
$script:fail = 0; $script:pass = 0
function Say($s) { $R.Add([string]$s); Write-Host $s }
function Check([string]$name, [bool]$ok, [string]$detail = '') {
  if ($ok) { $script:pass++; Say "PASS  $name" } else { $script:fail++; Say "FAIL  $name  $detail" }
}
$os = Get-CimInstance Win32_OperatingSystem
Say "MahmutCandan PC Care - test run"
Say "Date (UTC): $((Get-Date).ToUniversalTime().ToString('yyyy-MM-dd HH:mm'))"
Say "OS: $($os.Caption) $($os.Version) | PowerShell $($PSVersionTable.PSVersion) | Culture $((Get-Culture).Name)"
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
Say "Administrator: $isAdmin"
Say ''

$src = [IO.File]::ReadAllText($bat, [Text.Encoding]::UTF8)

Say '--- 1. Syntax'
$tokens = $null; $errs = $null
$ast = [System.Management.Automation.Language.Parser]::ParseInput($src, [ref]$tokens, [ref]$errs)
Check 'script parses with 0 syntax errors' ($errs.Count -eq 0) (($errs | Select-Object -First 3 | ForEach-Object { "L$($_.Extent.StartLineNumber): $($_.Message)" }) -join ' ; ')
Check 'file uses CRLF line endings' ($src -match "`r`n" -and ($src -replace "`r`n", '') -notmatch "`n")
Check 'launcher header intact' ($src.StartsWith('<# :'))

function Get-Fn([string]$name) {
  $f = $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }, $true) | Select-Object -First 1
  if ($f) { $f.Extent.Text } else { $null }
}

Say ''
Say '--- 2. User interface builds (test mode, window not shown)'
$env:MC_TEST = '1'
$ui = $null
try { $ui = @(Invoke-Expression $src) } catch { $ui = @("UI_FAIL: $($_.Exception.Message)") }
$uiLine = [string]($ui | Where-Object { $_ -like 'UI_*' } | Select-Object -Last 1)
Say "      $uiLine"
Check 'UI builds without runtime error' ($uiLine -like 'UI_OK*') $uiLine

Say ''
Say '--- 3. Language tables'
$tr = @($global:T.tr.Keys); $en = @($global:T.en.Keys)
$diff = @(Compare-Object $tr $en)
Check "TR and EN have the same keys ($($tr.Count))" ($diff.Count -eq 0) (($diff | ForEach-Object { $_.InputObject }) -join ',')
$used = New-Object System.Collections.Generic.HashSet[string]
foreach ($m in [regex]::Matches($src, "\`$S\.(\w+)")) { [void]$used.Add($m.Groups[1].Value) }
foreach ($m in [regex]::Matches($src, "L '(\w+)'")) { [void]$used.Add($m.Groups[1].Value) }
foreach ($m in [regex]::Matches($src, "(?:New-Btn|New-Section|New-Chk|Queue-Task) '(\w+)'")) { [void]$used.Add($m.Groups[1].Value) }
$missing = @($used | Where-Object { $tr -notcontains $_ })
Check "every text key used in code exists ($($used.Count) keys)" ($missing.Count -eq 0) ($missing -join ',')
$empty = @($tr | Where-Object { -not $global:T.tr[$_] -or -not $global:T.en[$_] })
Check 'no empty texts' ($empty.Count -eq 0) ($empty -join ',')

Say ''
Say '--- 4. Feature inventory (nothing removed)'
$expect = 'btnAll','btnHealth','btnQuick','btnFull','btnOffline','btnTrace','btnHistory','btnClean','btnBig','btnSpeed','btnStartup','btnNet','btnUpdAll','btnWinget','btnWU','btnApps','btnCrash','btnInfo','btnDisk','btnBattery','btnRestore','btnBackup','btnRepair','btnSave'
$gone = @($expect | Where-Object { -not $global:BtnMap.ContainsKey($_) })
Check "all $($expect.Count) buttons present" ($gone.Count -eq 0) ($gone -join ',')
Check 'program catalog has 30+ entries with id and source' (@($global:AppCatalog | Where-Object { $_.N -and $_.I -and $_.S }).Count -ge 30)

Say ''
Say '--- 5. Safe cleaner (junction / allow-list)'
$fn = Get-Fn 'Wipe-Dir'
Check 'Wipe-Dir function found' ([bool]$fn)
if ($fn) {
  Invoke-Expression $fn
  $t = Join-Path $env:TEMP ('mcpc-test-' + [guid]::NewGuid().ToString('N'))
  $clean = Join-Path $t 'clean'; $outside = Join-Path $t 'outside'
  $null = New-Item -ItemType Directory -Path (Join-Path $clean 'sub\deep') -Force
  $null = New-Item -ItemType Directory -Path $outside -Force
  Set-Content -LiteralPath (Join-Path $clean 'a.tmp') -Value ('x' * 1000)
  Set-Content -LiteralPath (Join-Path $clean 'sub\deep\b.tmp') -Value ('y' * 2000)
  Set-Content -LiteralPath (Join-Path $clean 'ro.tmp') -Value 'r'; (Get-Item (Join-Path $clean 'ro.tmp')).IsReadOnly = $true
  Set-Content -LiteralPath (Join-Path $outside 'KEEP.txt') -Value 'personal file'
  cmd /c mklink /J "$clean\link" "$outside" | Out-Null
  $hasLink = Test-Path -LiteralPath (Join-Path $clean 'link\KEEP.txt')
  Check 'test junction created' $hasLink
  $freedOut = Wipe-Dir $outside @($clean)
  Check 'path outside the allow-list is refused' ($freedOut -eq 0 -and (Test-Path -LiteralPath (Join-Path $outside 'KEEP.txt')))
  $freed = Wipe-Dir $clean @($clean)
  Check 'files inside are deleted (incl. read-only, nested)' (-not (Test-Path (Join-Path $clean 'a.tmp')) -and -not (Test-Path (Join-Path $clean 'sub')) -and -not (Test-Path (Join-Path $clean 'ro.tmp')))
  Check 'bytes freed are reported' ($freed -ge 3000) "freed=$freed"
  Check 'junction target is NOT deleted' (Test-Path -LiteralPath (Join-Path $outside 'KEEP.txt'))
  $null = New-Item -ItemType Directory -Path (Join-Path $t 'real') -Force
  Set-Content -LiteralPath (Join-Path $t 'real\KEEP2.txt') -Value 'k'
  cmd /c mklink /J "$t\rootlink" "$t\real" | Out-Null
  $f2 = Wipe-Dir (Join-Path $t 'rootlink') @($t)
  Check 'a root that is itself a junction is refused' ($f2 -eq 0 -and (Test-Path -LiteralPath (Join-Path $t 'real\KEEP2.txt')))
  cmd /c rmdir "$clean\link" 2>$null | Out-Null; cmd /c rmdir "$t\rootlink" 2>$null | Out-Null
  Remove-Item -LiteralPath $t -Recurse -Force -ErrorAction SilentlyContinue
}

Say ''
Say '--- 6. winget list parser'
$fn = Get-Fn 'Parse-WingetTable'
Check 'Parse-WingetTable function found' ([bool]$fn)
if ($fn) {
  Invoke-Expression $fn
  $sample = @(
    'Name            Id               Version             Available            Source',
    '--------------------------------------------------------------------------------',
    'CapCut          ByteDance.CapCut 9.9.0.4252          10.0.0.4298          winget',
    'Grok Bot 1.9.0  xAI.GrokBot      1.9.0               1.11.0               winget',
    'Microsoft Teams Microsoft.Teams  26304.1207.5384.858 26304.1215.5447.8183 winget',
    'Roblox Player   Roblox.Roblox    Unknown             0.747                winget',
    '4 upgrades available.')
  $p = @(Parse-WingetTable $sample)
  Check 'real sample: 4 packages + skip line' ($p.Count -eq 5 -and $p[4] -eq 'SKIP|0') ($p -join ' // ')
  Check 'name with spaces and id parsed' ($p[1] -eq 'Grok Bot 1.9.0|xAI.GrokBot|1.9.0|1.11.0|winget') $p[1]
  $s2 = @('Ad        Kimlik          Sürüm    Mevcut  Kaynak', '-------------------------------------------------',
          'Some App  Vendor.App      < 4.5.0  5.0.0   winget',
          'WhatsApp  9NKSQGP7F2NH    2.1      2.2     msstore',
          'Long Name Vendor.LongPack… 1.0     2.0     winget',
          '3 yükseltme var.')
  $p2 = @(Parse-WingetTable $s2)
  Check 'localized header, "< version", msstore id' ($p2 -contains 'Some App|Vendor.App|< 4.5.0|5.0.0|winget' -and $p2 -contains 'WhatsApp|9NKSQGP7F2NH|2.1|2.2|msstore') ($p2 -join ' // ')
  Check 'truncated id is skipped and counted, never guessed' ($p2 -contains 'SKIP|1' -and $p2.Count -eq 3) ($p2 -join ' // ')
  $p3 = @(Parse-WingetTable @('No installed package found matching input criteria.'))
  Check 'no table -> no packages' ($p3.Count -eq 1 -and $p3[0] -eq 'SKIP|0')
}

Say ''
Say '--- 7. Task result classification'
$fn = Get-Fn 'Get-TaskResult'
if ($fn) {
  Invoke-Expression $fn
  Check 'failed job is not "done"' ((Get-TaskResult 'Failed' @('[OK] x') 0) -eq 'stFail')
  Check 'stopped job is not "done"' ((Get-TaskResult 'Stopped' @() 0) -eq 'stStopped')
  Check '[!!] line -> attention' ((Get-TaskResult 'Completed' @('  [OK] a', '[!!] b') 0) -eq 'stProblem')
  Check '[?] line -> warning' ((Get-TaskResult 'Completed' @('[OK] a', '  [?]  b') 0) -eq 'stPartial')
  Check 'error stream -> attention' ((Get-TaskResult 'Completed' @('[OK] a') 1) -eq 'stProblem')
  Check 'clean run -> done' ((Get-TaskResult 'Completed' @('[OK] a') 0) -eq 'done')
} else { Check 'Get-TaskResult function found' $false }

Say ''
Say '--- 8. Read-only tasks run on this machine'
$strings = $global:T['en']
Say "      strings: type=$($strings.GetType().Name) count=$($strings.Count) sample=[$($strings['pcName'])] psS=[$(try { (Get-Variable S -ErrorAction Stop).Options } catch { 'none' })]"
foreach ($j in 'JobInfo', 'JobHealth', 'JobCrash', 'JobDisk', 'JobTrace', 'JobHistory', 'JobPending', 'JobWingetList') {
  $sb = Get-Variable -Name $j -Scope Global -ValueOnly -ErrorAction SilentlyContinue
  if (-not $sb) { Check "$j exists" $false; continue }
  $err = $null; $o = $null
  try { $o = @(& $sb $strings 2>&1) } catch { $err = $_.Exception.Message + ' @L' + $_.InvocationInfo.ScriptLineNumber + ' ' + $_.InvocationInfo.Line.Trim() }
  $errRecs = @($o | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] })
  $text = @($o | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] } | ForEach-Object { [string]$_ })
  Check "$j runs (lines: $($text.Count), errors: $($errRecs.Count))" (-not $err -and $errRecs.Count -eq 0 -and $text.Count -gt 0) ("$err " + (($errRecs | Select-Object -First 2 | ForEach-Object { $_.ToString() }) -join ' ; '))
  foreach ($l in ($text | Select-Object -First 14)) { Say "        | $l" }
}
$h = @(& $global:JobHealth $strings | ForEach-Object { [string]$_ })
Check 'health score line present and within 0-100' ([bool]($h | Where-Object { $_ -match '^HEALTH SCORE: (\d+) / 100$' -and [int]$Matches[1] -le 100 }))
Check 'health data coverage line present' ([bool]($h | Where-Object { $_ -match '^Data coverage.*: \d+ / \d+$' }))

Say ''
Say '--- 9. Update safety'
Check 'no self-replacing updater left in code' ($src -notmatch 'Apply-Update' -and $src -notmatch 'DownloadData' -and $src -notmatch 'Copy-Item[^\r\n]*MC_SELF')

Say ''
Say "RESULT: $script:pass passed, $script:fail failed"
[IO.File]::WriteAllLines($out, $R, (New-Object Text.UTF8Encoding $false))
if ($script:fail -gt 0) { exit 1 }
