# Bağımlılıklar — PRO 2.0.0-alpha.5

## Ürüne giren
| Bileşen | Sürüm | Lisans | Nereden | Neden |
|---|---|---|---|---|
| .NET çalışma zamanı (WPF dahil) | 10.0 | MIT | Microsoft | Taşınabilir EXE'nin içinde gelir |
| System.Management | 10.0.0 | MIT | NuGet (Microsoft) | WMI okuma |
| System.Diagnostics.EventLog | 10.0.0 | MIT | NuGet (Microsoft) | Olay günlüğü okuma |

Başka NuGet paketi, yerel kitaplık, çekirdek sürücüsü ya da gömülü üçüncü taraf kod yoktur.

## Çalışırken kullanılan Windows bileşenleri (pakete dahil değil)
| Bileşen | Kullanım | Yoksa |
|---|---|---|
| WinGet (App Installer) | Program güncellemelerini listeleme ve kurma | "Desteklenmiyor" gösterilir |
| Windows Update Agent (COM) | Güncelleme listeleme | Satır "sorgulanamadı" |
| WMI, DXGI, kayıt defteri, olay günlüğü | Salt okunur envanter | İlgili değer "Bilinmiyor" |

## Yalnızca derleme ve test
| Bileşen | Kullanım |
|---|---|
| .NET SDK 11.0.100 (net10.0-windows hedefi) | Derleme |
| xunit, Microsoft.NET.Test.Sdk | Birim testleri |
| Inno Setup 6 | Kurulum paketi |
| GitHub Actions `windows-latest`, `windows-2022` | Derleme ve test makineleri |
| Python 3 | Teslimat betiği üreteci |

## Bilerek kullanılmayanlar
WinRing0 (güvenlik açığı), PawnIO (inceleme aşamasında; bkz. RESEARCH-SENSORS.md), LibreHardwareMonitorLib (PawnIO gerektirir), SQLite (yerel kitaplık ekler; kayıt için satır tabanlı günlük yeterli), Microsoft.WindowsPackageManager.ComInterop (araştırılıyor; bkz. DECISIONS K10).
