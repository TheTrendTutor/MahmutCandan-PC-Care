using System.Globalization;

namespace PcCare.Core;

/// <summary>Minimal two-language text table (extensible: add a column per language).</summary>
public static class Loc
{
    public static string Lang { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en";

    static readonly Dictionary<string, (string tr, string en)> Map = new()
    {
        ["unknown"] = ("Bilinmiyor", "Unknown"),
        ["notSupported"] = ("Desteklenmiyor", "Not supported"),
        ["yes"] = ("Evet", "Yes"), ["no"] = ("Hayır", "No"), ["on"] = ("Açık", "On"), ["off"] = ("KAPALI", "OFF"),
        // navigation
        ["nav.home"] = ("Ana ekran", "Home"), ["nav.pc"] = ("Bilgisayarım", "My computer"), ["nav.live"] = ("Canlı izleme", "Live monitor"),
        ["nav.tools"] = ("Windows araçları", "Windows tools"), ["nav.about"] = ("Hakkında", "About"),
        ["app.sub"] = ("ULTIMATE SYSTEM CONTROL CENTER", "ULTIMATE SYSTEM CONTROL CENTER"),
        ["app.foot"] = ("Yerel çalışır · Telemetri yok", "Runs locally · No telemetry"),
        // dashboard
        ["home.title"] = ("Bilgisayarınızın kontrolü sizde.", "Your computer. Your control."),
        ["home.sub"] = ("Güvenlik, performans ve sistem sağlığı tek merkezde.", "Security, performance and system health in one place."),
        ["home.health"] = ("Sistem sağlık puanı", "System health score"),
        ["home.analyze"] = ("Akıllı analiz", "Smart analysis"), ["home.analyzing"] = ("Analiz ediliyor...", "Analysing..."),
        ["home.readonly"] = ("Analiz salt okunurdur; sistemde hiçbir şeyi değiştirmez.", "Analysis is read-only; it changes nothing on the system."),
        ["home.last"] = ("Son analiz", "Last analysis"), ["home.coverage"] = ("Veri kapsamı", "Data coverage"),
        ["home.findings"] = ("Tespit edilenler", "Findings"), ["home.nofindings"] = ("Dikkat gerektiren bir şey bulunmadı.", "Nothing needs attention."),
        ["home.good"] = ("İyi durumda", "In good shape"), ["home.mid"] = ("İlgi isteyen konular var", "Some items need attention"), ["home.bad"] = ("Bakım gerekiyor", "Needs maintenance"),
        ["score.security"] = ("Güvenlik", "Security"), ["score.performance"] = ("Performans", "Performance"),
        ["score.hardware"] = ("Donanım ve depolama", "Hardware and storage"), ["score.stability"] = ("Kararlılık", "Stability"),
        ["live.cpu"] = ("İşlemci", "CPU"), ["live.ram"] = ("Bellek", "Memory"), ["live.net"] = ("Ağ", "Network"),
        ["live.down"] = ("indirme", "down"), ["live.up"] = ("yükleme", "up"), ["live.used"] = ("kullanımda", "in use"),
        ["live.title"] = ("Canlı izleme", "Live monitor"), ["live.sub"] = ("Son 2 dakika · saniyede bir ölçüm", "Last 2 minutes · one sample per second"),
        ["live.sensors"] = ("Sıcaklık ve fan: bu sürümde yok. Güvenli bir sensör sürücüsü seçilene kadar değer gösterilmez.", "Temperature and fans: not in this version. No value is shown until a safe sensor driver is chosen."),
        // findings
        ["f.rtp"] = ("Gerçek zamanlı virüs koruması kapalı.", "Real-time virus protection is off."),
        ["f.sig"] = ("Virüs tanımları {0} gündür güncellenmemiş.", "Virus definitions are {0} days old."),
        ["f.fw"] = ("Güvenlik duvarı en az bir ağ profilinde kapalı.", "The firewall is off for at least one network profile."),
        ["f.sb"] = ("Secure Boot kapalı.", "Secure Boot is off."),
        ["f.diskHealth"] = ("Bir disk sağlık uyarısı veriyor. Önemli dosyalarınızı yedekleyin.", "A disk reports a health warning. Back up your important files."),
        ["f.diskFree"] = ("Bir sürücüde boş alan %{0}.", "Free space on a drive is {0}%."),
        ["f.battery"] = ("Pil kapasitesi ilk hâlinin %{0} düzeyinde.", "Battery capacity is at {0}% of its design value."),
        ["f.crash"] = ("Son 14 günde {0} beklenmedik kapanma kaydı var. Tek başına donanım arızası kanıtı değildir.", "{0} unexpected shutdown(s) in the last 14 days. This alone does not prove a hardware fault."),
        ["f.reboot"] = ("Yeniden başlatma bekleyen güncelleme var.", "An update is waiting for a restart."),
        ["f.uptime"] = ("Bilgisayar {0} gündür yeniden başlatılmamış.", "The PC has not been restarted for {0} days."),
        ["f.ram"] = ("Bellek kullanımı %{0}.", "Memory usage is {0}%."),
        ["f.startup"] = ("Başlangıçta {0} program açılıyor.", "{0} programs start with Windows."),
        // inventory sections
        ["s.computer"] = ("Bilgisayar", "Computer"), ["s.board"] = ("Anakart ve BIOS", "Motherboard and BIOS"), ["s.cpu"] = ("İşlemci", "Processor"),
        ["s.gpu"] = ("Ekran kartı", "Graphics"), ["s.ram"] = ("Bellek (RAM)", "Memory (RAM)"), ["s.storage"] = ("Depolama", "Storage"),
        ["s.display"] = ("Ekran", "Display"), ["s.network"] = ("Ağ bağdaştırıcıları", "Network adapters"), ["s.battery"] = ("Pil", "Battery"),
        ["s.os"] = ("İşletim sistemi", "Operating system"), ["s.security"] = ("Güvenlik", "Security"),
        // inventory labels
        ["l.maker"] = ("Üretici", "Manufacturer"), ["l.model"] = ("Model", "Model"), ["l.type"] = ("Cihaz türü", "Device type"),
        ["l.serial"] = ("Seri numarası", "Serial number"), ["l.name"] = ("Bilgisayar adı", "Computer name"),
        ["l.board"] = ("Anakart", "Motherboard"), ["l.bios"] = ("BIOS sürümü", "BIOS version"), ["l.biosDate"] = ("BIOS tarihi", "BIOS date"),
        ["l.secureBoot"] = ("Secure Boot", "Secure Boot"), ["l.tpm"] = ("TPM", "TPM"), ["l.virt"] = ("Sanallaştırma (BIOS)", "Virtualization (firmware)"),
        ["l.hypervisor"] = ("Hypervisor çalışıyor", "Hypervisor present"),
        ["l.cores"] = ("Çekirdek / mantıksal işlemci", "Cores / logical processors"), ["l.clock"] = ("Azami frekans", "Max clock speed"),
        ["l.cache"] = ("Önbellek L2 / L3", "Cache L2 / L3"), ["l.arch"] = ("Mimari", "Architecture"), ["l.socket"] = ("Soket", "Socket"),
        ["l.vram"] = ("Ekran belleği", "Video memory"), ["l.driver"] = ("Sürücü sürümü", "Driver version"), ["l.driverDate"] = ("Sürücü tarihi", "Driver date"),
        ["l.resolution"] = ("Çözünürlük", "Resolution"),
        ["l.total"] = ("Toplam", "Total"), ["l.slots"] = ("Yuva (dolu / toplam)", "Slots (used / total)"), ["l.maxRam"] = ("Desteklenen azami bellek", "Maximum supported memory"),
        ["l.module"] = ("Modül", "Module"),
        ["l.health"] = ("Sağlık", "Health"), ["l.bus"] = ("Arabirim", "Interface"), ["l.firmware"] = ("Firmware", "Firmware"),
        ["l.temp"] = ("Sıcaklık", "Temperature"), ["l.wear"] = ("Aşınma", "Wear"), ["l.hours"] = ("Çalışma saati", "Power-on hours"),
        ["l.volume"] = ("Birim", "Volume"), ["l.free"] = ("boş", "free"),
        ["l.monitor"] = ("Monitör", "Monitor"),
        ["l.mac"] = ("MAC adresi", "MAC address"), ["l.speed"] = ("Bağlantı hızı", "Link speed"),
        ["l.charge"] = ("Şarj", "Charge"), ["l.batStatus"] = ("Durum", "Status"), ["l.design"] = ("Tasarım kapasitesi", "Design capacity"),
        ["l.full"] = ("Tam şarj kapasitesi", "Full charge capacity"), ["l.batHealth"] = ("Pil sağlığı", "Battery health"), ["l.cycles"] = ("Şarj döngüsü", "Cycle count"),
        ["l.charging"] = ("Şarj oluyor / prize takılı", "Charging / on AC"), ["l.discharging"] = ("Pilden çalışıyor", "On battery"),
        ["l.edition"] = ("Sürüm", "Edition"), ["l.version"] = ("Sürüm numarası", "Version"), ["l.build"] = ("Derleme", "Build"),
        ["l.installed"] = ("Kurulum tarihi", "Installed on"), ["l.boot"] = ("Son açılış", "Last boot"), ["l.uptime"] = ("Açık kalma süresi", "Uptime"),
        ["l.pendingReboot"] = ("Bekleyen yeniden başlatma", "Pending restart"),
        ["l.defender"] = ("Defender gerçek zamanlı koruma", "Defender real-time protection"), ["l.sig"] = ("Virüs tanımları", "Virus definitions"),
        ["l.firewall"] = ("Güvenlik duvarı", "Firewall"),
        ["t.desktop"] = ("Masaüstü", "Desktop"), ["t.laptop"] = ("Dizüstü", "Laptop"), ["t.aio"] = ("All-in-One", "All-in-One"),
        ["t.tablet"] = ("Tablet", "Tablet"), ["t.mini"] = ("Mini PC", "Mini PC"), ["t.vm"] = ("Sanal makine", "Virtual machine"),
        ["h.healthy"] = ("Sağlıklı", "Healthy"), ["h.warning"] = ("Uyarı", "Warning"), ["h.unhealthy"] = ("Sağlıksız", "Unhealthy"),
        ["d.days"] = ("gün", "days"), ["d.hours"] = ("saat", "h"), ["d.daysOld"] = ("gün önce", "days ago"),
        // computer page
        ["pc.title"] = ("Bilgisayarım", "My computer"), ["pc.sub"] = ("Donanım ve sistem kimlik kartı. Okunamayan değerler \"Bilinmiyor\" olarak gösterilir.", "Hardware and system identity card. Values that cannot be read are shown as \"Unknown\"."),
        ["pc.export"] = ("Dışa aktar", "Export"), ["pc.mask"] = ("Özel bilgileri gizle (seri no, bilgisayar adı, MAC)", "Hide private details (serial, computer name, MAC)"),
        ["pc.saved"] = ("Rapor kaydedildi", "Report saved"), ["pc.saveFail"] = ("Rapor kaydedilemedi", "Could not save the report"),
        ["pc.admin"] = ("Bazı değerler (TPM, disk sıcaklığı, aşınma) yalnızca yönetici yetkisiyle okunabilir.", "Some values (TPM, disk temperature, wear) can only be read with administrator rights."),
        // tools
        ["tools.title"] = ("Windows araçları", "Windows tools"), ["tools.sub"] = ("Windows'un kendi yönetim araçları, tek tıkla.", "Windows' own management tools, one click away."),
        ["tools.open"] = ("Aç", "Open"), ["tools.fail"] = ("Açılamadı (bu Windows sürümünde olmayabilir)", "Could not open (may not exist on this Windows edition)"),
        // about
        ["about.title"] = ("Hakkında", "About"),
        ["about.text"] = ("MahmutCandan PC Care PRO, bilgisayar bakımı, donanım analizi ve sistem yönetimini tek merkezde toplar.", "MahmutCandan PC Care PRO brings PC maintenance, hardware analysis and system management together."),
        ["about.alpha"] = ("Bu bir alfa sürümdür. Yalnızca salt okunur modüller içerir; sistemde değişiklik yapan hiçbir işlem yoktur. Bakım işlemleri için şimdilik PC Care v1.6 kullanılır.", "This is an alpha version. It contains read-only modules only; nothing in it changes the system. For maintenance tasks PC Care v1.6 is used for now."),
        ["about.privacy"] = ("Telemetri yoktur. Hiçbir bilgi bilgisayarınızdan dışarı gönderilmez.", "No telemetry. No information leaves your computer."),
        ["about.version"] = ("Sürüm", "Version"),
    };

    public static string T(string key) => Map.TryGetValue(key, out var v) ? (Lang == "tr" ? v.tr : v.en) : key;
    public static string T(string key, params object[] args) => string.Format(T(key), args);
    /// <summary>Culture-correct upper case (Turkish i/ı need the Turkish rules).</summary>
    public static string Upper(string s) => s.ToUpper(CultureInfo.GetCultureInfo(Lang == "tr" ? "tr-TR" : "en-US"));
    public static bool Has(string key) => Map.ContainsKey(key);
    public static IEnumerable<string> Keys => Map.Keys;
    public static string YesNo(bool? b) => b is null ? T("unknown") : (b.Value ? T("yes") : T("no"));
    public static string OnOff(bool? b) => b is null ? T("unknown") : (b.Value ? T("on") : T("off"));
}
