namespace PcCare.Core;

/// <summary>Fixed allow-list of Windows' own tools. Nothing outside this list can be launched from the Tools page.</summary>
public sealed record WinTool(string Id, string File, string Args, string Tr, string En, string TrDesc, string EnDesc)
{
    public string Name => Loc.Lang == "tr" ? Tr : En;
    public string Description => Loc.Lang == "tr" ? TrDesc : EnDesc;
}

public static class WindowsTools
{
    public static readonly IReadOnlyList<WinTool> All = new List<WinTool>
    {
        new("taskmgr", "taskmgr.exe", "", "Görev Yöneticisi", "Task Manager", "Çalışan programlar ve kaynak kullanımı.", "Running programs and resource usage."),
        new("devmgmt", "devmgmt.msc", "", "Aygıt Yöneticisi", "Device Manager", "Donanımlar ve sürücüleri.", "Hardware devices and their drivers."),
        new("diskmgmt", "diskmgmt.msc", "", "Disk Yönetimi", "Disk Management", "Diskler ve bölümler.", "Disks and partitions."),
        new("eventvwr", "eventvwr.msc", "", "Olay Görüntüleyicisi", "Event Viewer", "Windows hata ve olay kayıtları.", "Windows error and event logs."),
        new("msinfo", "msinfo32.exe", "", "Sistem Bilgisi", "System Information", "Ayrıntılı donanım ve yazılım dökümü.", "Detailed hardware and software summary."),
        new("resmon", "resmon.exe", "", "Kaynak İzleyicisi", "Resource Monitor", "İşlemci, bellek, disk ve ağ ayrıntıları.", "CPU, memory, disk and network detail."),
        new("perfmon", "perfmon.msc", "", "Performans İzleyicisi", "Performance Monitor", "Performans sayaçları ve kayıtları.", "Performance counters and logs."),
        new("reliability", "perfmon.exe", "/rel", "Güvenilirlik İzleyicisi", "Reliability Monitor", "Çökme ve kurulum geçmişi, gün gün.", "Crash and install history, day by day."),
        new("mdsched", "mdsched.exe", "", "Bellek Tanılama", "Memory Diagnostic", "RAM testi (yeniden başlatma ister).", "RAM test (requires a restart)."),
        new("dxdiag", "dxdiag.exe", "", "DirectX Tanılama", "DirectX Diagnostic", "Ekran ve ses donanımı bilgisi.", "Display and sound hardware information."),
        new("security", "windowsdefender:", "", "Windows Güvenliği", "Windows Security", "Virüs koruması ve güvenlik ayarları.", "Virus protection and security settings."),
        new("rstrui", "rstrui.exe", "", "Sistem Geri Yükleme", "System Restore", "Geri yükleme noktasına dönme.", "Return to a restore point."),
        new("services", "services.msc", "", "Hizmetler", "Services", "Windows servisleri.", "Windows services."),
        new("taskschd", "taskschd.msc", "", "Görev Zamanlayıcı", "Task Scheduler", "Zamanlanmış görevler.", "Scheduled tasks."),
        new("ncpa", "ncpa.cpl", "", "Ağ Bağlantıları", "Network Connections", "Ağ bağdaştırıcıları.", "Network adapters."),
        new("control", "control.exe", "", "Denetim Masası", "Control Panel", "Klasik ayarlar.", "Classic settings."),
        new("settings", "ms-settings:", "", "Windows Ayarları", "Windows Settings", "Windows ayarlar uygulaması.", "The Windows Settings app."),
        new("update", "ms-settings:windowsupdate", "", "Windows Update", "Windows Update", "Güncelleme ayarları ve geçmişi.", "Update settings and history."),
        new("features", "optionalfeatures.exe", "", "Windows Özellikleri", "Windows Features", "İsteğe bağlı Windows bileşenleri.", "Optional Windows components."),
        new("recovery", "ms-settings:recovery", "", "Kurtarma", "Recovery", "Sıfırlama ve gelişmiş başlangıç.", "Reset and advanced startup."),
        new("certmgr", "certmgr.msc", "", "Sertifikalar", "Certificates", "Kullanıcı sertifikaları.", "User certificates."),
        new("cleanmgr", "cleanmgr.exe", "", "Disk Temizleme", "Disk Cleanup", "Windows'un kendi temizlik aracı.", "Windows' own cleanup tool."),
    };

    public static WinTool? Find(string id) => All.FirstOrDefault(t => t.Id == id);
}
