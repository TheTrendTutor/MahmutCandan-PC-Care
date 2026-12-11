<#
.SYNOPSIS
  Signs release files with a code-signing certificate that is already available in the current user's certificate store
  (for example while SimplySign Desktop is logged in). NOT RUN YET: no certificate exists.

.DESCRIPTION
  No password, PIN, one-time code or key file is accepted or stored by this script.
  It selects a certificate by thumbprint or subject, signs with SHA-256, adds an RFC 3161 timestamp and verifies the result.

.EXAMPLE
  pwsh pro\build\sign.ps1 -Thumbprint 0123ABCD... -Files rel\*.exe
#>
param(
  [string]$Thumbprint,
  [string]$Subject,
  [Parameter(Mandatory)][string[]]$Files,
  [string]$TimestampUrl = 'http://time.certum.pl'
)
$ErrorActionPreference = 'Stop'
if (-not $Thumbprint -and -not $Subject) { throw 'Give -Thumbprint or -Subject.' }
$tool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
if (-not $tool) { throw 'signtool.exe not found (install the Windows SDK).' }
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object { ($Thumbprint -and $_.Thumbprint -eq ($Thumbprint -replace '\s', '')) -or ($Subject -and $_.Subject -like "*$Subject*") }
if (@($cert).Count -ne 1) { throw "Expected exactly one matching code-signing certificate, found $(@($cert).Count). Is SimplySign Desktop logged in?" }
if ($cert.NotAfter -lt (Get-Date)) { throw 'The certificate has expired.' }
$failed = 0
foreach ($f in (Get-ChildItem $Files)) {
  & $tool.FullName sign /fd SHA256 /tr $TimestampUrl /td SHA256 /sha1 $cert.Thumbprint $f.FullName
  if ($LASTEXITCODE -ne 0) { Write-Host "SIGN FAILED: $($f.Name)"; $failed++; continue }
  & $tool.FullName verify /pa /all $f.FullName | Out-Null
  $sig = Get-AuthenticodeSignature $f.FullName
  if ($LASTEXITCODE -ne 0 -or $sig.Status -ne 'Valid' -or -not $sig.TimeStamperCertificate) { Write-Host "VERIFY FAILED: $($f.Name) ($($sig.Status), timestamp: $([bool]$sig.TimeStamperCertificate))"; $failed++; continue }
  Write-Host ("SIGNED  {0}  {1}  {2}" -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLower(), $f.Name, $sig.SignerCertificate.Subject)
}
if ($failed -gt 0) { exit 1 }
