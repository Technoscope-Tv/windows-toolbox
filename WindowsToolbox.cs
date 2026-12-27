// Technoscope Windows Kokpit
// by Kamil Özgen · Technoscope — MIT License
// Windows'un ayar pencerelerini tek tıkla açar; onarım ve temizlik araçlarını sorarak çalıştırır.
// Windows, .NET Framework 4.x, tek dosya, harici kütüphane yok
// Komut satırı: --selftest [dosya]   ·   --ekran dosya.png tr|en|de acik|koyu [sekme]   ·   --onar <araç> tr|en|de (program kendisi kullanır)
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

[assembly: AssemblyTitle("Technoscope Windows Kokpit")]
[assembly: AssemblyProduct("Technoscope Windows Kokpit")]
[assembly: AssemblyCompany("Kamil Özgen · Technoscope")]
[assembly: AssemblyCopyright("© 2026 Kamil Özgen · Technoscope")]
[assembly: AssemblyDescription("Windows ayarları ve onarım araçları, tek tıkla")]
[assembly: AssemblyVersion("4.0.0.0")]
[assembly: AssemblyFileVersion("4.0.0.0")]

namespace Technoscope
{
    static class Dil
    {
        public static int K;
        public static readonly string[] Kodlar = { "tr", "en", "de" };
        public static readonly string[] Adlar = { "Türkçe", "English", "Deutsch" };
        public static string T(string tr, string en, string de) { return K == 1 ? en : K == 2 ? de : tr; }
        public static CultureInfo Kultur { get { return new CultureInfo(K == 1 ? "en-US" : K == 2 ? "de-DE" : "tr-TR"); } }

        // Kayıtlı dil; yoksa Windows'un dili
        public static void Yukle(string dosya)
        {
            string w = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            K = w == "tr" ? 0 : w == "de" ? 2 : 1;
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|dil|")) { int i = Array.IndexOf(Kodlar, s.Substring(9)); if (i >= 0) K = i; }
            }
            catch { }
        }
    }

    // ================= Araçlar =================
    class Yazi
    {
        public readonly string[] V;
        public Yazi(string tr, string en, string de) { V = new[] { tr, en, de }; }
        public override string ToString() { return V[Dil.K]; }
    }

    // Onarımın bir adımı: System32 içindeki program ve değişmez parametreleri
    class Adim { public Yazi Ad; public string Dosya, Arg; }

    class Arac
    {
        public string Id, Sekme, Komut; public int Simge; public Yazi Ad, Acik;
        public Yazi Bilgi, Uyari;      // onarım araçlarında onay ve uyarı yazısı
        public Adim[] Adimlar;         // dolu ise yönetici izniyle ayrı pencerede çalışır
        public bool Kendi;             // kullanıcının eklediği komut
    }

    static class Araclar
    {
        public static readonly string[] Sekmeler = { "ses", "ag", "ekran", "sistem", "onarim" };
        public static readonly List<Arac> Liste = new List<Arac>();

        static Yazi Y(string tr, string en, string de) { return new Yazi(tr, en, de); }
        static string sekme;
        static void A(string id, string komut, int simge, Yazi ad, Yazi acik) { Liste.Add(new Arac { Id = id, Sekme = sekme, Komut = komut, Simge = simge, Ad = ad, Acik = acik }); }
        static void O(string id, int simge, Yazi ad, Yazi acik, Yazi bilgi, Yazi uyari, params Adim[] adimlar)
        { Liste.Add(new Arac { Id = id, Sekme = sekme, Simge = simge, Ad = ad, Acik = acik, Bilgi = bilgi, Uyari = uyari, Adimlar = adimlar.Length > 0 ? adimlar : null }); }
        static Adim D(string dosya, string arg, Yazi ad) { return new Adim { Dosya = dosya, Arg = arg, Ad = ad }; }

        static Araclar()
        {
            sekme = "ses";
            A("hoparlor", "control mmsys.cpl,,0", 0xE7F5, Y("Hoparlörler", "Speakers", "Lautsprecher"), Y("Varsayılan ses çıkışını seçin", "Choose the default output", "Standardausgabe wählen"));
            A("mikrofon", "control mmsys.cpl,,1", 0xE720, Y("Mikrofonlar", "Microphones", "Mikrofone"), Y("Varsayılan mikrofonu seçin", "Choose the default microphone", "Standardmikrofon wählen"));
            A("winses", "control mmsys.cpl,,2", 0xEA8F, Y("Windows sesleri", "Windows sounds", "Windows-Klänge"), Y("Uyarı ve olay sesleri", "Alert and event sounds", "Warn- und Ereignistöne"));
            A("iletisim", "control mmsys.cpl,,3", 0xE717, Y("İletişim", "Communications", "Kommunikation"), Y("Görüşmede sesi kısma ayarı", "Lower other sounds during calls", "Töne bei Anrufen absenken"));
            A("karistirici", "sndvol", 0xE9E9, Y("Ses karıştırıcısı", "Volume mixer", "Lautstärkemixer"), Y("Program başına ses seviyesi", "Volume per program", "Lautstärke pro Programm"));
            A("sesayar", "ms-settings:sound", 0xE767, Y("Ses ayarları", "Sound settings", "Sound-Einstellungen"), Y("Yeni Ayarlar ekranı", "The modern Settings page", "Die neue Einstellungsseite"));
            A("uygulamases", "ms-settings:apps-volume", 0xE71D, Y("Uygulama sesleri", "App volume", "App-Lautstärke"), Y("Program başına ses ve cihaz", "Volume and device per app", "Lautstärke und Gerät pro App"));
            A("mikizin", "ms-settings:privacy-microphone", 0xE72E, Y("Mikrofon izinleri", "Microphone access", "Mikrofonzugriff"), Y("Hangi programlar kullanabilir", "Which programs may use it", "Welche Programme dürfen"));
            A("kameraizin", "ms-settings:privacy-webcam", 0xE722, Y("Kamera izinleri", "Camera access", "Kamerazugriff"), Y("Hangi programlar kullanabilir", "Which programs may use it", "Welche Programme dürfen"));

            sekme = "ag";
            A("agkart", "control ncpa.cpl", 0xE968, Y("Ağ bağdaştırıcıları", "Network adapters", "Netzwerkadapter"), Y("Ethernet, Wi-Fi, Dante", "Ethernet, Wi-Fi, Dante", "Ethernet, WLAN, Dante"));
            A("duvar", "control firewall.cpl", 0xE83D, Y("Güvenlik duvarı", "Firewall", "Firewall"), Y("İzin verilen programlar", "Allowed programs", "Zugelassene Programme"));
            A("bluetooth", "ms-settings:bluetooth", 0xE702, Y("Bluetooth", "Bluetooth", "Bluetooth"), Y("Kulaklık ve diğer cihazlar", "Headphones and other devices", "Kopfhörer und andere Geräte"));
            A("aygit", "devmgmt.msc", 0xE772, Y("Aygıt Yöneticisi", "Device Manager", "Geräte-Manager"), Y("Donanım ve sürücüler", "Hardware and drivers", "Hardware und Treiber"));
            A("fare", "control main.cpl", 0xE962, Y("Fare", "Mouse", "Maus"), Y("Hız, düğmeler, imleç", "Speed, buttons, pointer", "Tempo, Tasten, Zeiger"));
            A("oyunkolu", "control joy.cpl", 0xE7FC, Y("Oyun kolları", "Game controllers", "Gamecontroller"), Y("Kol testi ve ayarı", "Test and calibrate", "Testen und kalibrieren"));

            sekme = "ekran";
            A("ekranayar", "ms-settings:display", 0xE7F4, Y("Ekran ayarları", "Display settings", "Anzeigeeinstellungen"), Y("Çözünürlük, yerleşim, ölçek", "Resolution, layout, scale", "Auflösung, Anordnung, Skalierung"));
            A("guc", "control powercfg.cpl", 0xE7E8, Y("Güç planı", "Power plan", "Energiesparplan"), Y("Performans ve uyku", "Performance and sleep", "Leistung und Ruhezustand"));
            A("saat", "control timedate.cpl", 0xE823, Y("Tarih ve saat", "Date and time", "Datum und Uhrzeit"), Y("Saat ve saat dilimi", "Clock and time zone", "Uhr und Zeitzone"));
            A("bolge", "control intl.cpl", 0xE909, Y("Bölge biçimleri", "Region formats", "Regionsformate"), Y("Tarih, sayı, para biçimi", "Date, number, currency", "Datum, Zahl, Währung"));
            A("klavye", "ms-settings:regionlanguage", 0xE765, Y("Dil ve klavye", "Language and keyboard", "Sprache und Tastatur"), Y("Dil sırası, klavyeler", "Language order, keyboards", "Sprachreihenfolge, Tastaturen"));

            sekme = "sistem";
            A("gorev", "taskmgr", 0xE9D9, Y("Görev Yöneticisi", "Task Manager", "Task-Manager"), Y("Çalışan programlar", "Running programs", "Laufende Programme"));
            A("kaynak", "resmon", 0xE9D2, Y("Kaynak İzleyicisi", "Resource Monitor", "Ressourcenmonitor"), Y("İşlemci, disk, ağ kullanımı", "CPU, disk, network usage", "CPU-, Disk-, Netzlast"));
            A("kaldir", "control appwiz.cpl", 0xE74D, Y("Program kaldır", "Uninstall programs", "Programme deinstallieren"), Y("Programlar ve Özellikler", "Programs and Features", "Programme und Features"));
            A("sistemoz", "control sysdm.cpl", 0xE7F8, Y("Sistem özellikleri", "System properties", "Systemeigenschaften"), Y("Bilgisayar adı, gelişmiş", "Computer name, advanced", "Computername, erweitert"));
            A("baslangic", "ms-settings:startupapps", 0xE768, Y("Açılışta başlayanlar", "Startup apps", "Autostart"), Y("Windows ile açılan programlar", "Apps that start with Windows", "Apps, die mit Windows starten"));
            A("update", "ms-settings:windowsupdate", 0xE895, Y("Windows Update", "Windows Update", "Windows Update"), Y("Güncellemeler", "Updates", "Updates"));
            A("hizmet", "services.msc", 0xE912, Y("Hizmetler", "Services", "Dienste"), Y("Arka plan hizmetleri", "Background services", "Hintergrunddienste"));
            A("zamanlayici", "taskschd.msc", 0xE787, Y("Görev Zamanlayıcı", "Task Scheduler", "Aufgabenplanung"), Y("Zamanlanmış görevler", "Scheduled tasks", "Geplante Aufgaben"));
            A("olay", "eventvwr.msc", 0xE7BA, Y("Olay Görüntüleyicisi", "Event Viewer", "Ereignisanzeige"), Y("Hata kayıtları", "Error logs", "Fehlerprotokolle"));
            A("diskyon", "diskmgmt.msc", 0xEDA2, Y("Disk Yönetimi", "Disk Management", "Datenträgerverwaltung"), Y("Dikkat: disk silinebilir", "Careful: can erase disks", "Vorsicht: kann Disks löschen"));
            A("bilgi", "msinfo32", 0xE946, Y("Sistem bilgisi", "System Information", "Systeminformationen"), Y("Donanım ve Windows özeti", "Hardware and Windows summary", "Hardware und Windows"));
            A("dxdiag", "dxdiag", 0xE7F1, Y("DirectX tanılama", "DirectX diagnostics", "DirectX-Diagnose"), Y("Ekran kartı ve ses bilgisi", "Graphics and sound details", "Grafik- und Sounddetails"));

            sekme = "onarim";
            O("windows", 0xE90F, Y("Windows'u onar", "Repair Windows", "Windows reparieren"), Y("Önce bunu deneyin, 15-45 dk", "Try this first, 15-45 min", "Zuerst versuchen, 15-45 Min."),
                Y("Windows'un bozulan sistem dosyalarını bulup onarır. Belgelerinize ve programlarınıza dokunmaz.\n\nİnternet gerekir ve 15-45 dakika sürebilir. Yüzde bir süre aynı yerde kalırsa normaldir, pencereyi kapatmayın.",
                  "Finds and repairs damaged Windows system files. Your documents and programs are not touched.\n\nNeeds internet and can take 15-45 minutes. It is normal for the percentage to stay still for a while; do not close the window.",
                  "Findet und repariert beschädigte Windows-Systemdateien. Ihre Dokumente und Programme bleiben unberührt.\n\nBenötigt Internet und kann 15-45 Minuten dauern. Es ist normal, dass die Prozentanzeige zeitweise stehen bleibt; das Fenster nicht schließen."), null,
                D("dism.exe", "/Online /Cleanup-Image /RestoreHealth", Y("Onarım kaynağı düzeltiliyor", "Repairing the component store", "Komponentenspeicher wird repariert")),
                D("sfc.exe", "/scannow", Y("Windows dosyaları taranıyor", "Scanning Windows files", "Windows-Dateien werden geprüft")));
            O("sfc", 0xE9D5, Y("Dosya taraması", "File scan", "Dateiprüfung"), Y("sfc /scannow, 5-15 dk", "sfc /scannow, 5-15 min", "sfc /scannow, 5-15 Min."),
                Y("Sadece Windows dosyalarını tarar, bozuk olanları onarır. 5-15 dakika sürer.", "Scans only the Windows files and repairs damaged ones. Takes 5-15 minutes.", "Prüft nur die Windows-Dateien und repariert beschädigte. Dauert 5-15 Minuten."), null,
                D("sfc.exe", "/scannow", Y("Windows dosyaları taranıyor", "Scanning Windows files", "Windows-Dateien werden geprüft")));
            O("disk", 0xEDA2, Y("Diski kontrol et", "Check the disk", "Datenträger prüfen"), Y("C: diskinde hata arar", "Looks for errors on C:", "Sucht Fehler auf C:"),
                Y("C: diskinde dosya sistemi hatası arar. Bilgisayarı kullanmaya devam edebilirsiniz.", "Looks for file system errors on drive C:. You can keep using the computer.", "Sucht Dateisystemfehler auf Laufwerk C:. Sie können weiterarbeiten."),
                Y("Disk okunup yazılacağı için kayıt ya da yayın sırasında başlatmayın.", "The disk will be busy: do not start it while recording or broadcasting.", "Der Datenträger wird belastet: nicht während Aufnahme oder Sendung starten."),
                D("chkdsk.exe", "C: /scan", Y("C: diski kontrol ediliyor", "Checking drive C:", "Laufwerk C: wird geprüft")));
            O("dns", 0xE774, Y("İnternet adreslerini yenile", "Refresh internet addresses", "Internetadressen erneuern"), Y("Bazı siteler açılmıyorsa", "If some sites do not open", "Wenn Seiten nicht laden"),
                Y("Windows'un hatırladığı site adreslerini (DNS önbelleği) siler. Bağlantınız kesilmez, hemen biter.", "Clears the site addresses Windows remembers (DNS cache). Your connection stays up; finishes at once.", "Löscht die von Windows gemerkten Adressen (DNS-Cache). Die Verbindung bleibt bestehen; sofort fertig."), null,
                D("ipconfig.exe", "/flushdns", Y("DNS önbelleği siliniyor", "Clearing the DNS cache", "DNS-Cache wird geleert")));
            O("winsock", 0xE968, Y("Ağı sıfırla", "Reset the network", "Netzwerk zurücksetzen"), Y("Son çare, yeniden başlatma ister", "Last resort, needs a restart", "Letztes Mittel, Neustart nötig"),
                Y("İnternet hiç çalışmıyorsa deneyin. Windows'un ağ bağlantı katmanını (Winsock) ilk haline döndürür. Bilgisayarı yeniden başlatınca geçerli olur.", "Try this if the internet does not work at all. Returns the Windows network layer (Winsock) to its original state. Takes effect after a restart.", "Wenn das Internet gar nicht funktioniert. Setzt die Windows-Netzwerkschicht (Winsock) zurück. Wirkt nach einem Neustart."),
                Y("VPN, güvenlik ya da ağ programlarının yeniden kurulması gerekebilir. Son çare olarak kullanın.", "VPN, security or network programs may have to be reinstalled. Use it as a last resort.", "VPN-, Sicherheits- oder Netzwerkprogramme müssen evtl. neu installiert werden. Nur als letztes Mittel."),
                D("netsh.exe", "winsock reset", Y("Winsock sıfırlanıyor", "Resetting Winsock", "Winsock wird zurückgesetzt")));
            O("seshizmet", 0xE767, Y("Sesi yeniden başlat", "Restart the sound", "Ton neu starten"), Y("Ses kaybolduysa", "If the sound is gone", "Wenn der Ton weg ist"),
                Y("Windows'un ses hizmetini kapatıp açar. Ses birkaç saniye kesilir.", "Stops and starts the Windows audio service. The sound is gone for a few seconds.", "Beendet und startet den Windows-Audiodienst. Der Ton ist einige Sekunden weg."),
                Y("Yayın ya da kayıt sırasında kullanmayın. vMix, Voicemeeter, Dante ve DaVinci Resolve gibi programların sesi kesilir, yeniden başlatmanız gerekebilir.", "Do not use it while broadcasting or recording. Programs such as vMix, Voicemeeter, Dante and DaVinci Resolve lose their sound and may need a restart.", "Nicht während Sendung oder Aufnahme verwenden. Programme wie vMix, Voicemeeter, Dante und DaVinci Resolve verlieren den Ton und müssen evtl. neu gestartet werden."),
                D(@"WindowsPowerShell\v1.0\powershell.exe", "-NoProfile -Command \"try { Restart-Service -Name Audiosrv -Force -ErrorAction Stop } catch { Write-Host $_; exit 1 }\"", Y("Ses hizmeti yeniden başlatılıyor", "Restarting the audio service", "Audiodienst wird neu gestartet")));
            O("masaustu", 0xE7F4, Y("Masaüstünü yenile", "Refresh the desktop", "Desktop neu laden"), Y("Görev çubuğu donduysa", "If the taskbar is frozen", "Wenn die Taskleiste hängt"),
                Y("Görev çubuğunu ve masaüstünü yeniden başlatır. Ekran bir an boşalır, sonra geri gelir.", "Restarts the taskbar and the desktop. The screen goes empty for a moment and comes back.", "Startet Taskleiste und Desktop neu. Der Bildschirm ist kurz leer und kommt zurück."),
                Y("Açık klasör pencereleri kapanır. Dosya kopyalıyorsanız önce bitmesini bekleyin.", "Open folder windows will close. If files are being copied, wait for that to finish.", "Offene Ordnerfenster werden geschlossen. Laufende Kopiervorgänge erst abwarten."));
            O("gecici", 0xE74D, Y("Geçici dosyaları sil", "Delete temporary files", "Temporäre Dateien löschen"), Y("Önce boyutunu gösterir", "Shows the size first", "Zeigt zuerst die Größe"), Y("-", "-", "-"), null);
            O("artik", 0xE895, Y("Güncelleme artıklarını sil", "Delete update leftovers", "Update-Reste löschen"), Y("Eski Windows Update dosyaları", "Old Windows Update files", "Alte Windows-Update-Dateien"),
                Y("Windows güncellemelerinden kalan, yerine yenisi gelmiş eski sistem dosyalarını siler. 5-30 dakika sürebilir.", "Deletes old system files left behind by Windows updates and already replaced by newer ones. Can take 5-30 minutes.", "Löscht alte Systemdateien, die nach Windows-Updates übrig und bereits ersetzt sind. Kann 5-30 Minuten dauern."),
                Y("Eski sürümü silinen güncellemeler sonradan kaldırılamayabilir.", "Updates whose old version is deleted may no longer be removable.", "Updates, deren alte Version gelöscht wurde, lassen sich evtl. nicht mehr deinstallieren."),
                D("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup", Y("Güncelleme artıkları siliniyor", "Deleting update leftovers", "Update-Reste werden gelöscht")));
            A("cop", "explorer shell:RecycleBinFolder", 0xE7B8, Y("Geri Dönüşüm Kutusu", "Recycle Bin", "Papierkorb"), Y("Açar, boşaltmak size kalır", "Opens it, emptying is up to you", "Öffnet ihn, leeren Sie selbst"));
        }

        public static string SekmeAdi(string s)
        {
            switch (s)
            {
                case "fav": return Dil.T("★  Sık Kullanılan", "★  Favourites", "★  Favoriten");
                case "ses": return Dil.T("Ses", "Sound", "Ton");
                case "ag": return Dil.T("Ağ ve Cihazlar", "Network & Devices", "Netzwerk & Geräte");
                case "ekran": return Dil.T("Ekran ve Dil", "Display & Language", "Anzeige & Sprache");
                case "sistem": return Dil.T("Sistem", "System", "System");
                case "onarim": return Dil.T("Onarım", "Repair", "Reparatur");
                case "gizle": return Dil.T("Sağ Tıkta Görünenler", "Shown in Right-click", "Im Rechtsklick sichtbar");
                case "yeni": return Dil.T("\"Yeni\" Listesi", "The \"New\" List", "Liste \"Neu\"");
                case "klasor": return Dil.T("Sağ Tık Menüsü", "Right-click Menu", "Rechtsklick-Menü");
                default: return Dil.T("Kendi Komutlarım", "My Commands", "Meine Befehle");
            }
        }
    }

    // ================= Açma =================
    static class Calistir
    {
        public static void Ayir(string k, out string dosya, out string arg)
        {
            k = Environment.ExpandEnvironmentVariables(k.Trim()); arg = "";
            if (k.StartsWith("\"")) { int q = k.IndexOf('"', 1); if (q > 0) { dosya = k.Substring(1, q - 1); arg = k.Substring(q + 1).Trim(); return; } }
            if (File.Exists(k) || Directory.Exists(k)) { dosya = k; return; }
            int b = k.IndexOf(' ');
            dosya = b < 0 ? k : k.Substring(0, b);
            if (b > 0) arg = k.Substring(b + 1).Trim();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr ust, IntPtr sonra, string sinif, string baslik);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int k);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

        // Ses penceresi zaten açıksa Windows istenen sekmeye geçmez, eskisini öne getirir: sekmeyi burada biz değiştiririz.
        public static bool SesSekmesi(string komut)
        {
            const string on = "control mmsys.cpl,,"; int sayfa;
            if (!komut.StartsWith(on) || !int.TryParse(komut.Substring(on.Length), out sayfa)) return false;
            foreach (var baslik in new[] { "Ses", "Sound" })
            {
                var h = IntPtr.Zero;
                while ((h = FindWindowEx(IntPtr.Zero, h, "#32770", baslik)) != IntPtr.Zero)
                {
                    uint pid; GetWindowThreadProcessId(h, out pid);
                    try { if (!Process.GetProcessById((int)pid).ProcessName.Equals("rundll32", StringComparison.OrdinalIgnoreCase)) continue; } catch { continue; }
                    if (!PostMessage(h, 0x465 /* PSM_SETCURSEL */, (IntPtr)sayfa, IntPtr.Zero)) continue;
                    if (IsIconic(h)) ShowWindow(h, 9);
                    SetForegroundWindow(h);
                    return true;
                }
            }
            return false;
        }

        public static void Ac(string komut)
        {
            if (SesSekmesi(komut)) return;
            string d, a; Ayir(komut, out d, out a);
            Process.Start(new ProcessStartInfo(d, a) { UseShellExecute = true });
        }
    }

    // ================= Sağ tık klasörleri =================
    // Klasörleri masaüstünün sağ tık menüsüne alt menü açmadan, iki çizgi arasında tek grup olarak yazar (yalnız bu kullanıcı, yönetici izni gerekmez).
    // Liste kayıt defterinin kendisinde durur; program kapalıyken, hatta silinse de menü çalışır.
    class Klasor { public string Ad, Yol, Simge = KlasorMenu.VarsayilanSimge; }

    static class KlasorMenu
    {
        public const string Kok = @"Software\Classes\DesktopBackground\Shell";
        const string On = "TechnoscopeKlasor_"; // ardışık adlar menüde yan yana durur
        const string EskiAlt = "TechnoscopeKlasorler"; // v1.1'in "Klasörlerim" alt menüsü
        public const int EnCok = 16;
        public const string VarsayilanSimge = "shell32.dll,3";
        public static List<Klasor> Ornek; // yalnız ekran görüntüsünde

        static List<Klasor> Coz(Microsoft.Win32.RegistryKey k, string on)
        {
            var l = new List<Klasor>();
            if (k == null) return l;
            foreach (var n in k.GetSubKeyNames().Where(x => x.StartsWith(on, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x, StringComparer.Ordinal))
                using (var o = k.OpenSubKey(n))
                {
                    var yol = o.GetValue("Klasor") as string;
                    if (yol != null) l.Add(new Klasor { Ad = ((o.GetValue("MUIVerb") as string) ?? yol).Replace("&&", "&").Trim(), Yol = yol, Simge = (o.GetValue("Icon") as string) ?? VarsayilanSimge });
                }
            return l;
        }

        public static List<Klasor> Oku(string kok = Kok)
        {
            if (Ornek != null) return Ornek;
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(kok)) return Coz(k, On);
        }

        // v1.1'de eklenen klasörleri alt menüden ana menüye taşır
        public static void EskiyiTasi(string kok = Kok)
        {
            try
            {
                var hkcu = Microsoft.Win32.Registry.CurrentUser;
                List<Klasor> eski;
                using (var k = hkcu.OpenSubKey(kok + @"\" + EskiAlt + @"\shell")) eski = Coz(k, "k");
                if (eski.Count > 0)
                {
                    var l = Oku(kok);
                    l.AddRange(eski.Where(e => !l.Any(x => string.Equals(x.Yol, e.Yol, StringComparison.OrdinalIgnoreCase))));
                    Yaz(l, kok);
                }
                hkcu.DeleteSubKeyTree(kok + @"\" + EskiAlt, false);
            }
            catch { }
        }

        public static string Komut(string yol)
        {
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            // Program doğrudan çalışır; klasör ve diğer dosyaları explorer varsayılanıyla açar
            if (ProgramMi(yol)) return "\"" + yol + "\"";
            // "D:\" tırnak içinde yazılırsa son ters bölü tırnağı bozar
            return "\"" + explorer + "\" " + (yol.EndsWith("\\") && yol.IndexOf(' ') < 0 ? yol : "\"" + yol.TrimEnd('\\') + "\"");
        }

        public static void Yaz(IList<Klasor> l, string kok = Kok)
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(kok))
            {
                foreach (var n in k.GetSubKeyNames().Where(x => x.StartsWith(On, StringComparison.OrdinalIgnoreCase))) k.DeleteSubKeyTree(n, false);
                int adet = Math.Min(l.Count, EnCok);
                for (int i = 0; i < adet; i++)
                    using (var o = k.CreateSubKey(On + i.ToString("00")))
                    {
                        string ad = l[i].Ad.Replace("&", "&&");
                        o.SetValue("MUIVerb", ad.StartsWith("@") ? " " + ad : ad); // "@" ile başlayan yazı kaynak adresi sayılır
                        o.SetValue("Icon", l[i].Simge);
                        o.SetValue("Klasor", l[i].Yol);
                        if (i == 0) o.SetValue("SeparatorBefore", "");
                        if (i == adet - 1) o.SetValue("SeparatorAfter", "");
                        using (var c = o.CreateSubKey("command")) c.SetValue("", Komut(l[i].Yol));
                    }
            }
        }

        public static bool ProgramMi(string yol)
        {
            return yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !Directory.Exists(yol);
        }

        public static string VarsayilanAd(string yol)
        {
            if (File.Exists(yol)) return Path.GetFileNameWithoutExtension(yol);
            string ad = Path.GetFileName(yol.TrimEnd('\\'));
            return string.IsNullOrEmpty(ad) ? yol : ad;
        }
    }

    // ================= Sağ tıkta görünenler =================
    // Masaüstünün sağ tık menüsüne programların eklediği girdileri listeler ve gizler. Yalnız HKCU'ya yazar, hiçbir şey silinmez:
    // komut girdisine "LegacyDisable" eklenir, eklenti (shellex) ise Windows'un "Blocked" listesine yazılır. Geri açınca ikisi de kalkar.
    class MenuOgesi
    {
        public string Ad;
        public bool Gizli, Eklenti, Paket;
        public string Ekler; // eklentinin masaüstü menüsüne koyduğu satırlar
        public readonly List<string> Hedefler = new List<string>(); // komutta sınıf anahtarı yolu, eklentide CLSID
    }

    static class SagTik
    {
        const string Siniflar = @"Software\Classes\";
        const string Engelli = @"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked";
        const string Izimiz = "TechnoscopeGizli";
        static readonly string[] Yerler = { @"DesktopBackground\Shell", @"Directory\Background\shell" };
        static readonly string[] EklentiYerleri = { @"DesktopBackground\shellex\ContextMenuHandlers", @"Directory\Background\shellex\ContextMenuHandlers" };

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string kaynak, StringBuilder cikti, int uzunluk, IntPtr ayrilmis);

        static IEnumerable<string> AltAdlar(Microsoft.Win32.RegistryKey kok, string yol)
        {
            try { using (var k = kok.OpenSubKey(yol)) return k == null ? new string[0] : k.GetSubKeyNames(); }
            catch { return new string[0]; }
        }

        static string Deger(Microsoft.Win32.RegistryKey kok, string yol, string ad)
        {
            try { using (var k = kok.OpenSubKey(yol)) return k == null ? null : k.GetValue(ad) as string; }
            catch { return null; }
        }

        static bool Var(Microsoft.Win32.RegistryKey kok, string yol, string ad)
        {
            try { using (var k = kok.OpenSubKey(yol)) return k != null && k.GetValue(ad) != null; }
            catch { return false; }
        }

        public static string Duzelt(string ad)
        {
            if (string.IsNullOrEmpty(ad)) return null;
            if (ad.StartsWith("@"))
            {
                var sb = new StringBuilder(512);
                try { if (SHLoadIndirectString(ad, sb, sb.Capacity, IntPtr.Zero) != 0) return null; } catch { return null; }
                ad = sb.ToString();
            }
            ad = ad.Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&").Trim();
            return ad == "" ? null : ad;
        }

        // Windows'un ve sık görülen programların kayıtta yalnız iç adıyla duran girdileri
        static string Taninan(string anahtar)
        {
            switch (anahtar.ToLowerInvariant())
            {
                case ".spotlightlearnmore": return Dil.T("Spotlight: resim hakkında", "Spotlight: about this picture", "Spotlight: Infos zum Bild");
                case ".spotlightnextimage": return Dil.T("Spotlight: sonraki resim", "Spotlight: next picture", "Spotlight: nächstes Bild");
                case "desktopslideshow": return Dil.T("Sonraki arka plan resmi", "Next desktop background", "Nächstes Hintergrundbild");
                case "editstickers": return Dil.T("Çıkartma ekle / düzenle", "Add or edit stickers", "Sticker hinzufügen / bearbeiten");
                case "sharing": return Dil.T("Erişim ver (paylaşım)", "Give access to (sharing)", "Zugriff gewähren (Freigabe)");
                case "workfolders": return Dil.T("Çalışma Klasörleri", "Work Folders", "Arbeitsordner");
                case "powershell": return Dil.T("PowerShell'i burada aç", "Open PowerShell here", "PowerShell hier öffnen");
                case "cmd": return Dil.T("Komut İstemi'ni burada aç", "Open command window here", "Eingabeaufforderung hier öffnen");
                case "git_gui": return "Git GUI";
                case "git_shell": return "Git Bash";
                default: return null;
            }
        }

        public static List<MenuOgesi> Oku(Microsoft.Win32.RegistryKey lm = null, Microsoft.Win32.RegistryKey cu = null)
        {
            lm = lm ?? Microsoft.Win32.Registry.LocalMachine; cu = cu ?? Microsoft.Win32.Registry.CurrentUser;
            var l = new List<MenuOgesi>();
            Action<string, bool, bool, string> ekle = (ad, gizli, eklenti, hedef) =>
            {
                var o = l.FirstOrDefault(x => x.Eklenti == eklenti && x.Ad == ad);
                if (o == null) l.Add(o = new MenuOgesi { Ad = ad, Eklenti = eklenti });
                if (!o.Hedefler.Contains(hedef)) o.Hedefler.Add(hedef);
                o.Gizli |= gizli;
            };

            foreach (var yer in Yerler)
                foreach (var n in AltAdlar(lm, Siniflar + yer).Union(AltAdlar(cu, Siniflar + yer), StringComparer.OrdinalIgnoreCase))
                {
                    if (n.StartsWith("Technoscope", StringComparison.OrdinalIgnoreCase)) continue; // bizim klasörler kendi sekmesinde
                    string yol = Siniflar + yer + @"\" + n;
                    bool gizli = Var(cu, yol, Izimiz);
                    // Zaten görünmeyenler (başkasının kapattığı ya da yalnız Shift ile çıkan) listelenmez
                    if (!gizli && new[] { "LegacyDisable", "ProgrammaticAccessOnly", "Extended" }.Any(v => Var(cu, yol, v) || Var(lm, yol, v))) continue;
                    var ad = Taninan(n) ?? Duzelt(Deger(cu, yol, "MUIVerb")) ?? Duzelt(Deger(lm, yol, "MUIVerb")) ?? Duzelt(Deger(cu, yol, null)) ?? Duzelt(Deger(lm, yol, null)) ?? n;
                    ekle(ad, gizli, false, yer + @"\" + n);
                }

            foreach (var yer in EklentiYerleri)
                foreach (var n in AltAdlar(lm, Siniflar + yer).Union(AltAdlar(cu, Siniflar + yer), StringComparer.OrdinalIgnoreCase))
                {
                    string yol = Siniflar + yer + @"\" + n;
                    Guid g;
                    if (!Guid.TryParse(Deger(cu, yol, null) ?? Deger(lm, yol, null), out g) && !Guid.TryParse(n, out g)) continue;
                    string clsid = g.ToString("B").ToUpperInvariant();
                    if (Var(lm, Engelli, clsid)) continue;
                    Guid x;
                    var ad = !Guid.TryParse(n, out x) ? n : Duzelt(Deger(cu, Siniflar + @"CLSID\" + clsid, null) ?? Deger(lm, Siniflar + @"CLSID\" + clsid, null)) ?? n;
                    if (ad == "New") ad = Dil.T("Yeni", "New", "Neu");
                    else ad = Taninan(n) ?? ad;
                    ekle(ad, Var(cu, Engelli, clsid), true, clsid);
                }
            // Mağaza tipi paketlerin eklentileri (Windows 11'de "Code ile aç", "Terminalde aç" gibi) shell anahtarlarında görünmez
            foreach (var paket in AltAdlar(cu, Paketler))
                try
                {
                    // Bildirim dosyası WindowsApps'tadır; PackageRootFolder programın kendi klasörü olabilir (VS Code, TeraCopy, WizTree)
                    string dosya = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps", paket), Deger(cu, Paketler + @"\" + paket, "PackageRootFolder") }
                        .Where(x => x != null).Select(x => Path.Combine(x, "AppxManifest.xml")).FirstOrDefault(File.Exists);
                    if (dosya == null) continue;
                    var clsidler = PaketEklentileri(File.ReadAllText(dosya));
                    if (clsidler.Count == 0) continue;
                    var ad = PaketAdi(paket, Deger(cu, Paketler + @"\" + paket, "DisplayName"));
                    foreach (var clsid in clsidler)
                        if (!Var(lm, Engelli, clsid))
                        {
                            ekle(ad, Var(cu, Engelli, clsid), true, clsid);
                            l.First(o => o.Hedefler.Contains(clsid)).Paket = true;
                        }
                }
                catch { } // okunamayan paket listelenmez
            return l.OrderBy(o => o.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        // Menüde göründüğü adla
        public static string PaketAdi(string paket, string gorunen)
        {
            string ic = paket.Split('_')[0];
            if (ic.StartsWith("Microsoft.VisualStudioCode", StringComparison.OrdinalIgnoreCase)) return Dil.T("Code ile Aç", "Open with Code", "Mit Code öffnen");
            if (ic.StartsWith("Microsoft.WindowsTerminal", StringComparison.OrdinalIgnoreCase)) return Dil.T("Terminalde Aç", "Open in Terminal", "In Terminal öffnen");
            if (ic.StartsWith("AntibodySoftware.WizTree", StringComparison.OrdinalIgnoreCase)) return "WizTree";
            if (ic.StartsWith("TeraCopy", StringComparison.OrdinalIgnoreCase)) return "TeraCopy";
            var ad = Duzelt(gorunen);
            return ad == null || ad.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase) ? ic.Substring(ic.LastIndexOf('.') + 1) : ad;
        }

        const string Paketler = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

        // Paketin bildiriminde masaüstü / klasör boşluğuna eklenen komutların CLSID'leri
        public static List<string> PaketEklentileri(string xml)
        {
            var l = new List<string>();
            if (xml.IndexOf("FileExplorerContextMenus", StringComparison.OrdinalIgnoreCase) < 0) return l;
            var d = new XmlDocument { XmlResolver = null };
            d.LoadXml(xml);
            foreach (XmlElement tur in d.SelectNodes("//*[local-name()='ItemType']"))
            {
                string t = tur.GetAttribute("Type");
                bool zemin = t.Equals(@"Directory\Background", StringComparison.OrdinalIgnoreCase) || t.Equals("DesktopBackground", StringComparison.OrdinalIgnoreCase);
                if (!zemin) continue;
                foreach (XmlElement v in tur.SelectNodes("*[local-name()='Verb']"))
                {
                    Guid g;
                    if (!Guid.TryParse(v.GetAttribute("Clsid"), out g)) continue;
                    string c = g.ToString("B").ToUpperInvariant();
                    if (!l.Contains(c)) l.Add(c);
                }
            }
            return l;
        }

        public static void Gizle(MenuOgesi o, bool gizle, Microsoft.Win32.RegistryKey cu = null)
        {
            cu = cu ?? Microsoft.Win32.Registry.CurrentUser;
            foreach (var h in o.Hedefler)
            {
                if (o.Eklenti)
                {
                    using (var k = cu.CreateSubKey(Engelli))
                        if (gizle) k.SetValue(h, "Technoscope Windows Kokpit"); else k.DeleteValue(h, false);
                    continue;
                }
                string yol = Siniflar + h;
                if (gizle)
                {
                    bool yeni; using (var e = cu.OpenSubKey(yol)) yeni = e == null;
                    using (var k = cu.CreateSubKey(yol)) { k.SetValue(Izimiz, yeni ? "yeni" : "var"); k.SetValue("LegacyDisable", ""); }
                    continue;
                }
                bool bizim;
                using (var k = cu.OpenSubKey(yol, true))
                {
                    if (k == null) continue;
                    bizim = (k.GetValue(Izimiz) as string) == "yeni" && k.SubKeyCount == 0;
                    k.DeleteValue("LegacyDisable", false); k.DeleteValue(Izimiz, false);
                }
                if (bizim) cu.DeleteSubKey(yol, false); // anahtarı biz açmıştık
            }
        }
    }

    // ================= "Yeni" alt menüsü =================
    // Sağ tık > Yeni listesindeki her tür, kayıt defterinde ".uzantı\ShellNew" anahtarıdır. Gizlemek için anahtarın adı değiştirilir,
    // geri açınca eski adına döner; içindeki hiçbir şey kaybolmaz. Bilgisayar geneli kayıtlar (HKLM) yönetici izni ister.
    class YeniOgesi { public string Ad, Yol; public bool Gizli, Yonetici, Bizim; } // Yol: ".txt" ya da ".docx\Word.Document.12"

    static class YeniMenu
    {
        const string Siniflar = @"Software\Classes\";
        public const string Acik = "ShellNew", Kapali = "ShellNew_TechnoscopeGizli";
        static readonly string[] Turler = { "NullFile", "FileName", "Data", "Command", "Directory", "Handler", "ItemName" };
        public static bool GecerliYol(string yol) { return yol != null && Regex.IsMatch(yol, @"^\.[^\\""]+(\\[^\\""]+)?$"); }

        // Explorer "Yeni" menüsünü bu listeden kurar; listede olmayan türün ShellNew kaydı olsa da menüde satırı çıkmaz
        public static string[] Onbellek()
        {
            try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Discardable\PostSetup\ShellNew")) return k == null ? null : k.GetValue("Classes") as string[]; }
            catch { return null; }
        }

        // Gizlediklerimiz ve az önce geri açtıklarımız (Windows listesini sonradan yeniler) her zaman kalır
        public static List<YeniOgesi> Suz(List<YeniOgesi> l, string[] onbellek, ICollection<string> acilan)
        {
            if (onbellek == null || onbellek.Length == 0) return l;
            return l.Where(o => o.Gizli || acilan.Contains(o.Yol) || onbellek.Contains(o.Yol.Split('\\')[0], StringComparer.OrdinalIgnoreCase)).ToList();
        }

        public static List<YeniOgesi> Oku(Microsoft.Win32.RegistryKey lm = null, Microsoft.Win32.RegistryKey cu = null)
        {
            lm = lm ?? Microsoft.Win32.Registry.LocalMachine; cu = cu ?? Microsoft.Win32.Registry.CurrentUser;
            var l = new Dictionary<string, YeniOgesi>(StringComparer.OrdinalIgnoreCase);
            foreach (var kok in new[] { cu, lm })
                using (var c = kok.OpenSubKey(Siniflar.TrimEnd('\\')))
                {
                    if (c == null) continue;
                    foreach (var uz in c.GetSubKeyNames())
                    {
                        if (!uz.StartsWith(".")) continue;
                        try
                        {
                            using (var u = c.OpenSubKey(uz))
                            {
                                if (u == null) continue;
                                foreach (var alt in u.GetSubKeyNames())
                                {
                                    if (alt == Acik || alt == Kapali) { Ekle(l, u, alt, uz, uz, kok == lm, cu, lm); continue; }
                                    using (var p = u.OpenSubKey(alt))
                                        if (p != null)
                                            foreach (var n in p.GetSubKeyNames())
                                                if (n == Acik || n == Kapali) Ekle(l, p, n, uz + "\\" + alt, uz, kok == lm, cu, lm);
                                }
                            }
                        }
                        catch { } // okunamayan anahtar listelenmez
                    }
                }
            return l.Values.GroupBy(o => o.Ad + "|" + o.Yol.Split('\\')[0], StringComparer.OrdinalIgnoreCase).Select(g => g.First())
                    .OrderBy(o => o.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static void Ekle(Dictionary<string, YeniOgesi> l, Microsoft.Win32.RegistryKey ust, string ad, string yol, string uz, bool makine, Microsoft.Win32.RegistryKey cu, Microsoft.Win32.RegistryKey lm)
        {
            using (var k = ust.OpenSubKey(ad))
            {
                if (k == null || !k.GetValueNames().Any(v => Turler.Contains(v, StringComparer.OrdinalIgnoreCase))) return;
                YeniOgesi o;
                if (!l.TryGetValue(yol, out o))
                    l[yol] = o = new YeniOgesi { Yol = yol, Gizli = true, Ad = SagTik.Duzelt(k.GetValue("MenuText") as string) ?? TurAdi(yol, uz, cu, lm) };
                if (ad == Acik) o.Gizli = false; // herhangi bir yerde açıksa menüde görünür
                o.Yonetici |= makine;
                o.Bizim |= !makine && k.GetValue(Izimiz) != null;
            }
        }

        static string TurAdi(string yol, string uz, Microsoft.Win32.RegistryKey cu, Microsoft.Win32.RegistryKey lm)
        {
            Func<string, string, string> oku = (y, v) =>
            {
                foreach (var kok in new[] { cu, lm })
                    using (var k = kok.OpenSubKey(Siniflar + y)) { var d = k == null ? null : k.GetValue(v) as string; if (!string.IsNullOrEmpty(d)) return d; }
                return null;
            };
            string progid = yol.Contains("\\") ? yol.Substring(yol.IndexOf('\\') + 1) : oku(uz, null);
            string ad = progid == null ? null : SagTik.Duzelt(oku(progid, "FriendlyTypeName")) ?? SagTik.Duzelt(oku(progid, null));
            return ad ?? uz;
        }

        const string Izimiz = "TechnoscopeEklendi";

        // ".md", "md" -> ".md"; kabul edilmeyen uzantıda null
        public static string Uzanti(string yazi)
        {
            string u = "." + (yazi ?? "").Trim().TrimStart('*').TrimStart('.').ToLowerInvariant();
            return Regex.IsMatch(u, @"^\.[a-z0-9_\-]{1,16}$") && u != ".lnk" ? u : null;
        }

        // Kullanıcının kendi türünü "Yeni" listesine ekler (yalnız HKCU). Şablon varsa yeni dosya onun kopyası olur, yoksa boştur.
        public static void TurEkle(string uz, string ad, string sablon, Microsoft.Win32.RegistryKey cu, Microsoft.Win32.RegistryKey lm, string depo)
        {
            string mevcut = null;
            foreach (var kok in new[] { cu, lm })
                using (var k = kok.OpenSubKey(Siniflar + uz)) { var d = k == null ? null : k.GetValue(null) as string; if (!string.IsNullOrEmpty(d)) { mevcut = d; break; } }
            // Windows satırı ancak türün bir sınıf adı varsa gösterir; yoksa biz veririz. Var olan ilişkilendirmeye dokunulmaz.
            bool sinifBizim = mevcut == null;
            if (sinifBizim)
            {
                using (var k = cu.CreateSubKey(Siniflar + uz)) k.SetValue(null, "Kokpit" + uz);
                using (var k = cu.CreateSubKey(Siniflar + "Kokpit" + uz)) k.SetValue(null, ad);
            }
            string kopya = null;
            if (!string.IsNullOrEmpty(sablon))
            {
                Directory.CreateDirectory(depo);
                kopya = Path.Combine(depo, "sablon" + uz);
                File.Copy(sablon, kopya, true);
            }
            using (var u = cu.CreateSubKey(Siniflar + uz))
            {
                u.DeleteSubKeyTree(Kapali, false);
                using (var k = u.CreateSubKey(Acik))
                {
                    k.DeleteValue("NullFile", false); k.DeleteValue("FileName", false);
                    if (kopya == null) k.SetValue("NullFile", ""); else k.SetValue("FileName", kopya);
                    k.SetValue(Izimiz, sinifBizim ? "sinif" : "var");
                }
            }
        }

        public static void TurSil(string uz, Microsoft.Win32.RegistryKey cu)
        {
            if (!GecerliYol(uz)) return;
            bool sinifBizim = false, bos = false;
            using (var u = cu.OpenSubKey(Siniflar + uz, true))
            {
                if (u == null) return;
                foreach (var ad in new[] { Acik, Kapali })
                {
                    bool sil = false;
                    using (var k = u.OpenSubKey(ad))
                        if (k != null && k.GetValue(Izimiz) != null) { sil = true; sinifBizim |= (k.GetValue(Izimiz) as string) == "sinif"; }
                    if (sil) u.DeleteSubKeyTree(ad, false);
                }
                if (sinifBizim && (u.GetValue(null) as string) == "Kokpit" + uz) u.DeleteValue("", false);
                bos = u.SubKeyCount == 0 && u.ValueCount == 0;
            }
            if (sinifBizim) cu.DeleteSubKeyTree(Siniflar + "Kokpit" + uz, false);
            if (bos) cu.DeleteSubKey(Siniflar + uz, false);
        }

        // "Yeni" menüsündeki yazı, türün sınıf adıdır (ShellNew\MenuText düz yazıyı yok sayar).
        // Kendi adınız yalnız HKCU'ya "FriendlyTypeName" olarak yazılır; boş ad verilince eski hali döner.
        const string EskiAd = "TechnoscopeEskiAd";
        public static bool AdVer(string yol, string ad, Microsoft.Win32.RegistryKey cu, Microsoft.Win32.RegistryKey lm)
        {
            if (!GecerliYol(yol)) return false;
            string sinif = yol.Contains("\\") ? yol.Substring(yol.IndexOf('\\') + 1) : null;
            foreach (var kok in new[] { cu, lm })
                if (sinif == null) using (var k = kok.OpenSubKey(Siniflar + yol)) { var d = k == null ? null : k.GetValue(null) as string; if (!string.IsNullOrEmpty(d)) sinif = d; }
            if (sinif == null) return false;
            ad = (ad ?? "").Trim();
            bool anahtarVar; using (var k = cu.OpenSubKey(Siniflar + sinif)) anahtarVar = k != null;
            if (ad != "")
            {
                using (var k = cu.CreateSubKey(Siniflar + sinif))
                {
                    if (k.GetValue(EskiAd) == null) k.SetValue(EskiAd, (anahtarVar ? "var|" : "yeni|") + (k.GetValue("FriendlyTypeName") as string));
                    k.SetValue("FriendlyTypeName", ad);
                }
                return true;
            }
            bool bizim = false;
            using (var k = cu.OpenSubKey(Siniflar + sinif, true))
            {
                var eski = k == null ? null : k.GetValue(EskiAd) as string;
                if (eski == null) return false;
                string onceki = eski.Substring(eski.IndexOf('|') + 1);
                if (onceki == "") k.DeleteValue("FriendlyTypeName", false); else k.SetValue("FriendlyTypeName", onceki);
                k.DeleteValue(EskiAd, false);
                bizim = eski.StartsWith("yeni|") && k.ValueCount == 0 && k.SubKeyCount == 0;
            }
            if (bizim) cu.DeleteSubKey(Siniflar + sinif, false);
            return true;
        }

        // Bir kökteki ShellNew anahtarını gizli adına taşır ya da geri getirir
        public static void Tasi(Microsoft.Win32.RegistryKey kok, string yol, bool gizle)
        {
            if (!GecerliYol(yol)) return;
            string eski = gizle ? Acik : Kapali, yeni = gizle ? Kapali : Acik;
            bool var_;
            using (var u = kok.OpenSubKey(Siniflar + yol + "\\" + eski)) var_ = u != null;
            if (!var_) return;
            using (var u = kok.OpenSubKey(Siniflar + yol, true))
            {
                u.DeleteSubKeyTree(yeni, false);
                using (var a = u.OpenSubKey(eski))
                using (var b = u.CreateSubKey(yeni)) Kopyala(a, b);
                u.DeleteSubKeyTree(eski, false);
            }
        }

        static void Kopyala(Microsoft.Win32.RegistryKey a, Microsoft.Win32.RegistryKey b)
        {
            foreach (var v in a.GetValueNames()) b.SetValue(v, a.GetValue(v, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames), a.GetValueKind(v));
            foreach (var n in a.GetSubKeyNames()) using (var x = a.OpenSubKey(n)) using (var y = b.CreateSubKey(n)) Kopyala(x, y);
        }

        // Yönetici izniyle açılan kip:  --yeni gizle|goster <yol>
        public static int Calistir(string[] a)
        {
            if (a.Length < 3 || !GecerliYol(a[2])) return 2;
            try { bool gizle = a[1] == "gizle"; Tasi(Microsoft.Win32.Registry.LocalMachine, a[2], gizle); Tasi(Microsoft.Win32.Registry.CurrentUser, a[2], gizle); return 0; }
            catch { return 1; }
        }
    }

    // ================= Gerçek masaüstü menüsü =================
    // Explorer'ın masaüstünde boş yere sağ tıklayınca kurduğu menüyü Windows'tan ister (hiçbir komutu çalıştırmaz).
    // Üçüncü parti eklentiler programı düşürmesin ve engel listesi taze okunsun diye ayrı süreçte çalışır:  --menu dosya
    class MenuSatiri { public string Yazi, Fiil; }
    class MenuSonucu
    {
        public readonly List<MenuSatiri> Menu = new List<MenuSatiri>();
        // eklenti CLSID -> masaüstüne eklediği satırlar ("" = hiçbir şey eklemiyor); denenemeyen eklenti burada yoktur
        public readonly Dictionary<string, string> Eklentiler = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    static class GercekMenu
    {
        [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellFolder
        {
            void ParseDisplayName(); void EnumObjects(); void BindToObject(); void BindToStorage(); void CompareIDs();
            [PreserveSig] int CreateViewObject(IntPtr sahip, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }

        [ComImport, Guid("000214E4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IContextMenu
        {
            [PreserveSig] int QueryContextMenu(IntPtr menu, uint sira, uint ilk, uint son, uint bayrak);
            [PreserveSig] int InvokeCommand(IntPtr bilgi);
            [PreserveSig] int GetCommandString(UIntPtr kimlik, uint bayrak, IntPtr ayrilmis, IntPtr ad, uint uzunluk);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MENUITEMINFO
        {
            public uint cbSize, fMask, fType, fState, wID;
            public IntPtr hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData, dwTypeData;
            public uint cch;
            public IntPtr hbmpItem;
        }

        [DllImport("shell32.dll")] static extern int SHGetDesktopFolder(out IShellFolder f);
        [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr m);
        [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr m);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMenuItemInfo(IntPtr m, uint sira, bool siraIle, ref MENUITEMINFO b);

        [ComImport, Guid("000214E8-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellExtInit
        {
            [PreserveSig] int Initialize(IntPtr klasor, IntPtr veri, IntPtr sinifAnahtari);
        }

        [DllImport("shell32.dll")] static extern int SHGetSpecialFolderLocation(IntPtr sahip, int csidl, out IntPtr pidl);

        // Menüdeki satırları okur (çizgiler atlanır)
        static List<MenuSatiri> Satirlar(IContextMenu cm, IntPtr m)
        {
            var l = new List<MenuSatiri>();
            var tampon = Marshal.AllocHGlobal(2048);
            try
            {
                for (int i = 0, n = GetMenuItemCount(m); i < n; i++)
                {
                    var b = new MENUITEMINFO { cbSize = (uint)Marshal.SizeOf(typeof(MENUITEMINFO)), fMask = 0x2 | 0x4 | 0x40 | 0x100 };
                    b.dwTypeData = tampon; b.cch = 1024;
                    Marshal.WriteInt16(tampon, 0);
                    if (!GetMenuItemInfo(m, (uint)i, true, ref b) || (b.fType & 0x800) != 0) continue;
                    var s = new MenuSatiri { Yazi = SagTik.Duzelt((Marshal.PtrToStringUni(tampon) ?? "").Split('\t')[0]) ?? "" };
                    if (b.wID >= 1 && b.wID <= 0x7FFF)
                    {
                        Marshal.WriteInt16(tampon, 0);
                        try { if (cm.GetCommandString((UIntPtr)(b.wID - 1), 4 /* GCS_VERBW */, IntPtr.Zero, tampon, 512) >= 0) s.Fiil = Marshal.PtrToStringUni(tampon); } catch { }
                    }
                    l.Add(s);
                }
            }
            finally { Marshal.FreeHGlobal(tampon); }
            return l;
        }

        static List<MenuSatiri> TumMenu(IntPtr pencere)
        {
            IShellFolder masaustu;
            Marshal.ThrowExceptionForHR(SHGetDesktopFolder(out masaustu));
            var iid = typeof(IContextMenu).GUID; object o;
            Marshal.ThrowExceptionForHR(masaustu.CreateViewObject(pencere, ref iid, out o));
            var cm = (IContextMenu)o;
            IntPtr m = CreatePopupMenu();
            try { Marshal.ThrowExceptionForHR(Math.Min(0, cm.QueryContextMenu(m, 0, 1, 0x7FFF, 0))); return Satirlar(cm, m); }
            finally { DestroyMenu(m); }
        }

        // Tek bir eklentiyi masaüstü boşluğu için çalıştırıp menüye ne eklediğine bakar; denenemezse null
        static string Yokla(string clsid)
        {
            IntPtr pidl = IntPtr.Zero, m = IntPtr.Zero;
            try
            {
                var o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(clsid), true));
                var ilk = o as IShellExtInit; var cm = o as IContextMenu;
                if (ilk == null || cm == null) return null;
                SHGetSpecialFolderLocation(IntPtr.Zero, 0, out pidl);
                using (var k = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"Directory\Background"))
                    if (ilk.Initialize(pidl, IntPtr.Zero, k == null ? IntPtr.Zero : k.Handle.DangerousGetHandle()) < 0) return "";
                m = CreatePopupMenu();
                if (cm.QueryContextMenu(m, 0, 1, 0x7FFF, 0) < 0) return "";
                return string.Join(", ", Satirlar(cm, m).Select(x => x.Yazi).Where(x => x != ""));
            }
            catch { return null; }
            finally { if (m != IntPtr.Zero) DestroyMenu(m); if (pidl != IntPtr.Zero) Marshal.FreeCoTaskMem(pidl); }
        }

        // Alt süreç:  --menu dosya {clsid}...
        public static int Yaz(string dosya, IEnumerable<string> clsidler)
        {
            using (var pencere = new Form())
            {
                Action<string> yaz = x => File.AppendAllText(dosya, x.Replace("\r", " ").Replace("\n", " ") + "\n", Encoding.UTF8);
                File.WriteAllText(dosya, "");
                try { foreach (var s in TumMenu(pencere.Handle)) yaz("M\t" + s.Yazi.Replace("\t", " ") + "\t" + s.Fiil); } catch { }
                foreach (var c in clsidler)
                {
                    var ek = Yokla(c);
                    if (ek != null) yaz("E\t" + c + "\t" + ek.Replace("\t", " "));
                }
            }
            return 0;
        }

        static MenuSonucu son;
        public static void Unut() { son = null; }

        // Sonuç alınamazsa null: o zaman liste süzülmeden gösterilir
        public static MenuSonucu Al(IEnumerable<MenuOgesi> ogeler)
        {
            if (son != null) return son;
            string dosya = Path.Combine(Path.GetTempPath(), "WindowsKokpit_menu_" + Process.GetCurrentProcess().Id + ".txt");
            try
            {
                var clsidler = ogeler.Where(o => o.Eklenti && !o.Paket).SelectMany(o => o.Hedefler).Distinct().ToList();
                using (var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--menu \"" + dosya + "\" " + string.Join(" ", clsidler)) { UseShellExecute = false }))
                    if (!p.WaitForExit(10000)) { try { p.Kill(); p.WaitForExit(2000); } catch { } } // takılan eklenti: o ana kadarki yazılanlar geçerli
                var r = new MenuSonucu();
                foreach (var satir in File.ReadAllLines(dosya, Encoding.UTF8))
                {
                    var a = satir.Split('\t');
                    if (a.Length < 3) continue;
                    if (a[0] == "M") r.Menu.Add(new MenuSatiri { Yazi = a[1], Fiil = a[2] });
                    else if (a[0] == "E") r.Eklentiler[a[1]] = a[2];
                }
                return son = r.Menu.Count > 0 ? r : null;
            }
            catch { return null; }
            finally { try { File.Delete(dosya); } catch { } }
        }

        // Masaüstünde satırı olmayan girdileri listeden çıkarır. Bizim gizlediklerimiz her zaman kalır (geri açılabilsin).
        public static List<MenuOgesi> Suz(List<MenuOgesi> ogeler, MenuSonucu r)
        {
            if (r == null) return ogeler;
            Func<string, bool> menude = fiil => r.Menu.Any(s => string.Equals(s.Fiil, fiil, StringComparison.OrdinalIgnoreCase));
            var l = new List<MenuOgesi>();
            foreach (var o in ogeler)
            {
                if (o.Eklenti) o.Ekler = string.Join(", ", o.Hedefler.Where(r.Eklentiler.ContainsKey).Select(h => r.Eklentiler[h]).Where(x => x != ""));
                bool kalsin = o.Gizli || o.Paket || (o.Eklenti
                    ? o.Hedefler.Contains("{D969A300-E7FF-11D0-A93B-00A0C90F2719}") || o.Ekler != "" || o.Hedefler.Any(h => !r.Eklentiler.ContainsKey(h) || menude(h))
                    : o.Hedefler.Any(h => menude(h.Substring(h.LastIndexOf('\\') + 1))) || r.Menu.Any(s => string.Equals(s.Yazi, o.Ad, StringComparison.CurrentCultureIgnoreCase)));
                if (o.Hedefler.Contains("{D969A300-E7FF-11D0-A93B-00A0C90F2719}")) o.Ekler = ""; // "Yeni"nin adı zaten belli
                if (kalsin) l.Add(o);
            }
            return l;
        }
    }

    // ================= Sağ tık ön izlemesi =================
    // Masaüstünde sağ tıklayınca çıkacak menünün çizimi. Windows'un kendi satırları sabittir; araya eklenenler ve
    // gizlenmemiş girdiler konur. Bazı program eklentileri yalnız belli durumda göründüğü için yaklaşık bir görüntüdür.
    class Onizleme : Control
    {
        public class Satir { public string Ad; public Bitmap Simge; public bool Ok, Soluk, Cizgi; }
        public const int Genislik = 320, SatirYuk = 24, CizgiYuk = 9;
        public readonly List<Satir> Satirlar;

        // Yalnız belli durumda çıkan ya da menüde satırı olmayan girdiler
        static readonly string[] Gorunmeyen = { "desktopslideshow", ".spotlightlearnmore", ".spotlightnextimage", "editstickers", "sharing", "workfolders", "drivefs", "nvappdesktopcontext", "nvcpldesktopcontext" };

        public static List<Satir> Olustur(List<Klasor> klasorler, List<MenuOgesi> ogeler)
        {
            var l = new List<Satir>();
            Action<string, bool> ek = (ad, ok) => l.Add(new Satir { Ad = ad, Ok = ok });
            Action cizgi = () => { if (l.Count > 0 && !l[l.Count - 1].Cizgi) l.Add(new Satir { Cizgi = true }); };
            ek(Dil.T("Görünüm", "View", "Ansicht"), true);
            ek(Dil.T("Sıralama ölçütü", "Sort by", "Sortieren nach"), true);
            ek(Dil.T("Yenile", "Refresh", "Aktualisieren"), false);
            cizgi();
            l.Add(new Satir { Ad = Dil.T("Yapıştır", "Paste", "Einfügen"), Soluk = true });
            cizgi();
            foreach (var k in klasorler) l.Add(new Satir { Ad = k.Ad, Simge = Simgeler.Resim(k.Simge) });
            cizgi();
            Func<MenuOgesi, string, bool> mi = (o, anahtar) => o.Hedefler.Any(h => h.EndsWith("\\" + anahtar, StringComparison.OrdinalIgnoreCase));
            var alt = new List<MenuOgesi>(); MenuOgesi yeni = null;
            foreach (var o in ogeler.Where(x => !x.Gizli))
            {
                if (mi(o, "Display") || mi(o, "Personalize")) alt.Add(o);
                else if (o.Hedefler.Contains("{D969A300-E7FF-11D0-A93B-00A0C90F2719}")) yeni = o;
                else if (!Gorunmeyen.Any(g => mi(o, g) || o.Ad.Replace(" ", "").StartsWith(g, StringComparison.OrdinalIgnoreCase)) &&
                         !new[] { "{0BF754AA-C967-445C-AB3D-D8FDA9BAE7EF}", "{F81E9010-6EA4-11CE-A7FF-00AA003CA9F6}", "{E61BF828-5E63-4287-BEF1-60B1A4FDE0E3}", "{EE15C2BD-CECB-49F8-A113-CA1BFC528F5B}" }.Any(o.Hedefler.Contains))
                    ek(o.Ad, false);
            }
            cizgi();
            if (yeni != null) ek(yeni.Ad, true);
            cizgi();
            foreach (var o in alt.OrderBy(x => mi(x, "Personalize")))
                ek(mi(o, "Display") ? Dil.T("Görüntü ayarları", "Display settings", "Anzeigeeinstellungen") : Dil.T("Kişiselleştir", "Personalize", "Anpassen"), false);
            while (l.Count > 0 && l[l.Count - 1].Cizgi) l.RemoveAt(l.Count - 1);
            return l;
        }

        public Onizleme(List<Satir> satirlar)
        {
            Satirlar = satirlar;
            Tag = "sabit";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(Genislik, Yukseklik(satirlar));
            AccessibleName = Dil.T("Sağ tık menüsü ön izlemesi", "Right-click menu preview", "Vorschau des Rechtsklick-Menüs");
        }

        static int Yukseklik(List<Satir> l) { return 12 + l.Sum(x => x.Cizgi ? CizgiYuk : SatirYuk); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; float k = Width / (float)Genislik;
            Func<float, int> o = x => (int)Math.Round(x * k);
            var zemin = Tema.Koyu ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
            var metin = Tema.Koyu ? Color.White : Color.FromArgb(25, 25, 25);
            var soluk = Color.FromArgb(130, 130, 130);
            var cizgi = Tema.Koyu ? Color.FromArgb(75, 75, 75) : Color.FromArgb(220, 220, 220);
            g.Clear(zemin);
            using (var p = new Pen(cizgi)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            int y = o(6);
            using (var f = new Font("Segoe UI", 9f))
                foreach (var s in Satirlar)
                {
                    if (s.Cizgi) { using (var p = new Pen(cizgi)) g.DrawLine(p, o(10), y + o(4), Width - o(10), y + o(4)); y += o(CizgiYuk); continue; }
                    if (s.Simge != null) g.DrawImage(s.Simge, o(12), y + o(4), o(16), o(16));
                    TextRenderer.DrawText(g, s.Ad, f, new Rectangle(o(38), y, Width - o(62), o(SatirYuk)), s.Soluk ? soluk : metin, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    if (s.Ok) TextRenderer.DrawText(g, "›", f, new Rectangle(Width - o(26), y, o(18), o(SatirYuk)), soluk, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                    y += o(SatirYuk);
                }
        }
    }

    // ================= Klasör simgeleri =================
    static class Simgeler
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int PickIconDlg(IntPtr sahip, StringBuilder yol, int uzunluk, ref int sira);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint ExtractIconEx(string dosya, int sira, IntPtr[] buyuk, IntPtr[] kucuk, uint adet);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        public static string Depo { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "Ikonlar"); } }

        // "dosya,sıra" yazısını ayırır; sıra yoksa 0
        public static void Ayir(string simge, out string dosya, out int sira)
        {
            int v = simge.LastIndexOf(',');
            sira = 0;
            if (v > 0 && int.TryParse(simge.Substring(v + 1), out sira)) dosya = simge.Substring(0, v); else dosya = simge;
            dosya = Environment.ExpandEnvironmentVariables(dosya.Trim('"'));
        }

        // Windows'un kendi simge seçme penceresi; vazgeçilirse null
        public static string WindowsPenceresi(IntPtr sahip, string dosya = null)
        {
            var yol = new StringBuilder(dosya ?? Path.Combine(Environment.SystemDirectory, "imageres.dll"), 1024);
            int sira = 0;
            if (PickIconDlg(sahip, yol, yol.Capacity, ref sira) == 0) return null;
            return Environment.ExpandEnvironmentVariables(yol.ToString()) + "," + sira;
        }

        // Seçilen dosyayı menüde kullanılacak simgeye çevirir. Resim ve ico dosyaları AppData'ya kopyalanır:
        // asıl dosya taşınsa ya da silinse de menüdeki simge kalır.
        public static string Dosyadan(string dosya, string depo)
        {
            string uz = Path.GetExtension(dosya).ToLowerInvariant();
            if (uz == ".exe") return dosya + ",0";
            byte[] veri;
            if (uz == ".ico") veri = File.ReadAllBytes(dosya);
            else using (var resim = Image.FromFile(dosya)) veri = IcoYap(resim);
            return Kaydet(veri, depo);
        }

        static readonly int[] Boylar = { 16, 20, 24, 32, 40, 48, 64, 256 };

        // Eklenen şeyin kendi simgesi: programda exe'ninki, dosyada Windows'un o dosya için gösterdiği, klasörde klasör işareti
        public static string Varsayilan(string yol, string depo)
        {
            if (!File.Exists(yol)) return KlasorMenu.VarsayilanSimge;
            if (KlasorMenu.ProgramMi(yol) || yol.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)) return yol + ",0";
            try
            {
                using (var i = Icon.ExtractAssociatedIcon(yol))
                using (var b = i.ToBitmap()) return Kaydet(IcoYap(b), depo);
            }
            catch { return KlasorMenu.VarsayilanSimge; }
        }

        // Ad içeriğe göre: aynı resim tek dosya olur, değişen resimde Windows'un simge önbelleği eskisini göstermez
        static string Kaydet(byte[] veri, string depo)
        {
            Directory.CreateDirectory(depo);
            string ad;
            using (var md5 = System.Security.Cryptography.MD5.Create()) ad = BitConverter.ToString(md5.ComputeHash(veri)).Replace("-", "").Substring(0, 16) + ".ico";
            string hedef = Path.Combine(depo, ad);
            if (!File.Exists(hedef)) File.WriteAllBytes(hedef, veri);
            return hedef + ",0";
        }

        // Resmi oranını koruyarak kare bir .ico dosyasına çevirir (içinde PNG)
        public static byte[] IcoYap(Image resim)
        {
            var parcalar = Boylar.Select(b =>
            {
                using (var bmp = Ciz(resim, b))
                using (var m = new MemoryStream()) { bmp.Save(m, ImageFormat.Png); return m.ToArray(); }
            }).ToList();
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)Boylar.Length);
                int konum = 6 + 16 * Boylar.Length;
                for (int i = 0; i < Boylar.Length; i++)
                {
                    byte b = (byte)(Boylar[i] == 256 ? 0 : Boylar[i]);
                    w.Write(b); w.Write(b); w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                    w.Write(parcalar[i].Length); w.Write(konum);
                    konum += parcalar[i].Length;
                }
                foreach (var p in parcalar) w.Write(p);
                w.Flush();
                return ms.ToArray();
            }
        }

        static Bitmap Ciz(Image resim, int boy)
        {
            var b = new Bitmap(boy, boy, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                float k = Math.Min(boy / (float)resim.Width, boy / (float)resim.Height);
                float gen = resim.Width * k, yuk = resim.Height * k;
                g.DrawImage(resim, (boy - gen) / 2, (boy - yuk) / 2, gen, yuk);
            }
            return b;
        }

        // Kartta göstermek için; okunamazsa null (kart klasör işaretini çizer)
        public static Bitmap Resim(string simge)
        {
            try
            {
                string dosya; int sira; Ayir(simge, out dosya, out sira);
                var buyuk = new IntPtr[1];
                if (ExtractIconEx(dosya, sira, buyuk, null, 1) == 0 || buyuk[0] == IntPtr.Zero) return null;
                try { using (var i = Icon.FromHandle(buyuk[0])) return i.ToBitmap(); }
                finally { DestroyIcon(buyuk[0]); }
            }
            catch { return null; }
        }
    }

    // ================= Masaüstü kısayolu =================
    static class Kisayol
    {
        public static string Yol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Ad + ".lnk"); } }
        public const string Ad = "Kokpit"; // pencere ve masaüstü kısayolunun kısa adı
        // Önceki sürümlerin kısayol adları
        static IEnumerable<string> EskiYollar { get { return new[] { "Windows Kokpit.lnk", "Technoscope Windows Toolbox.lnk", "Technoscope Win Toolbox.lnk", "Windows Toolbox.lnk" }.Select(a => Path.Combine(Path.GetDirectoryName(Yol), a)); } }

        static object Ac(string lnk, out Type tur)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell", true);
            var k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, Activator.CreateInstance(t), new object[] { lnk });
            tur = k.GetType();
            return k;
        }

        public static void Olustur(string exe, string lnk)
        {
            Type t; var k = Ac(lnk, out t);
            t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { exe });
            t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { Path.GetDirectoryName(exe) });
            t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { exe + ",0" });
            t.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
        }

        public static string Hedef(string lnk)
        {
            Type t; var k = Ac(lnk, out t);
            return (string)t.InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null);
        }

        // Güncellemeden sonra exe'nin adı değişir: kısayol eskisini gösteriyorsa yenisine çevir
        public static void Tasi(string eski, string yeni)
        {
            try { if (File.Exists(Yol) && string.Equals(Hedef(Yol), eski, StringComparison.OrdinalIgnoreCase)) Olustur(yeni, Yol); }
            catch { }
            KisaAdaCevir(eski, yeni);
        }

        // Eski adlı kısayolumuz varsa yeni adlısıyla değiştirir
        public static void KisaAdaCevir(params string[] exeler)
        {
            foreach (var eski in EskiYollar)
                try
                {
                    if (!File.Exists(eski)) continue;
                    string hedef = Hedef(eski);
                    if (!exeler.Any(x => string.Equals(hedef, x, StringComparison.OrdinalIgnoreCase))) continue;
                    Olustur(exeler[exeler.Length - 1], Yol);
                    File.Delete(eski);
                }
                catch { }
        }

        public static void EskiAdiSil() { foreach (var eski in EskiYollar) try { File.Delete(eski); } catch { } }
    }

    // ================= Onarım penceresi (--onar) =================
    // Program kendini yönetici izniyle bu kipte açar. Yalnız yukarıdaki listede yazılı araçlar çalışır; dışarıdan komut alınmaz.
    static class Onarim
    {
        [DllImport("kernel32.dll")] static extern bool AllocConsole();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFile(string ad, uint erisim, uint paylasim, IntPtr g, uint ac, uint b, IntPtr s);
        [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h, out uint m);
        [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr h, uint m);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool WriteConsole(IntPtr h, string s, int n, out int y, IntPtr r);
        [DllImport("kernel32.dll")] static extern bool FlushConsoleInputBuffer(IntPtr h);
        static IntPtr cikis, giris;

        static void Yaz(string s) { int n; s = s.Replace("\n", "\r\n") + "\r\n"; WriteConsole(cikis, s, s.Length, out n, IntPtr.Zero); }

        // Pencereye tıklayınca işlemin duraklamaması için "hızlı düzenleme" kapatılır
        static void SecimiKapat() { uint m; if (GetConsoleMode(giris, out m)) SetConsoleMode(giris, (m & ~0x40u) | 0x80u); }

        public static string Sonuc(bool hepsiTamam, int kod)
        {
            return hepsiTamam ? Dil.T("BİTTİ. Windows bir hata kodu bildirmedi; sonuç yukarıda yazıyor.", "DONE. Windows reported no error code; see the result above.", "FERTIG. Windows meldet keinen Fehlercode; Ergebnis siehe oben.")
                : string.Format(Dil.T("BİTTİ, ama Windows bir sorun bildirdi (kod {0}). Ayrıntı yukarıda yazıyor.", "DONE, but Windows reported a problem (code {0}). See the details above.", "FERTIG, aber Windows meldet ein Problem (Code {0}). Einzelheiten siehe oben."), kod);
        }

        public static int Baslat(string[] a)
        {
            var arac = a.Length > 1 ? Araclar.Liste.FirstOrDefault(x => x.Id == a[1] && x.Adimlar != null) : null;
            if (arac == null) return 2;
            Dil.K = Math.Max(0, Array.IndexOf(Dil.Kodlar, a.Length > 2 ? a[2] : "tr"));
            AllocConsole();
            cikis = CreateFile("CONOUT$", 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            giris = CreateFile("CONIN$", 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            try { Console.Title = arac.Ad.ToString(); } catch { }
            SecimiKapat();
            Yaz(arac.Ad + "\n" + Dil.T("Yüzde bir süre aynı yerde kalabilir. Bitince burada BİTTİ yazacak; o zamana kadar pencereyi kapatmayın.",
                                       "The percentage may stay still for a while. DONE will appear here at the end; keep the window open until then.",
                                       "Die Prozentanzeige kann zeitweise stehen bleiben. Am Ende steht hier FERTIG; bis dahin das Fenster offen lassen."));
            bool tamam = true; int son = 0;
            for (int i = 0; i < arac.Adimlar.Length; i++)
            {
                var ad = arac.Adimlar[i];
                Yaz("\n" + (arac.Adimlar.Length > 1 ? (i + 1) + "/" + arac.Adimlar.Length + "  " : "") + ad.Ad + "...");
                try
                {
                    using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, ad.Dosya), ad.Arg) { UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory }))
                    {
                        p.WaitForExit();
                        if (p.ExitCode != 0 && p.ExitCode != 3010) { tamam = false; son = p.ExitCode; }
                    }
                }
                catch (Exception ex) { tamam = false; son = ex.HResult; Yaz(ex.Message); }
                SecimiKapat();
            }
            Yaz("\n------------------------------------------------\n" + Sonuc(tamam, son) + "\n" +
                Dil.T("Kapatmak için bir tuşa basın.", "Press any key to close.", "Zum Schließen eine Taste drücken."));
            FlushConsoleInputBuffer(giris);
            try { Console.ReadKey(true); } catch { Thread.Sleep(Timeout.Infinite); }
            return tamam ? 0 : 1;
        }
    }

    // ================= Geçici dosyalar =================
    // Sadece kullanıcının Temp klasörü, sadece son 24 saatte oluşmamış ve değişmemiş dosyalar.
    // Bağlantı (junction/symlink) klasörlerine girilmez, kullanımda olan dosyalar atlanır.
    class TemizlikSonuc { public long Bayt; public int Dosya, Atlanan; }

    static class Temizlik
    {
        public static string Klasor { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp"); } }
        static bool Baglanti(FileSystemInfo f) { return (f.Attributes & FileAttributes.ReparsePoint) != 0; }
        static bool Eski(FileSystemInfo f, DateTime sinir) { return f.LastWriteTimeUtc < sinir && f.CreationTimeUtc < sinir; }

        public static TemizlikSonuc Tara(string kok, bool sil)
        {
            var r = new TemizlikSonuc(); var d = new DirectoryInfo(kok);
            if (d.Exists && !Baglanti(d)) Gez(d, DateTime.UtcNow.AddHours(-24), sil, r);
            return r;
        }

        static void Gez(DirectoryInfo d, DateTime sinir, bool sil, TemizlikSonuc r)
        {
            FileInfo[] dosyalar; DirectoryInfo[] klasorler;
            try { dosyalar = d.GetFiles(); klasorler = d.GetDirectories(); } catch { return; }
            foreach (var f in dosyalar)
            {
                try
                {
                    if (Baglanti(f) || !Eski(f, sinir)) continue;
                    long n = f.Length;
                    if (sil) f.Delete();
                    r.Bayt += n; r.Dosya++;
                }
                catch { r.Atlanan++; }
            }
            foreach (var k in klasorler)
            {
                try
                {
                    if (Baglanti(k)) continue;
                    bool eski = Eski(k, sinir);
                    Gez(k, sinir, sil, r);
                    if (sil && eski && !k.EnumerateFileSystemInfos().Any()) k.Delete();
                }
                catch { }
            }
        }

        public static string Boyut(long b)
        {
            return b >= 1L << 30 ? (b / (double)(1L << 30)).ToString("0.0", Dil.Kultur) + " GB" : (b / (double)(1L << 20)).ToString("0", Dil.Kultur) + " MB";
        }
    }

    // Koyu / açık tema. İlk açılışta Windows'un temasına uyar, sonra seçim hatırlanır.
    static class Tema
    {
        public static bool Koyu;

        public static Color Zemin { get { return Koyu ? Color.FromArgb(28, 30, 34) : Color.FromArgb(244, 247, 251); } }
        public static Color Yuzey { get { return Koyu ? Color.FromArgb(38, 41, 46) : Color.White; } }
        public static Color Giris { get { return Koyu ? Color.FromArgb(22, 24, 28) : Color.White; } }
        public static Color Dugme { get { return Koyu ? Color.FromArgb(54, 58, 66) : SystemColors.Control; } }
        public static Color Kenar { get { return Koyu ? Color.FromArgb(78, 84, 94) : Color.FromArgb(200, 205, 212); } }
        public static Color Metin { get { return Koyu ? Color.FromArgb(228, 232, 238) : Color.FromArgb(40, 50, 65); } }
        public static Color Ikincil { get { return Koyu ? Color.FromArgb(160, 170, 185) : Color.FromArgb(60, 70, 85); } }
        public static Color Yesil { get { return Koyu ? Color.FromArgb(95, 210, 135) : Color.FromArgb(20, 130, 70); } }
        public static Color Kirmizi { get { return Koyu ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 40); } }
        public static Color Turuncu { get { return Koyu ? Color.FromArgb(255, 180, 80) : Color.FromArgb(200, 110, 0); } }
        public static Color Secili { get { return Koyu ? Color.FromArgb(30, 90, 160) : Color.FromArgb(220, 235, 252); } }
        public static Color SeciliMetin { get { return Koyu ? Color.White : Color.FromArgb(10, 70, 150); } }
        public static readonly Color Mavi = Color.FromArgb(30, 144, 255);
        public static readonly Color Baslik = Color.FromArgb(8, 16, 32);
        public static readonly Color IkincilAcik = Color.FromArgb(60, 70, 85);

        // Kayıtlı tema; yoksa Windows'un "uygulama modu"
        public static void Yukle(string dosya)
        {
            Koyu = false;
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    if (v is int) Koyu = (int)v == 0;
                }
            }
            catch { }
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|tema|")) Koyu = s.Substring(10) == "koyu";
            }
            catch { }
        }

        public static string AyarSatiri() { return "AYAR|tema|" + (Koyu ? "koyu" : "acik"); }

        // Başlıktaki ☾ / ☀ düğmesi
        public static Button Dugmesi(Point konum, Action degisti)
        {
            var b = new Button
            {
                Text = Koyu ? "☀" : "☾", Location = konum, Size = new Size(30, 24), Tag = "sabit",
                FlatStyle = FlatStyle.Flat, BackColor = Baslik, ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Symbol", 10f), TabStop = false
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(b, Koyu ? Dil.T("Açık tema", "Light theme", "Helles Design") : Dil.T("Koyu tema", "Dark theme", "Dunkles Design"));
            b.Click += (o, e) => { Koyu = !Koyu; degisti(); };
            return b;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);

        static void TutamactaCalistir(Control c, Action<Control> is_)
        {
            if (c.IsHandleCreated) { try { is_(c); } catch { } }
            else c.HandleCreated += (o, e) => { try { is_(c); } catch { } };
        }

        // Pencereyi ve içindeki her şeyi seçili temaya boya
        public static void Uygula(Form f)
        {
            f.BackColor = Zemin; f.ForeColor = Metin;
            if (Koyu)
                TutamactaCalistir(f, c =>
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(c.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref v, 4);
                });
            foreach (Control c in f.Controls) Boya(c);
        }

        static void KoyuKaydirma(Control c)
        {
            if (Koyu) TutamactaCalistir(c, k => SetWindowTheme(k.Handle, "DarkMode_Explorer", null));
        }

        public static void Boya(Control c)
        {
            if ("baslik".Equals(c.Tag) || "sabit".Equals(c.Tag)) return;
            if (c is Button)
            {
                var b = (Button)c;
                if (Koyu) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Dugme; b.ForeColor = Metin; b.FlatAppearance.BorderColor = Kenar; }
            }
            else if (c is TextBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
                KoyuKaydirma(c);
            }
            else if (c is ComboBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            }
            else if (c is ListBox) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((ListBox)c).BorderStyle = BorderStyle.FixedSingle; KoyuKaydirma(c); }
            else if (c is CheckBox || c is RadioButton) c.ForeColor = Metin;
            else if (c is LinkLabel) { }
            else if (c is Label)
            {
                if (!"renkli".Equals(c.Tag)) c.ForeColor = c.ForeColor.ToArgb() == IkincilAcik.ToArgb() ? Ikincil : Metin;
            }
            else if (c is NumericUpDown) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle; }
            else if (c is Panel) { c.BackColor = Yuzey; KoyuKaydirma(c); }
            foreach (Control k in c.Controls) Boya(k);
        }
    }

    // ================= Ayarlar (girilen değerler hatırlanır) =================
    static class Ayar
    {
        static readonly Dictionary<string, string> d = new Dictionary<string, string>();
        public static bool Kapali; // ekran görüntüsü / test: dosyaya dokunma

        public static void Yukle(string dosya)
        {
            d.Clear();
            if (Kapali) return;
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                    {
                        var p = s.Split(new[] { '|' }, 3);
                        if (p.Length == 3 && p[0] == "T") d[p[1]] = p[2].Replace('\t', '\n');
                    }
            }
            catch { }
        }

        public static string Al(string k, string v) { string x; return k != null && d.TryGetValue(k, out x) ? x : v; }
        public static int AlSayi(string k, int v) { int x; return int.TryParse(Al(k, ""), out x) ? x : v; }
        public static void Koy(string k, string v) { if (k != null) d[k] = v ?? ""; }

        public static void Kaydet(string dosya)
        {
            if (Kapali) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dosya));
                var l = new List<string> { "AYAR|dil|" + Dil.Kodlar[Dil.K], Tema.AyarSatiri() };
                foreach (var kv in d) l.Add("T|" + kv.Key + "|" + kv.Value.Replace('\r', ' ').Replace('\n', '\t'));
                File.WriteAllLines(dosya, l, Encoding.UTF8);
            }
            catch { }
        }
    }

    // ================= Kılavuz =================
    static class Kilavuz
    {
        public static string Md(string kod)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kilavuz-" + kod + ".md");
                if (s == null) return null;
                using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
            catch { return null; }
        }

        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }

        static string Satir(string s)
        {
            s = Esc(s);
            s = Regex.Replace(s, @"`([^`]+)`", "<code>$1</code>");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"(?<![\w*])\*([^*\s][^*]*?)\*(?![\w*])", "<i>$1</i>");
            s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)\s]+)\)", "<a href=\"$2\">$1</a>");
            return s;
        }

        // Kılavuzda kullanılan kadar Markdown: başlık {#id}, paragraf, liste (iç içe), tablo, kod, alıntı
        public static string Html(string md)
        {
            var sb = new StringBuilder();
            var para = new List<string>(); string liste = null; List<string[]> tablo = null; bool kod = false;
            Action kapat = () =>
            {
                if (para.Count > 0) { sb.Append("<p>").Append(string.Join(" ", para)).Append("</p>\n"); para.Clear(); }
                if (liste != null) { sb.Append("</").Append(liste).Append(">\n"); liste = null; }
                if (tablo != null)
                {
                    sb.Append("<table>");
                    for (int i = 0; i < tablo.Count; i++)
                    {
                        sb.Append("<tr>");
                        foreach (var c in tablo[i]) sb.Append(i == 0 ? "<th>" : "<td>").Append(Satir(c)).Append(i == 0 ? "</th>" : "</td>");
                        sb.Append("</tr>");
                    }
                    sb.Append("</table>\n"); tablo = null;
                }
            };
            foreach (var ham in (md ?? "").Replace("\r", "").Split('\n'))
            {
                if (kod) { if (ham.StartsWith("```")) { sb.Append("</pre>\n"); kod = false; } else sb.Append(Esc(ham)).Append("\n"); continue; }
                if (ham.StartsWith("```")) { kapat(); sb.Append("<pre>"); kod = true; continue; }
                string t = ham.Trim();
                if (t == "") { kapat(); continue; }
                var m = Regex.Match(t, @"^(#{1,3})\s+(.*?)(?:\s+\{#([\w-]+)\})?$");
                if (m.Success)
                {
                    kapat(); int n = m.Groups[1].Length;
                    sb.Append("<h").Append(n).Append(m.Groups[3].Success ? " id=\"" + m.Groups[3].Value + "\"" : "").Append(">").Append(Satir(m.Groups[2].Value)).Append("</h").Append(n).Append(">\n");
                    continue;
                }
                if (t.StartsWith("|"))
                {
                    if (tablo == null) { kapat(); tablo = new List<string[]>(); }
                    var h = t.Trim('|').Split('|').Select(x => x.Trim()).ToArray();
                    if (!h.All(x => Regex.IsMatch(x, @"^:?-+:?$"))) tablo.Add(h);
                    continue;
                }
                if (Regex.IsMatch(t, @"^!\[[^\]]*\]\([^)]+\)$")) { kapat(); continue; }
                m = Regex.Match(t, @"^([-*]|\d+\.)\s+(.*)$");
                if (m.Success)
                {
                    bool ic = ham.StartsWith("  ") && liste != null;
                    string tur = char.IsDigit(m.Groups[1].Value[0]) ? "ol" : "ul";
                    if (ic) { sb.Append("<li class=\"ic\">").Append(Satir(m.Groups[2].Value)).Append("</li>\n"); continue; }
                    if (liste != tur) { kapat(); sb.Append("<").Append(tur).Append(">\n"); liste = tur; }
                    sb.Append("<li>").Append(Satir(m.Groups[2].Value)).Append("</li>\n");
                    continue;
                }
                if (t.StartsWith(">")) { kapat(); sb.Append("<blockquote>").Append(Satir(t.TrimStart('>').Trim())).Append("</blockquote>\n"); continue; }
                if (liste != null || tablo != null) kapat();
                para.Add(Satir(t));
            }
            kapat();
            if (kod) sb.Append("</pre>\n");
            return sb.ToString();
        }

        public static string Sayfa(string md, bool koyu)
        {
            string z = koyu ? "#1c1e22" : "#f4f7fb", y = koyu ? "#26292e" : "#ffffff", m = koyu ? "#e4e8ee" : "#283241", k = koyu ? "#4e545e" : "#c8cdd4", a = koyu ? "#9fd0ff" : "#1565c0", kz = koyu ? "#16181c" : "#eef2f7";
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\"><style>" +
                "body{margin:0;background:" + z + ";color:" + m + ";font:15px/1.55 'Segoe UI',sans-serif}" +
                ".s{max-width:760px;margin:0 auto;padding:18px 26px 40px;background:" + y + ";min-height:100%}" +
                "h1{font:600 24px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:6px 0 4px;color:#1e90ff}" +
                "h2{font:600 19px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:28px 0 8px;padding-top:12px;border-top:1px solid " + k + "}" +
                "h3{font:600 16px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:18px 0 6px}" +
                "a{color:" + a + "}code{font:13px Consolas,monospace;background:" + kz + ";padding:1px 4px;border-radius:3px}" +
                "pre{font:13px/1.45 Consolas,monospace;background:" + kz + ";border:1px solid " + k + ";padding:10px 12px;overflow:auto}" +
                "table{border-collapse:collapse;width:100%;margin:8px 0}th,td{border:1px solid " + k + ";padding:6px 8px;text-align:left;vertical-align:top}th{background:" + kz + "}" +
                "blockquote{margin:12px 0;padding:8px 12px;border-left:4px solid #1e90ff;background:" + kz + "}li{margin:3px 0}li.ic{margin-left:22px;list-style:circle}" +
                "</style></head><body><div class=\"s\">" + Html(md) + "</div></body></html>";
        }
    }

    class KilavuzForm : Form
    {
        static KilavuzForm acik;
        readonly WebBrowser wb;
        string bekleyen;

        public static void Goster(string bolum)
        {
            if (acik == null || acik.IsDisposed) { acik = new KilavuzForm(); acik.Show(); }
            else { if (acik.WindowState == FormWindowState.Minimized) acik.WindowState = FormWindowState.Normal; acik.Activate(); }
            acik.Git(bolum);
        }

        KilavuzForm()
        {
            Text = Dil.T("Kılavuz", "Manual", "Handbuch") + " · " + AnaForm.Baslik;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(860, Math.Min(820, Screen.PrimaryScreen.WorkingArea.Height - 40));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            wb = new WebBrowser { Dock = DockStyle.Fill, IsWebBrowserContextMenuEnabled = false, AllowWebBrowserDrop = false, ScriptErrorsSuppressed = true };
            wb.Navigating += (o, e) =>
            {
                string u = e.Url.ToString();
                if (u.StartsWith("http") || u.StartsWith("mailto:")) { e.Cancel = true; AnaForm.Ac(u); }
            };
            wb.DocumentCompleted += (o, e) => { if (bekleyen != null) { Kaydir(bekleyen); bekleyen = null; } };
            Controls.Add(wb);
            Tema.Uygula(this);
            string md = Kilavuz.Md(Dil.Kodlar[Dil.K]) ?? Kilavuz.Md("tr") ?? "# " + AnaForm.Baslik;
            wb.DocumentText = Kilavuz.Sayfa(md, Tema.Koyu);
        }

        void Git(string b)
        {
            if (string.IsNullOrEmpty(b)) return;
            if (wb.ReadyState == WebBrowserReadyState.Complete && wb.Document != null) Kaydir(b); else bekleyen = b;
        }

        void Kaydir(string b) { try { var el = wb.Document.GetElementById(b); if (el != null) el.ScrollIntoView(true); } catch { } }
    }

    // ================= Güncelleme (soran) =================
    // Açılışta GitHub'daki son sürüme bir kez bakar. Yeni sürüm varsa başlıkta sarı bir bağlantı gösterir.
    // Asla kendiliğinden kurmaz: kullanıcı "Güncelle"ye basıp onaylarsa zip'i indirir, yeni exe'yi aynı klasöre koyar,
    // yeni programı açar ve eski exe'yi sildirir. Ayarlar (%APPDATA%) olduğu gibi kalır.
    static class Guncelleme
    {
        const string Repo = "Technoscope-Tv/windows-toolbox";
        static readonly object kilit = new object();
        static bool soruldu, indiriliyor, denetleniyor;
        static LinkLabel baglanti;
        static string yeniSurum, zipAdres, sayfaAdres;
        static Action bulundu;

        static bool TestModu()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "--selftest" || a == "--ekran" || a == "--onar" || a == "--yeni") return true;
            return false;
        }

        // Yeni sürüm açılınca eskisini siler (eski program kapanana kadar birkaç saniye dener)
        public static void EskiyiSil()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--eskisini-sil");
            if (i < 0 || i + 1 >= args.Length) return;
            string eski = args[i + 1];
            if (string.Equals(Path.GetFullPath(eski), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase)) return;
            Kisayol.Tasi(eski, Application.ExecutablePath);
            new Thread(() =>
            {
                for (int k = 0; k < 60; k++)
                {
                    try { if (!File.Exists(eski)) return; File.Delete(eski); return; }
                    catch { Thread.Sleep(500); }
                }
            }) { IsBackground = true }.Start();
        }

        // Başlıktaki "by Kamil Özgen · Technoscope" yazısının yerine bağlantıyı koyar
        public static void Bagla(Form f, Label by, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (TestModu() || by.Parent == null) return;
            var lnk = new LinkLabel
            {
                AutoSize = true, Location = by.Location, BackColor = by.BackColor, Font = new Font(by.Font, FontStyle.Bold),
                LinkColor = Color.FromArgb(255, 204, 51), ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Visible = false
            };
            by.Parent.Controls.Add(lnk);
            lnk.BringToFront();
            baglanti = lnk;
            Action goster = () =>
            {
                if (lnk.IsDisposed || yeniSurum == null) return;
                lnk.Text = string.Format(Dil.T("Yeni sürüm v{0} hazır · Güncelle", "New version v{0} available · Update", "Neue Version v{0} verfügbar · Aktualisieren"), yeniSurum);
                lnk.Visible = true;
                by.Visible = false;
            };
            lnk.LinkClicked += (o, e) => Tikla(f, lnk, mesgul, baslik, mesgulYazi);
            if (yeniSurum != null) { goster(); return; }
            Action bul = () =>
            {
                try
                {
                    if (f.IsDisposed) return;
                    if (f.IsHandleCreated) f.BeginInvoke(goster);
                    else f.HandleCreated += (o, e) => f.BeginInvoke(goster);
                }
                catch { }
            };
            lock (kilit) bulundu += bul;
            f.FormClosed += (o, e) => { lock (kilit) bulundu -= bul; };
            if (soruldu) return;
            soruldu = true;
            new Thread(() => Sor()) { IsBackground = true }.Start();
        }

        static HttpWebRequest Istek(string adres, int sure)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(adres);
            r.UserAgent = "Technoscope-Windows-Toolbox";
            r.Timeout = sure;
            r.ReadWriteTimeout = sure;
            return r;
        }

        // "Güncellemeleri denetle" düğmesi: sonucu her durumda söyler
        public static void Denetle(Form f, Func<bool> mesgul, string baslik, string mesgulYazi, Action<string> durum)
        {
            var lnk = baglanti;
            if (denetleniyor || indiriliyor || lnk == null) return;
            denetleniyor = true;
            durum(Dil.T("Güncellemeler denetleniyor…", "Checking for updates…", "Suche nach Updates…"));
            new Thread(() =>
            {
                bool tamam = Sor();
                try
                {
                    f.BeginInvoke((Action)(() =>
                    {
                        durum("");
                        if (!tamam)
                        {
                            if (MessageBox.Show(f, Dil.T("Güncellemeler denetlenemedi. İnternet bağlantısını kontrol edin.\n\nSürüm sayfası tarayıcıda açılsın mı?", "Could not check for updates. Check your internet connection.\n\nOpen the release page in the browser?", "Suche nach Updates fehlgeschlagen. Bitte Internetverbindung prüfen.\n\nRelease-Seite im Browser öffnen?"),
                                    baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) SayfayiAc();
                        }
                        else if (yeniSurum == null)
                            MessageBox.Show(f, string.Format(Dil.T("En son sürümü kullanıyorsunuz (v{0}).", "You have the latest version (v{0}).", "Sie haben die neueste Version (v{0})."), Assembly.GetExecutingAssembly().GetName().Version.ToString(2)),
                                baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else Tikla(f, lnk, mesgul, baslik, mesgulYazi);
                    }));
                }
                catch { }
                denetleniyor = false;
            }) { IsBackground = true }.Start();
        }

        static bool Sor()
        {
            try
            {
                var r = Istek("https://api.github.com/repos/" + Repo + "/releases/latest", 8000);
                r.Accept = "application/vnd.github+json";
                string j;
                using (var y = r.GetResponse())
                using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) j = s.ReadToEnd();
                var m = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?(\\d+)\\.(\\d+)");
                if (!m.Success) return false;
                int maj = int.Parse(m.Groups[1].Value), min = int.Parse(m.Groups[2].Value);
                var bu = Assembly.GetExecutingAssembly().GetName().Version;
                if (maj < bu.Major || (maj == bu.Major && min <= bu.Minor)) return true;
                var z = Regex.Match(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
                var h = Regex.Match(j, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"");
                zipAdres = z.Success ? z.Groups[1].Value : null;
                sayfaAdres = h.Success ? h.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest";
                yeniSurum = maj + "." + min;
                Action a;
                lock (kilit) a = bulundu;
                if (a != null) a();
                return true;
            }
            catch { return false; } // açılışta internet yoksa sessizce geçilir
        }

        static void SayfayiAc()
        {
            try { Process.Start(new ProcessStartInfo(sayfaAdres ?? "https://github.com/" + Repo + "/releases/latest") { UseShellExecute = true }); } catch { }
        }

        static bool Yazilabilir(string klasor)
        {
            try
            {
                string t = Path.Combine(klasor, ".technoscope-yazma-testi");
                File.WriteAllText(t, "x");
                File.Delete(t);
                return true;
            }
            catch { return false; }
        }

        static void Tikla(Form f, LinkLabel lnk, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor) return;
            if (mesgul != null && mesgul()) { MessageBox.Show(f, mesgulYazi, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string exe = Application.ExecutablePath, klasor = Path.GetDirectoryName(exe);
            if (zipAdres == null || !Yazilabilir(klasor))
            {
                MessageBox.Show(f, Dil.T("Program bu klasöre yeni sürümü yazamıyor. Sürüm sayfası tarayıcıda açılacak; yeni zip dosyasını oradan indirin.",
                                         "The program cannot write the new version to this folder. The release page will open in your browser; download the new zip there.",
                                         "Das Programm kann die neue Version nicht in diesen Ordner schreiben. Die Release-Seite wird im Browser geöffnet; dort die neue Zip-Datei herunterladen."),
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                SayfayiAc();
                return;
            }
            if (MessageBox.Show(f, string.Format(Dil.T("{0} v{1} indirilip bu klasöre konsun mu?\n\nProgram kapanır, yeni sürüm açılır ve eski exe silinir. Ayarlarınız korunur.",
                                                       "Download {0} v{1} into this folder?\n\nThe program closes, the new version opens and the old exe is deleted. Your settings are kept.",
                                                       "{0} v{1} herunterladen und in diesen Ordner legen?\n\nDas Programm schließt sich, die neue Version startet und die alte exe wird gelöscht. Ihre Einstellungen bleiben erhalten."), baslik, yeniSurum),
                    baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            indiriliyor = true;
            string eskiYazi = lnk.Text;
            lnk.Text = Dil.T("Yeni sürüm indiriliyor…", "Downloading new version…", "Neue Version wird geladen…");
            lnk.Enabled = false;
            new Thread(() =>
            {
                string yeniExe = null, hata = null;
                try
                {
                    var ms = new MemoryStream();
                    using (var y = Istek(zipAdres, 30000).GetResponse())
                    using (var s = y.GetResponseStream()) s.CopyTo(ms);
                    ms.Position = 0;
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                    {
                        var g = zip.Entries.FirstOrDefault(e => e.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
                        if (g == null) throw new Exception(Dil.T("Zip dosyasında program bulunamadı.", "No program found in the zip file.", "Kein Programm in der Zip-Datei gefunden."));
                        string hedef = Path.Combine(klasor, g.Name);
                        if (string.Equals(hedef, exe, StringComparison.OrdinalIgnoreCase))
                            hedef = Path.Combine(klasor, Path.GetFileNameWithoutExtension(g.Name) + "_yeni.exe");
                        string gecici = hedef + ".indiriliyor";
                        using (var es = g.Open())
                        using (var fs = File.Create(gecici)) es.CopyTo(fs);
                        if (File.Exists(hedef)) File.Delete(hedef);
                        File.Move(gecici, hedef);
                        yeniExe = hedef;
                    }
                }
                catch (Exception ex) { hata = ex.Message; }
                try { f.BeginInvoke((Action)(() => Bitti(f, lnk, eskiYazi, yeniExe, hata, exe, mesgul, baslik, mesgulYazi))); } catch { }
            }) { IsBackground = true }.Start();
        }

        static void Bitti(Form f, LinkLabel lnk, string eskiYazi, string yeniExe, string hata, string exe, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            indiriliyor = false;
            if (!lnk.IsDisposed) { lnk.Text = eskiYazi; lnk.Enabled = true; }
            if (yeniExe == null)
            {
                if (MessageBox.Show(f, Dil.T("Yeni sürüm indirilemedi:\n", "The new version could not be downloaded:\n", "Die neue Version konnte nicht geladen werden:\n") + hata +
                        Dil.T("\n\nSürüm sayfası tarayıcıda açılsın mı?", "\n\nOpen the release page in the browser?", "\n\nRelease-Seite im Browser öffnen?"),
                        baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) SayfayiAc();
                return;
            }
            if (mesgul != null && mesgul())
            {
                MessageBox.Show(f, mesgulYazi + "\n\n" + Dil.T("Yeni sürüm indirildi: ", "The new version was downloaded: ", "Die neue Version wurde geladen: ") + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo(yeniExe, "--eskisini-sil \"" + exe + "\"") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(yeniExe) }); }
            catch (Exception ex)
            {
                MessageBox.Show(f, Dil.T("Yeni sürüm açılamadı:\n", "The new version could not be started:\n", "Die neue Version konnte nicht gestartet werden:\n") + ex.Message + "\n\n" + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Application.Exit();
        }
    }

    // Windows açılınca başlat (yalnız bu kullanıcı, HKCU Run)
    static class WindowsBaslat
    {
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Onayli = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        internal static string Ad = "Technoscope Windows Kokpit";
        public const string Arg = "--acilis"; // programı Windows'un açtığını belli eder
        static string Kayitli()
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Run)) return k == null ? null : k.GetValue(Ad) as string;
        }
        public static bool Acik { get { try { return Kayitli() != null; } catch { return false; } } }
        internal static string Yol(string v) { v = v.Trim(); int i = v.StartsWith("\"") ? v.IndexOf('"', 1) : -1; return i > 0 ? v.Substring(1, i - 1) : v; }
        public static void Ayarla(bool ac)
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Run))
                if (ac) k.SetValue(Ad, "\"" + Application.ExecutablePath + "\" " + Arg); else k.DeleteValue(Ad, false);
            // Görev Yöneticisi'nden kapatılmışsa işaret yeniden açar
            if (ac) using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Onayli, true)) if (k != null) k.DeleteValue(Ad, false);
        }
        // Güncelleme exe'nin adını değiştirir: kayıt eski ya da artık olmayan dosyayı gösteriyorsa bu exe'ye çevrilir
        public static void Duzelt(string eski)
        {
            try
            {
                var v = Kayitli(); if (v == null) return;
                var yol = Yol(v);
                if (!File.Exists(yol) || eski != null && string.Equals(yol, eski, StringComparison.OrdinalIgnoreCase)) Ayarla(true);
            }
            catch { }
        }
    }

    static class Program
    {
        public static bool Yeniden;
        public static Point? SonKonum;
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--onar") return Onarim.Baslat(args);
            if (args.Length > 0 && args[0] == "--yeni") return YeniMenu.Calistir(args);
            if (args.Length > 1 && args[0] == "--menu") { Application.OleRequired(); return GercekMenu.Yaz(args[1], args.Skip(2)); }
            if (args.Length > 0 && args[0] == "--selftest") return KendiniSina(args.Length > 1 ? args[1] : "selftest.txt");
            if (args.Length > 0 && args[0] == "--ekran") return EkranGoruntusu(args);
            Dil.Yukle(AnaForm.AyarDosyasi);
            try { if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Tema.Yukle(AnaForm.AyarDosyasi);
            Ayar.Yukle(AnaForm.AyarDosyasi);
            // Açık bir Kokpit varsa ikincisi açılmaz, onun penceresi gelir (güncellemede eski program kapanıyordur)
            int eskiSira = Array.IndexOf(args, "--eskisini-sil");
            if (eskiSira < 0 && AnaForm.TepsidekiniGoster(!args.Contains(WindowsBaslat.Arg))) return 0;
            AnaForm.Acilista = args.Contains(WindowsBaslat.Arg) && Ayar.Al("acilisTepsi", "") == "1";
            Guncelleme.EskiyiSil();
            WindowsBaslat.Duzelt(eskiSira >= 0 && eskiSira + 1 < args.Length ? args[eskiSira + 1] : null);
            KlasorMenu.EskiyiTasi();
            Kisayol.KisaAdaCevir(Application.ExecutablePath);
            do { Yeniden = false; Application.Run(new AnaForm()); } while (Yeniden);
            return 0;
        }

        // Derleme sırasında çalışan otomatik test. Hiçbir aracı çalıştırmaz, gerçek Temp klasörünü temizlemez.
        static int KendiniSina(string dosya)
        {
            var sb = new StringBuilder(); bool ok = true;
            Action<bool, string> k = (sart, ad) => { sb.AppendLine((sart ? "OK   " : "HATA ") + ad); if (!sart) ok = false; };
            try
            {
                Ayar.Kapali = true;
                var l = Araclar.Liste;
                k(l.Select(x => x.Id).Distinct().Count() == l.Count, "araç kimlikleri tek (" + l.Count + " araç)");
                k(l.All(x => Araclar.Sekmeler.Contains(x.Sekme)), "her aracın sekmesi var");
                Func<Arac, IEnumerable<Yazi>> yazilar = x => new[] { x.Ad, x.Acik, x.Bilgi, x.Uyari }.Concat((x.Adimlar ?? new Adim[0]).Select(y => y.Ad)).Where(y => y != null);
                k(l.SelectMany(yazilar).All(y => y.V.Length == 3 && y.V.All(z => !string.IsNullOrWhiteSpace(z))), "yazılar üç dilde dolu");
                k(l.All(x => x.Komut != null || x.Bilgi != null), "her aracın işi var");
                var eksik = l.Where(x => x.Adimlar != null).SelectMany(x => x.Adimlar).Where(x => !File.Exists(Path.Combine(Environment.SystemDirectory, x.Dosya))).Select(x => x.Dosya).ToList();
                k(eksik.Count == 0, "onarım programları yerinde " + string.Join(",", eksik));
                k(!l.Any(x => ((x.Komut ?? "") + string.Join(" ", (x.Adimlar ?? new Adim[0]).Select(y => y.Dosya + y.Arg))).ToLowerInvariant().Contains("cleanmgr")), "cleanmgr kullanılmıyor (İndirilenler'e dokunabilir)");
                k(Onarim.Baslat(new[] { "--onar", "yok", "tr" }) == 2 && Onarim.Baslat(new[] { "--onar", "gorev", "tr" }) == 2, "--onar listede olmayanı reddeder");

                string d, a;
                Calistir.Ayir("control mmsys.cpl,,1", out d, out a); k(d == "control" && a == "mmsys.cpl,,1", "komut ayırma");
                Calistir.Ayir("\"C:\\Program Files\\x y\\a.exe\" -b c", out d, out a); k(d == @"C:\Program Files\x y\a.exe" && a == "-b c", "komut ayırma (tırnaklı)");
                Calistir.Ayir("%SystemRoot%", out d, out a); k(Directory.Exists(d) && a == "", "komut ayırma (değişken)");

                // Temizlik: sahte klasörde
                string kok = Path.Combine(Path.GetTempPath(), "technoscope-toolbox-test-" + Guid.NewGuid().ToString("N"));
                string eskiK = Path.Combine(kok, "eski"), yeniK = Path.Combine(kok, "yeni");
                Directory.CreateDirectory(eskiK); Directory.CreateDirectory(yeniK);
                try
                {
                    string e1 = Path.Combine(kok, "e1.tmp"), e2 = Path.Combine(eskiK, "e2.tmp"), kilitli = Path.Combine(kok, "kilitli.tmp"), y1 = Path.Combine(yeniK, "y1.tmp"), kopya = Path.Combine(kok, "kopya.tmp");
                    foreach (var f in new[] { e1, e2, kilitli, y1, kopya }) File.WriteAllText(f, "deneme");
                    var t = DateTime.UtcNow.AddDays(-3);
                    foreach (var f in new[] { e1, e2, kilitli }) { File.SetCreationTimeUtc(f, t); File.SetLastWriteTimeUtc(f, t); }
                    File.SetLastWriteTimeUtc(kopya, t); // yeni kopyalanmış ama eski tarihli dosya
                    Directory.SetCreationTimeUtc(eskiK, t); Directory.SetLastWriteTimeUtc(eskiK, t);
                    var s1 = Temizlik.Tara(kok, false);
                    k(s1.Dosya == 3 && File.Exists(e1), "temizlik: ölçüm silmez");
                    using (new FileStream(kilitli, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        var s2 = Temizlik.Tara(kok, true);
                        k(s2.Dosya == 2 && s2.Atlanan == 1 && !File.Exists(e1) && !File.Exists(e2) && !Directory.Exists(eskiK), "temizlik: eskiler silinir, kullanılan atlanır");
                    }
                    k(File.Exists(kilitli) && File.Exists(y1) && File.Exists(kopya), "temizlik: yeni dosyalar kalır");
                }
                finally { try { Directory.Delete(kok, true); } catch { } }

                // Sağ tık menüsü: gerçek menüye değil, deneme anahtarına yazar
                const string deneme = @"Software\Technoscope\ToolboxTest\Shell";
                var hkcu = Microsoft.Win32.Registry.CurrentUser;
                try
                {
                    var yazilan = new List<Klasor> { new Klasor { Ad = "A & B", Yol = @"C:\Program Files" }, new Klasor { Ad = "C:\\", Yol = "C:\\" } };
                    KlasorMenu.Yaz(yazilan, deneme);
                    var okunan = KlasorMenu.Oku(deneme);
                    k(okunan.Count == 2 && okunan[0].Ad == "A & B" && okunan[0].Yol == @"C:\Program Files" && okunan[1].Yol == "C:\\", "klasör menüsü yazılıp okunuyor");
                    using (var a1 = hkcu.OpenSubKey(deneme + @"\TechnoscopeKlasor_00"))
                    using (var a2 = hkcu.OpenSubKey(deneme + @"\TechnoscopeKlasor_01"))
                        k(a1.GetValue("SeparatorBefore") != null && a1.GetValue("SeparatorAfter") == null && a2.GetValue("SeparatorAfter") != null, "klasörler iki çizgi arasında");
                    using (var c = hkcu.OpenSubKey(deneme + @"\TechnoscopeKlasor_00\command"))
                        k(c != null && ((string)c.GetValue("")).EndsWith("explorer.exe\" \"C:\\Program Files\""), "klasör menüsü komutu");
                    k(KlasorMenu.Komut("C:\\").EndsWith(" C:\\"), "sürücü kökü komutu");
                    KlasorMenu.Yaz(new List<Klasor>(), deneme);
                    k(KlasorMenu.Oku(deneme).Count == 0, "klasör menüsü boşalınca siliniyor");

                    using (var o = hkcu.CreateSubKey(deneme + @"\TechnoscopeKlasorler\shell\k00")) { o.SetValue("MUIVerb", "Eski"); o.SetValue("Klasor", @"C:\Windows"); }
                    KlasorMenu.EskiyiTasi(deneme);
                    using (var c = hkcu.OpenSubKey(deneme + @"\TechnoscopeKlasorler"))
                        k(c == null && KlasorMenu.Oku(deneme).Count == 1 && KlasorMenu.Oku(deneme)[0].Yol == @"C:\Windows", "v1.1 alt menüsü ana menüye taşınıyor");
                }
                finally { hkcu.DeleteSubKeyTree(@"Software\Technoscope\ToolboxTest", false); }

                // Klasör simgeleri: resim .ico'ya çevrilir, menüde saklanır
                string ikonKlasoru = Path.Combine(Path.GetTempPath(), "technoscope-toolbox-test-" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(ikonKlasoru);
                    string png = Path.Combine(ikonKlasoru, "a.png");
                    using (var b = new Bitmap(200, 100)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.Red); b.Save(png, ImageFormat.Png); }
                    string simge = Simgeler.Dosyadan(png, ikonKlasoru);
                    using (var r = Simgeler.Resim(simge))
                        k(simge.EndsWith(".ico,0") && r != null && r.GetPixel(r.Width / 2, r.Height / 2).R > 200 && r.GetPixel(r.Width / 2, 1).A == 0, "resimden menü simgesi");
                    k(Simgeler.Dosyadan(png, ikonKlasoru) == simge, "aynı resim aynı simge dosyası");
                    try
                    {
                        KlasorMenu.Yaz(new List<Klasor> { new Klasor { Ad = "x", Yol = @"C:\Windows", Simge = simge } }, deneme);
                        k(KlasorMenu.Oku(deneme)[0].Simge == simge, "seçilen simge menüde saklanıyor");
                    }
                    finally { hkcu.DeleteSubKeyTree(@"Software\Technoscope\ToolboxTest", false); }
                }
                finally { try { Directory.Delete(ikonKlasoru, true); } catch { } }

                string cmdExe = Path.Combine(Environment.SystemDirectory, "cmd.exe"), belge = Path.Combine(Path.GetTempPath(), "technoscope-toolbox-test-" + Guid.NewGuid().ToString("N") + ".txt");
                string simgeler = belge + ".ikon";
                try
                {
                    File.WriteAllText(belge, "x");
                    k(KlasorMenu.Komut(cmdExe) == "\"" + cmdExe + "\"" && Simgeler.Varsayilan(cmdExe, simgeler) == cmdExe + ",0", "program doğrudan çalışıyor, kendi simgesiyle");
                    k(KlasorMenu.Komut(belge).EndsWith("explorer.exe\" \"" + belge + "\"") && Simgeler.Varsayilan(belge, simgeler).EndsWith(".ico,0"), "dosya varsayılan programla açılıyor");
                    k(KlasorMenu.VarsayilanAd(cmdExe) == "cmd", "dosya adı uzantısız");
                }
                finally { try { File.Delete(belge); Directory.Delete(simgeler, true); } catch { } }

                // Sağ tıkta gizleme: sahte "bilgisayar" ve "kullanıcı" anahtarlarında
                try
                {
                    using (var lm = hkcu.CreateSubKey(@"Software\Technoscope\ToolboxTest\lm"))
                    using (var cu = hkcu.CreateSubKey(@"Software\Technoscope\ToolboxTest\cu"))
                    {
                        using (var x = lm.CreateSubKey(@"Software\Classes\Directory\Background\shell\ornek")) x.SetValue("", "Örnek &Araç");
                        using (var x = lm.CreateSubKey(@"Software\Classes\Directory\Background\shellex\ContextMenuHandlers\Eklenti")) x.SetValue("", "{11111111-2222-3333-4444-555555555555}");
                        var ogeler = SagTik.Oku(lm, cu);
                        k(ogeler.Count == 2 && ogeler.Any(o => o.Ad == "Örnek Araç" && !o.Gizli) && ogeler.Any(o => o.Ad == "Eklenti" && o.Eklenti), "sağ tık girdileri okunuyor");
                        foreach (var o in ogeler) SagTik.Gizle(o, true, cu);
                        var gizli = SagTik.Oku(lm, cu);
                        k(gizli.Count == 2 && gizli.All(o => o.Gizli), "sağ tık girdileri gizleniyor");
                        foreach (var o in gizli) SagTik.Gizle(o, false, cu);
                        using (var kalan = cu.OpenSubKey(@"Software\Classes\Directory\Background\shell\ornek"))
                            k(kalan == null && SagTik.Oku(lm, cu).All(o => !o.Gizli), "geri açınca iz kalmıyor");
                    }
                    var sahte = new MenuSonucu();
                    sahte.Menu.Add(new MenuSatiri { Yazi = "Git Bash", Fiil = "git_shell" });
                    sahte.Eklentiler["{1}"] = ""; sahte.Eklentiler["{2}"] = "Bir satır";
                    Func<string, bool, bool, string, MenuOgesi> yap = (ad, eklenti, gizli, hedef) => { var x = new MenuOgesi { Ad = ad, Eklenti = eklenti, Gizli = gizli }; x.Hedefler.Add(hedef); return x; };
                    var suzulen = GercekMenu.Suz(new List<MenuOgesi> { yap("boş", true, false, "{1}"), yap("dolu", true, false, "{2}"), yap("denenemeyen", true, false, "{3}"), yap("gizli", true, true, "{1}"),
                        yap("Git", false, false, @"Directory\Background\shell\git_shell"), yap("yok", false, false, @"DesktopBackground\Shell\yok") }, sahte).Select(x => x.Ad).ToList();
                    k(string.Join(",", suzulen) == "dolu,denenemeyen,gizli,Git", "menüde çıkmayanlar listelenmiyor (" + string.Join(",", suzulen) + ")");
                    var gercekOgeler = SagTik.Oku(); GercekMenu.Unut();
                    var gercek = GercekMenu.Al(gercekOgeler);
                    k(gercek != null && gercek.Menu.Any(x => string.Equals(x.Fiil, "Personalize", StringComparison.OrdinalIgnoreCase)), "Windows'un masaüstü menüsü okunuyor (" + (gercek == null ? "yok" : string.Join(" | ", gercek.Menu.Select(x => x.Yazi))) + ")");
                    k(true, "süzülmüş liste: " + string.Join(", ", GercekMenu.Suz(gercekOgeler, gercek).Select(o => o.Ad)));
                    var yl = new List<YeniOgesi> { new YeniOgesi { Ad = "a", Yol = ".txt" }, new YeniOgesi { Ad = "b", Yol = ".yok" }, new YeniOgesi { Ad = "c", Yol = ".gizli", Gizli = true }, new YeniOgesi { Ad = "d", Yol = ".acilan" } };
                    var ys = string.Join("", YeniMenu.Suz(yl, new[] { ".TXT", "Folder" }, new[] { ".acilan" }).Select(x => x.Ad));
                    k(ys == "acd" && YeniMenu.Suz(yl, null, new string[0]).Count == 4, "Yeni listesi Windows'un listesine göre (" + ys + ")");
                    string kokAdi = @"Software\Technoscope\TestTur" + Process.GetCurrentProcess().Id;
                    try
                    {
                        using (var tcu = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(kokAdi + @"\cu"))
                        using (var tlm = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(kokAdi + @"\lm"))
                        {
                            string depo = Path.Combine(Path.GetTempPath(), "kokpit_sablon_" + Process.GetCurrentProcess().Id);
                            string ornek = Path.GetTempFileName(); File.WriteAllText(ornek, "x");
                            YeniMenu.TurEkle(".kkk", "Deneme", null, tcu, tlm, depo);
                            using (var x = tlm.CreateSubKey(@"Software\Classes\.mmm")) x.SetValue(null, "Hazir.mmm");
                            YeniMenu.TurEkle(".mmm", "Yok sayılır", ornek, tcu, tlm, depo);
                            var t1 = YeniMenu.Oku(tlm, tcu);
                            k(t1.Count == 2 && t1.All(x => x.Bizim && !x.Gizli && !x.Yonetici) && t1.Any(x => x.Ad == "Deneme") && File.Exists(Path.Combine(depo, "sablon.mmm")), "Yeni listesine tür ekleme");
                            YeniMenu.TurSil(".kkk", tcu); YeniMenu.TurSil(".mmm", tcu);
                            using (var x = tcu.OpenSubKey(@"Software\Classes"))
                                k(YeniMenu.Oku(tlm, tcu).Count == 0 && x.GetSubKeyNames().Length == 0, "eklenen tür iz bırakmadan siliniyor");
                            k(YeniMenu.Uzanti("*.MD") == ".md" && YeniMenu.Uzanti("a\\b") == null && YeniMenu.Uzanti("lnk") == null, "uzantı denetimi");
                            using (var x = tlm.CreateSubKey(@"Software\Classes\.nnn")) x.SetValue(null, "Hazir.nnn");
                            bool a1 = YeniMenu.AdVer(".nnn", "Benim adım", tcu, tlm);
                            string okunan; using (var x = tcu.OpenSubKey(@"Software\Classes\Hazir.nnn")) okunan = x.GetValue("FriendlyTypeName") as string;
                            YeniMenu.AdVer(".nnn", "", tcu, tlm);
                            using (var x = tcu.OpenSubKey(@"Software\Classes\Hazir.nnn")) k(a1 && okunan == "Benim adım" && x == null, "Yeni listesinde kendi adı ve geri alma");
                            File.Delete(ornek); try { Directory.Delete(depo, true); } catch { }
                        }
                    }
                    finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(kokAdi, false); }
                    var sira = new[] { "a", "b", "c" }.Select(x => new Klasor { Ad = x, Yol = x }).ToList();
                    bool t1_ = AnaForm.SiraTasi(sira, "c", "a"); string s1_ = string.Join("", sira.Select(x => x.Ad));
                    bool t2_ = AnaForm.SiraTasi(sira, "c", "b"); string s2_ = string.Join("", sira.Select(x => x.Ad));
                    k(t1_ && s1_ == "cab" && t2_ && s2_ == "abc" && !AnaForm.SiraTasi(sira, "a", "a"), "sürükleyince sıra değişiyor (" + s1_ + " " + s2_ + ")");
                    k(true, "gerçek menü okunuyor (" + SagTik.Oku().Count + " girdi: " + string.Join(", ", SagTik.Oku().Select(o => o.Ad)) + ")");
                }
                finally { hkcu.DeleteSubKeyTree(@"Software\Technoscope\ToolboxTest", false); }

                // Paket eklentileri ("Code ile aç" gibi)
                string paketKlasoru = Path.Combine(Path.GetTempPath(), "technoscope-toolbox-test-" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(paketKlasoru);
                    File.WriteAllText(Path.Combine(paketKlasoru, "AppxManifest.xml"), "<Package xmlns:desktop4=\"a\" xmlns:desktop5=\"b\"><desktop4:Extension><desktop4:FileExplorerContextMenus>" +
                        "<desktop5:ItemType Type=\"Directory\\Background\"><desktop5:Verb Id=\"x\" Clsid=\"11111111-2222-3333-4444-555555555555\"/></desktop5:ItemType>" +
                        "<desktop4:ItemType Type=\"*\"><desktop4:Verb Id=\"y\" Clsid=\"99999999-2222-3333-4444-555555555555\"/></desktop4:ItemType></desktop4:FileExplorerContextMenus></desktop4:Extension></Package>");
                    using (var lm = hkcu.CreateSubKey(@"Software\Technoscope\ToolboxTest\lm"))
                    using (var cu = hkcu.CreateSubKey(@"Software\Technoscope\ToolboxTest\cu"))
                    {
                        using (var x = cu.CreateSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages\Deneme.Kod_1.0"))
                        { x.SetValue("PackageRootFolder", paketKlasoru); x.SetValue("DisplayName", "Deneme Kod"); }
                        var l1 = SagTik.Oku(lm, cu);
                        k(l1.Count == 1 && l1[0].Ad == "Deneme Kod" && l1[0].Eklenti && l1[0].Hedefler.Count == 1, "paket eklentisi listeleniyor");
                        SagTik.Gizle(l1[0], true, cu);
                        k(SagTik.Oku(lm, cu)[0].Gizli, "paket eklentisi gizleniyor");
                    }
                }
                finally { try { Directory.Delete(paketKlasoru, true); } catch { } hkcu.DeleteSubKeyTree(@"Software\Technoscope\ToolboxTest", false); }

                // Ön izleme ve paket adları
                {
                    var og = new List<MenuOgesi> { new MenuOgesi { Ad = "Code ile Aç" }, new MenuOgesi { Ad = "Gizli", Gizli = true }, new MenuOgesi { Ad = "Sharing" } };
                    var p1 = new MenuOgesi { Ad = "Display settings" }; p1.Hedefler.Add(@"DesktopBackground\Shell\Display"); og.Add(p1);
                    var satirlar = Onizleme.Olustur(new List<Klasor> { new Klasor { Ad = "Download", Yol = @"C:\Windows" } }, og).Where(x => !x.Cizgi).Select(x => x.Ad).ToList();
                    k(satirlar.IndexOf("Download") >= 0 && satirlar.IndexOf("Download") < satirlar.IndexOf("Code ile Aç") && !satirlar.Contains("Gizli") && !satirlar.Contains("Sharing") && satirlar.Count == 7, "sağ tık ön izlemesi (" + string.Join(", ", satirlar) + ")");
                    k(SagTik.PaketAdi("Microsoft.WindowsTerminal_1.0_x64__a", "ms-resource:AppStoreName") != "ms-resource:AppStoreName" && SagTik.PaketAdi("Acme.Arac_1", "ms-resource:x") == "Arac", "paket adları");
                }

                // Büyütülünce yerleşim
                k(AnaForm.Sutun(722) == 2 && AnaForm.Sutun(1100) == 3 && AnaForm.Sutun(1600) == 4, "kart sütunları");
                using (var form = new AnaForm())
                {
                    form.Show();
                    Application.DoEvents();
                    form.Yerlestir(new Size(form.ClientSize.Width * 2, form.ClientSize.Height + 200));
                    k(form.SutunSayisi >= 4 && form.FormBorderStyle == FormBorderStyle.Sizable && form.MaximizeBox, "pencere büyüyor, kartlar " + form.SutunSayisi + " sütun");
                    form.Close();
                }

                // "Yeni" listesi: sahte anahtarlarda gizle ve geri aç
                try
                {
                    using (var cu = hkcu.CreateSubKey(@"Software\Technoscope\ToolboxTest\cu"))
                    using (var lm = hkcu.CreateSubKey(@"Software\Technoscope\ToolboxTest\lm"))
                    {
                        using (var x = lm.CreateSubKey(@"Software\Classes\.tsx1\ShellNew")) { x.SetValue("NullFile", ""); using (var y = x.CreateSubKey("Alt")) y.SetValue("a", 5); }
                        var l1 = YeniMenu.Oku(lm, cu);
                        k(l1.Count == 1 && l1[0].Yol == ".tsx1" && !l1[0].Gizli && l1[0].Yonetici, "Yeni listesi okunuyor");
                        YeniMenu.Tasi(lm, ".tsx1", true);
                        var l2 = YeniMenu.Oku(lm, cu);
                        k(l2.Count == 1 && l2[0].Gizli, "Yeni listesinde gizleme");
                        YeniMenu.Tasi(lm, ".tsx1", false);
                        using (var x = lm.OpenSubKey(@"Software\Classes\.tsx1\ShellNew\Alt"))
                            k(!YeniMenu.Oku(lm, cu)[0].Gizli && (int)x.GetValue("a") == 5, "Yeni listesinde geri açma, içerik korunuyor");
                    }
                    k(YeniMenu.GecerliYol(".txt") && YeniMenu.GecerliYol(@".docx\Word.Document.12") && !YeniMenu.GecerliYol(@"..\x\y") && !YeniMenu.GecerliYol("txt"), "Yeni listesi yol denetimi");
                    var gercek = YeniMenu.Oku();
                    k(true, "gerçek Yeni listesi (" + gercek.Count + "): " + string.Join(", ", gercek.Select(o => o.Ad + " " + o.Yol)));
                }
                finally { hkcu.DeleteSubKeyTree(@"Software\Technoscope\ToolboxTest", false); }

                // Kısayol adı masaüstünde iki satır: "Windows" / "Kokpit"
                k(Kisayol.Ad == "Kokpit", "kısayol adı");
                using (var f_ = new AnaForm()) k(f_.Text == "Kokpit", "pencere adı yalnız kısa ad");
                using (var f_ = new AnaForm())
                {
                    Ayar.Koy("tepsi", "1"); f_.chkTepsi.Checked = true; f_.Show(); Application.DoEvents();
                    f_.Close(); Application.DoEvents();
                    k(!f_.IsDisposed && !f_.Visible && f_.tepsi != null && f_.tepsi.Text == "Kokpit" && f_.tepsi.ContextMenuStrip.Items.Count == 2, "çarpı: saatin yanında çalışıyor");
                    bool bulundu = AnaForm.TepsidekiniGoster(true);
                    for (int i_ = 0; i_ < 40 && !f_.Visible; i_++) { Application.DoEvents(); Thread.Sleep(50); }
                    k(bulundu && f_.Visible && f_.tepsi == null && AnaForm.TepsidekiniGoster(false), "ikinci açılış aynı pencereyi getiriyor");
                    f_.WindowState = FormWindowState.Minimized; AnaForm.TepsidekiniGoster(true);
                    for (int i_ = 0; i_ < 40 && f_.WindowState == FormWindowState.Minimized; i_++) { Application.DoEvents(); Thread.Sleep(50); }
                    k(f_.WindowState != FormWindowState.Minimized, "küçültülmüş pencere geri geliyor");
                    f_.chkTepsi.Checked = false; f_.Close(); Application.DoEvents();
                    k(f_.IsDisposed && !AnaForm.TepsidekiniGoster(false), "kutu kapalıyken çarpı programı kapatıyor");
                    Ayar.Koy("tepsi", "");
                }
                var eskiAd_ = WindowsBaslat.Ad; WindowsBaslat.Ad = "Technoscope Kokpit Test";
                try
                {
                    WindowsBaslat.Ayarla(true); bool acildi = WindowsBaslat.Acik; WindowsBaslat.Ayarla(false);
                    k(acildi && !WindowsBaslat.Acik, "Windows ile başlat açılıp kapanıyor");
                }
                finally { WindowsBaslat.Ad = eskiAd_; }

                string lnk = Path.Combine(Path.GetTempPath(), "technoscope-toolbox-test-" + Guid.NewGuid().ToString("N") + ".lnk");
                try
                {
                    Kisayol.Olustur(Application.ExecutablePath, lnk);
                    k(File.Exists(lnk) && string.Equals(Kisayol.Hedef(lnk), Application.ExecutablePath, StringComparison.OrdinalIgnoreCase), "kısayol oluşturuluyor");
                }
                finally { try { File.Delete(lnk); } catch { } }

                // Kendi komutları
                AnaForm.KomutEkle("Deneme | 1", "notepad");
                var ks = AnaForm.KendiKomutlar();
                k(ks.Count == 1 && ks[0].Ad.ToString() == "Deneme | 1" && ks[0].Komut == "notepad", "kendi komutları saklanıyor");

                foreach (var kod in Dil.Kodlar)
                {
                    var kmd = Kilavuz.Md(kod);
                    var html = kmd == null ? "" : Kilavuz.Html(kmd);
                    var yok = new[] { "baslangic", "kurulum", "fav", "ses", "ag", "ekran", "sistem", "onarim", "klasor", "gizle", "yeni", "kendi", "ayarlar", "guncelleme" }.Where(x => !html.Contains("id=\"" + x + "\"")).ToList();
                    k(kmd != null && yok.Count == 0, "Kılavuz gömülü (" + kod + ") " + string.Join(",", yok));
                }

                // Arayüz: her sekme üç dilde ve iki temada kuruluyor, kart yazıları sığıyor
                var tasan = new List<string>();
                for (int dil = 0; dil < 3; dil++)
                    for (int t = 0; t < 2; t++)
                    {
                        Dil.K = dil; Tema.Koyu = t == 1;
                        using (var form = new AnaForm())
                            foreach (var s in AnaForm.TumSekmeler)
                            {
                                string hata = form.SekmeDene(s);
                                if (hata != null) k(false, "Sekme " + s + " (" + Dil.Kodlar[dil] + "): " + hata);
                            }
                        if (t == 0) tasan.AddRange(l.Where(x => !Kart.Sigar(x)).Select(x => Dil.Kodlar[dil] + ":" + x.Id));
                    }
                k(true, "Sekmeler kuruluyor");
                k(tasan.Count == 0, "Kart yazıları sığıyor " + string.Join(", ", tasan));
            }
            catch (Exception ex) { k(false, "İstisna: " + ex); }
            sb.AppendLine(ok ? "SONUC: BASARILI" : "SONUC: BASARISIZ");
            try { File.WriteAllText(dosya, sb.ToString(), Encoding.UTF8); } catch { }
            return ok ? 0 : 1;
        }

        // Web sitesi için ekran görüntüsü:  --ekran dosya.png tr|en|de acik|koyu [sekme] [onay penceresi gösterilecek araç]
        static int EkranGoruntusu(string[] a)
        {
            try
            {
                Dil.K = Math.Max(0, Array.IndexOf(Dil.Kodlar, a.Length > 2 ? a[2] : "tr"));
                Tema.Koyu = a.Length > 3 && a[3] == "koyu";
                Ayar.Kapali = true;
                Ayar.Koy("son", a.Length > 4 ? a[4] : "onarim");
                Ayar.Koy("fav", "mikrofon\nhoparlor\nagkart\naygit\nwindows");
                KlasorMenu.Ornek = new List<Klasor> { new Klasor { Ad = "Videos", Yol = @"D:\Videos", Simge = Path.Combine(Environment.SystemDirectory, "imageres.dll") + ",18" }, new Klasor { Ad = "Projects", Yol = @"D:\Projects" }, new Klasor { Ad = "Music", Yol = @"D:\Music" } };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var f = a.Length > 5 ? (Form)new Onay(Araclar.Liste.First(x => x.Id == a[5])) : new AnaForm())
                {
                    f.StartPosition = FormStartPosition.Manual; f.Location = new Point(0, 0); f.ShowInTaskbar = false;
                    f.Show();
                    for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(20); }
                    f.ActiveControl = null; f.Refresh(); Application.DoEvents();
                    using (var tum = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(tum, new Rectangle(Point.Empty, f.Size));
                        var ic = f.PointToScreen(Point.Empty);
                        using (var b = tum.Clone(new Rectangle(new Point(ic.X - f.Left, ic.Y - f.Top), f.ClientSize), tum.PixelFormat))
                            b.Save(a[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    f.Close();
                }
                return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex); return 1; }
        }
    }

    // ================= Kart ve küçük düğme =================
    class MiniDugme : Button
    {
        public string Simge; public bool Dolu; bool uzerinde;
        public MiniDugme()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(26, 26); Cursor = Cursors.Hand; Tag = "sabit";
        }
        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var kart = Parent as Kart;
            e.Graphics.Clear(kart != null ? kart.Zemin : Tema.Yuzey);
            var renk = uzerinde || Dolu ? (Tema.Koyu ? Color.FromArgb(255, 196, 77) : Color.FromArgb(196, 120, 0)) : Tema.Ikincil;
            using (var f = new Font(Kart.SimgeYazisi, 10.5f))
                TextRenderer.DrawText(e.Graphics, Simge, f, ClientRectangle, renk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (Focused && ShowFocusCues) using (var p = new Pen(Tema.Mavi)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
    }

    class Kart : Button
    {
        public const int G = 336, Yk = 70;
        static string simgeYazisi;
        public static string SimgeYazisi
        {
            get
            {
                if (simgeYazisi == null)
                    using (var f = new Font("Segoe Fluent Icons", 10f)) simgeYazisi = f.Name == "Segoe Fluent Icons" ? f.Name : "Segoe MDL2 Assets";
                return simgeYazisi;
            }
        }
        static Font AdYazisi { get { return new Font("Segoe UI Semibold", 10.5f); } }
        static Font AcikYazisi { get { return new Font("Segoe UI", 9f); } }

        readonly int simge; readonly string ad, acik; bool uzerinde, basili;
        public Bitmap Gorsel; // doluysa yazı tipi işareti yerine bu çizilir
        public bool Pasif, Vurgu; // Pasif: gizli girdi, soluk çizilir
        public int Dugmeler = 1; // sağ üstteki küçük düğme sayısı
        public Kart(int simge, string ad, string acik)
        {
            this.simge = simge; this.ad = ad; this.acik = acik;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(G, Yk); Cursor = Cursors.Hand; Tag = "sabit";
            Text = ad; AccessibleName = ad; AccessibleDescription = acik;
        }

        public static bool Sigar(Arac a)
        {
            using (var b = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(b))
            using (Font f1 = AdYazisi, f2 = AcikYazisi)
            {
                double k = g.DpiX / 96.0;
                return TextRenderer.MeasureText(g, a.Ad.ToString(), f1, Size.Empty, TextFormatFlags.NoPadding).Width / k <= G - 58 - 34
                    && TextRenderer.MeasureText(g, a.Acik.ToString(), f2, Size.Empty, TextFormatFlags.NoPadding).Width / k <= G - 58 - 10;
            }
        }

        static Color Soluk { get { return Tema.Koyu ? Color.FromArgb(125, 130, 138) : Color.FromArgb(140, 145, 153); } }

        public void Birak() { basili = false; uzerinde = false; Invalidate(true); }

        public Color Zemin
        {
            get
            {
                if (Tema.Koyu) return basili ? Color.FromArgb(30, 90, 160) : uzerinde ? Color.FromArgb(62, 67, 76) : Color.FromArgb(50, 54, 61);
                return basili ? Color.FromArgb(205, 226, 250) : uzerinde ? Color.FromArgb(228, 238, 250) : Color.FromArgb(242, 246, 251);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = ClientRectangle.Contains(PointToClient(MousePosition)); Invalidate(true); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { basili = true; Invalidate(true); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { basili = false; Invalidate(true); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; float k = Height / (float)Yk;
            g.Clear(Tema.Yuzey);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var yol = AnaForm.Yuvarlak(new Rectangle(0, 0, Width - 1, Height - 1), (int)(7 * k)))
            {
                using (var f = new SolidBrush(Pasif && !uzerinde ? Tema.Yuzey : Zemin)) g.FillPath(f, yol);
                bool odak = Focused && ShowFocusCues || Vurgu;
                using (var p = new Pen(odak ? Tema.Mavi : Pasif ? Color.FromArgb(128, 128, 134, 144) : Tema.Koyu ? Zemin : Color.FromArgb(214, 224, 236), odak ? 2f : 1f))
                {
                    if (Pasif && !odak) p.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                    g.DrawPath(p, yol);
                }
            }
            Func<float, int> o = x => (int)Math.Round(x * k);
            const TextFormatFlags b = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (Gorsel != null)
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(Gorsel, o(17), (Height - o(28)) / 2, o(28), o(28));
            }
            else using (var f = new Font(SimgeYazisi, 17f))
                TextRenderer.DrawText(g, char.ConvertFromUtf32(simge), f, new Rectangle(o(12), 0, o(38), Height), Pasif ? Soluk : Tema.Koyu ? Color.FromArgb(105, 180, 255) : Color.FromArgb(20, 110, 205), TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            using (var f = AdYazisi) TextRenderer.DrawText(g, ad, f, new Rectangle(o(58), o(13), Width - o(58 + 34 + 28 * (Dugmeler - 1)), o(24)), Pasif ? Soluk : Tema.Metin, b);
            using (var f = AcikYazisi) TextRenderer.DrawText(g, acik, f, new Rectangle(o(58), o(37), Width - o(58 + 10), o(20)), Pasif ? Soluk : Tema.Ikincil, b);
        }
    }

    // ================= Onay penceresi =================
    // "Vazgeç" seçili gelir: yanlışlıkla Enter'a basmak işlemi başlatmaz.
    class Onay : Form
    {
        public Onay(Arac a) : this(a.Ad.ToString(), a.Bilgi.ToString(), a.Uyari == null ? null : a.Uyari.ToString(), a.Adimlar != null, Dil.T("Başlat", "Start", "Starten")) { }

        public Onay(string baslik, string bilgi, string uyari, bool yonetici, string evet)
        {
            Text = baslik; Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96f, 96f);
            float k; using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
            int y = 18;
            Action<string, Font, Color?, int> ekle = (yazi, font, renk, bosluk) =>
            {
                int h = (int)Math.Ceiling(TextRenderer.MeasureText(yazi, font, new Size((int)(430 * k), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height / k) + 6;
                var l = new Label { Text = yazi, Font = font, Location = new Point(20, y), Size = new Size(440, h), UseMnemonic = false };
                if (renk.HasValue) { l.ForeColor = renk.Value; l.Tag = "renkli"; }
                Controls.Add(l); y += h + bosluk;
            };
            ekle(baslik, new Font("Segoe UI Semibold", 13f), null, 6);
            ekle(bilgi, Font, null, 8);
            if (!string.IsNullOrEmpty(uyari)) ekle(Dil.T("Dikkat: ", "Caution: ", "Achtung: ") + uyari, Font, Tema.Koyu ? Tema.Turuncu : Color.FromArgb(165, 85, 0), 8);
            if (yonetici) ekle(Dil.T("Windows yönetici izni soracak. Onarım ayrı bir pencerede çalışır.", "Windows will ask for administrator permission. The repair runs in its own window.", "Windows fragt nach Administratorrechten. Die Reparatur läuft in einem eigenen Fenster."), new Font("Segoe UI", 9f), Tema.Ikincil, 6);
            y += 8;
            var vazgec = new Button { Text = evet == null ? Dil.T("Tamam", "OK", "OK") : Dil.T("Vazgeç", "Cancel", "Abbrechen"), Size = new Size(110, 32), Location = new Point(350, y), DialogResult = DialogResult.Cancel, TabIndex = 0 };
            Controls.Add(vazgec);
            if (evet != null)
            {
                var b = new Button { Text = evet, Size = new Size(110, 32), Location = new Point(232, y), DialogResult = DialogResult.OK, Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(23, 105, 194), ForeColor = Color.White, TabIndex = 1 };
                b.FlatAppearance.BorderSize = 0;
                Controls.Add(b);
            }
            AcceptButton = vazgec; CancelButton = vazgec;
            ClientSize = new Size(480, y + 50);
            ActiveControl = vazgec;
            Tema.Uygula(this);
        }
    }

    class KomutForm : Form
    {
        public string Ad, Komut;
        public KomutForm()
        {
            Text = Dil.T("Komut ekle", "Add command", "Befehl hinzufügen"); Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96f, 96f); ClientSize = new Size(480, 216);
            var tAd = new TextBox { Location = new Point(20, 40), Width = 440, TabIndex = 0, AccessibleName = Dil.T("Ad", "Name", "Name") };
            var tKomut = new TextBox { Location = new Point(20, 104), Width = 440, TabIndex = 1, AccessibleName = Dil.T("Komut", "Command", "Befehl") };
            Controls.Add(new Label { Text = Dil.T("Ad", "Name", "Name"), Location = new Point(18, 16), AutoSize = true });
            Controls.Add(tAd);
            Controls.Add(new Label { Text = Dil.T("Komut (Win + R'ye yazdığınız gibi)", "Command (as you would type it in Win + R)", "Befehl (wie bei Win + R)"), Location = new Point(18, 80), AutoSize = true });
            Controls.Add(tKomut);
            var hata = new Label { Location = new Point(18, 136), Size = new Size(440, 22), ForeColor = Tema.Kirmizi, Tag = "renkli" };
            Controls.Add(hata);
            var ekle = new Button { Text = Dil.T("Ekle", "Add", "Hinzufügen"), Size = new Size(110, 32), Location = new Point(232, 166), TabIndex = 2 };
            var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), Size = new Size(110, 32), Location = new Point(350, 166), DialogResult = DialogResult.Cancel, TabIndex = 3 };
            ekle.Click += (o, e) =>
            {
                Ad = tAd.Text.Trim(); Komut = tKomut.Text.Trim();
                if (Ad == "" || Komut == "") { hata.Text = Dil.T("Ad ve komut boş olamaz.", "Name and command cannot be empty.", "Name und Befehl dürfen nicht leer sein."); return; }
                DialogResult = DialogResult.OK;
            };
            Controls.Add(ekle); Controls.Add(vazgec);
            AcceptButton = ekle; CancelButton = vazgec;
            Tema.Uygula(this);
        }
    }

    class AdForm : Form
    {
        public string Ad;
        public AdForm(string simdiki, bool bosOlabilir)
        {
            Text = Dil.T("Adını değiştir", "Rename", "Umbenennen"); Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96f, 96f); ClientSize = new Size(480, 156);
            var t = new TextBox { Location = new Point(20, 40), Width = 440, TabIndex = 0, Text = simdiki, MaxLength = 80, AccessibleName = Dil.T("Ad", "Name", "Name") };
            Controls.Add(new Label { Text = bosOlabilir ? Dil.T("Yeni ad (boş bırakırsanız Windows'un adı döner)", "New name (leave empty for the Windows name)", "Neuer Name (leer: Windows-Name)") : Dil.T("Yeni ad", "New name", "Neuer Name"), Location = new Point(18, 16), AutoSize = true });
            Controls.Add(t);
            var tamam = new Button { Text = Dil.T("Kaydet", "Save", "Speichern"), Size = new Size(110, 32), Location = new Point(232, 104), TabIndex = 1 };
            var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), Size = new Size(110, 32), Location = new Point(350, 104), DialogResult = DialogResult.Cancel, TabIndex = 2 };
            tamam.Click += (o, e) => { Ad = t.Text.Trim(); if (Ad != "" || bosOlabilir) DialogResult = DialogResult.OK; };
            Controls.Add(tamam); Controls.Add(vazgec);
            AcceptButton = tamam; CancelButton = vazgec;
            Tema.Uygula(this);
        }
    }

    class TurForm : Form
    {
        public string Uzanti, Ad, Sablon;
        public bool AdYazildi;
        public TurForm()
        {
            Text = Dil.T("Yeni listesine tür ekle", "Add a type to the New menu", "Typ zum Menü Neu hinzufügen"); Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96f, 96f); ClientSize = new Size(480, 290);
            var tUz = new TextBox { Location = new Point(20, 40), Width = 120, TabIndex = 0, AccessibleName = Dil.T("Uzantı", "Extension", "Endung") };
            var tAd = new TextBox { Location = new Point(20, 104), Width = 440, TabIndex = 1, AccessibleName = Dil.T("Ad", "Name", "Name") };
            var tSablon = new TextBox { Location = new Point(20, 168), Width = 330, TabIndex = 2, ReadOnly = true, AccessibleName = Dil.T("Şablon", "Template", "Vorlage") };
            var sec = new Button { Text = Dil.T("Seç…", "Browse…", "Wählen…"), Location = new Point(360, 165), Size = new Size(100, 30), TabIndex = 3 };
            Controls.Add(new Label { Text = Dil.T("Uzantı (örnek: md, ps1, bat)", "Extension (e.g. md, ps1, bat)", "Endung (z. B. md, ps1, bat)"), Location = new Point(18, 16), AutoSize = true });
            Controls.Add(new Label { Text = Dil.T("Menüde görünecek ad", "Name shown in the menu", "Name im Menü"), Location = new Point(18, 80), AutoSize = true });
            Controls.Add(new Label { Text = Dil.T("Şablon dosya (isteğe bağlı; yoksa boş dosya açılır)", "Template file (optional; otherwise an empty file)", "Vorlage (optional; sonst eine leere Datei)"), Location = new Point(18, 144), AutoSize = true });
            Controls.Add(tUz); Controls.Add(tAd); Controls.Add(tSablon); Controls.Add(sec);
            var hata = new Label { Location = new Point(18, 204), Size = new Size(440, 22), ForeColor = Tema.Kirmizi, Tag = "renkli" };
            Controls.Add(hata);
            sec.Click += (o, e) =>
            {
                using (var f = new OpenFileDialog { Title = Dil.T("Şablon olacak dosyayı seçin", "Choose the template file", "Vorlagendatei wählen") })
                    if (f.ShowDialog(this) == DialogResult.OK)
                    {
                        tSablon.Text = f.FileName;
                        if (tUz.Text.Trim() == "") tUz.Text = Path.GetExtension(f.FileName).TrimStart('.');
                    }
            };
            var ekle = new Button { Text = Dil.T("Ekle", "Add", "Hinzufügen"), Size = new Size(110, 32), Location = new Point(232, 240), TabIndex = 4 };
            var vazgec = new Button { Text = Dil.T("Vazgeç", "Cancel", "Abbrechen"), Size = new Size(110, 32), Location = new Point(350, 240), DialogResult = DialogResult.Cancel, TabIndex = 5 };
            ekle.Click += (o, e) =>
            {
                Uzanti = YeniMenu.Uzanti(tUz.Text); Ad = tAd.Text.Trim(); Sablon = tSablon.Text; AdYazildi = Ad != "";
                if (Uzanti == null) { hata.Text = Dil.T("Uzantıyı yazın (harf ve rakam, örnek: md).", "Type the extension (letters and digits, e.g. md).", "Endung eingeben (Buchstaben und Ziffern, z. B. md)."); return; }
                if (Ad == "") Ad = Uzanti.Substring(1).ToUpperInvariant() + " " + Dil.T("dosyası", "file", "Datei");
                DialogResult = DialogResult.OK;
            };
            Controls.Add(ekle); Controls.Add(vazgec);
            AcceptButton = ekle; CancelButton = vazgec;
            Tema.Uygula(this);
        }
    }

    // ================= Ana pencere =================
    class AnaForm : Form
    {
        static readonly Color Koyu = Tema.Baslik;
        static readonly Color AcikMavi = Color.FromArgb(150, 200, 255);

        internal static readonly string AyarDosyasi = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "WindowsToolbox.txt");
        public static string Baslik { get { return "Technoscope Windows Kokpit"; } }
        public static readonly string[] TumSekmeler = new[] { "fav" }.Concat(Araclar.Sekmeler).Concat(new[] { "klasor", "gizle", "yeni" }).ToArray();

        const string YouTubeAdres = "https://www.youtube.com/@Technoscope_Tv";
        const string InstagramAdres = "https://www.instagram.com/technoscope_tv/";
        const string FacebookAdres = "https://www.facebook.com/profile.php?id=61595733611951";
        const string GitHubAdres = "https://github.com/Technoscope-Tv/windows-toolbox";
        const string MailAdres = "info@technoscopetv.com";

        readonly Panel header, nav, icerik;
        readonly Label lblAltDurum;
        readonly Dictionary<string, Button> navDugmeleri = new Dictionary<string, Button>();
        readonly ToolTip ipucu = new ToolTip();
        Panel sayfa;
        internal CheckBox chkTepsi; CheckBox chkBaslat, chkSaat;
        readonly Panel onizlemeKutusu;
        bool uygulanacak; // gizlenen eklenti masaüstü yenilenince görünür
        string secili;
        bool temizleniyor, olceklendi;

        float olcek = 1f;
        public int SutunSayisi = 2;
        readonly List<KeyValuePair<Control, int>> sagdakiler = new List<KeyValuePair<Control, int>>();
        Control surumYazisi;

        protected override void OnLoad(EventArgs e)
        {
            Tema.Uygula(this); NavBoya(); base.OnLoad(e);
            using (var g = CreateGraphics()) olcek = g.DpiX / 96f;
            foreach (Control c in header.Controls) if (c.Left > 700 * olcek) sagdakiler.Add(new KeyValuePair<Control, int>(c, header.Width - c.Left));
            MinimumSize = Size; // küçültülünce hiçbir şey kesilmesin
            olceklendi = true;
            KayitliBoyutaGetir();
            if (Acilista) { Acilista = false; Opacity = 0; } // pencere görünüp kaybolmasın
        }

        void KayitliBoyutaGetir()
        {
            string b = Ayar.Al("boyut", "");
            if (b == "max") { WindowState = FormWindowState.Maximized; return; }
            var p = b.Split(',');
            int w, h;
            if (p.Length == 2 && int.TryParse(p[0], out w) && int.TryParse(p[1], out h)) ClientSize = new Size(Math.Max(w, ClientSize.Width), Math.Max(h, ClientSize.Height));
        }

        public static int Sutun(double genislik) { return Math.Max(2, (int)((genislik - 14) / (Kart.G + 10))); }

        // ---------- Saatin yanında ----------
        public static bool Acilista; // Windows açılışında saatin yanında başlanacak
        const string GosterAdi = @"Local\TechnoscopeWindowsKokpit_Goster";
        internal NotifyIcon tepsi; EventWaitHandle goster; System.Windows.Forms.Timer gosterSaat; bool cikiliyor;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TekKopya();
            if (Opacity == 0) { TepsiyeAl(); Opacity = 1; }
        }

        void TepsiyeAl()
        {
            Hide();
            if (tepsi != null) return;
            var menu = new ContextMenuStrip();
            menu.Items.Add(Dil.T("Programı aç", "Open", "Öffnen"), null, (o, e) => AnaGoster());
            menu.Items.Add(Dil.T("Çıkış", "Exit", "Beenden"), null, (o, e) => { cikiliyor = true; Close(); });
            tepsi = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = Kisayol.Ad, ContextMenuStrip = menu, Visible = true };
            tepsi.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) AnaGoster(); };
        }

        // Program açık olduğu sürece: yeniden açılırsa ikinci kopya çıkmaz, bu pencere gelir
        void TekKopya()
        {
            if (goster != null) return;
            goster = new EventWaitHandle(false, EventResetMode.AutoReset, GosterAdi);
            gosterSaat = new System.Windows.Forms.Timer { Interval = 300 };
            gosterSaat.Tick += (o, e) => { if (goster != null && goster.WaitOne(0)) AnaGoster(); };
            gosterSaat.Start();
        }

        void TekKopyaBitir()
        {
            if (gosterSaat != null) { gosterSaat.Dispose(); gosterSaat = null; }
            if (goster != null) { goster.Close(); goster = null; }
        }

        void TepsiKaldir()
        {
            if (tepsi == null) return;
            var menu = tepsi.ContextMenuStrip; tepsi.Visible = false; tepsi.Dispose(); tepsi = null;
            if (menu != null && IsHandleCreated && !IsDisposed) BeginInvoke((Action)menu.Dispose); // menü kendi tıklaması bitmeden atılmasın
        }

        void AnaGoster()
        {
            Show(); if (WindowState == FormWindowState.Minimized) ShowWindow(Handle, 9 /* SW_RESTORE: ekranı kaplıyorsa öyle döner */);
            Activate(); TepsiKaldir();
        }

        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int komut);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int surec);

        // Açık program varsa true; goster istenmişse onu öne getirir
        internal static bool TepsidekiniGoster(bool goster)
        {
            try { using (var h = EventWaitHandle.OpenExisting(GosterAdi)) { if (goster) { AllowSetForegroundWindow(-1); h.Set(); } return true; } }
            catch { return false; }
        }

        public void Yerlestir(Size alan)
        {
            Func<int, int> o = x => (int)Math.Round(x * olcek);
            header.Width = alan.Width;
            foreach (var s in sagdakiler) s.Key.Left = header.Width - s.Value;
            nav.Height = alan.Height - o(242);
            surumYazisi.Top = nav.Height - o(28);
            Duzen(alan);
            chkTepsi.Top = alan.Height - o(102); chkBaslat.Top = alan.Height - o(80); chkSaat.Top = alan.Height - o(58);
            lblAltDurum.SetBounds(lblAltDurum.Left, alan.Height - o(34), alan.Width - o(32), lblAltDurum.Height);
            int n = Sutun((alan.Width - icerik.Left - o(12) - 2) / olcek);
            if (n == SutunSayisi) return;
            SutunSayisi = n;
            if (secili != null) Goster(secili);
        }

        static bool Onizlemeli(string s) { return s == "klasor" || s == "gizle" || s == "yeni"; }

        // Ön izlemeli sekmelerde liste daralır, sağındaki kutu yerinde durur
        void Duzen(Size alan)
        {
            Func<int, int> o = x => (int)Math.Round(x * olcek);
            bool var_ = Onizlemeli(secili);
            int genis = alan.Width - icerik.Left - o(12), kutu = var_ ? o(Onizleme.Genislik + 30) : 0;
            icerik.Size = new Size(genis - kutu, alan.Height - o(242));
            onizlemeKutusu.SetBounds(icerik.Right, icerik.Top, kutu, icerik.Height);
            onizlemeKutusu.Visible = var_;
        }

        static List<string> YeniAcilan() { return Ayar.Al("yeniAcilan", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).ToList(); }
        static List<YeniOgesi> YeniListesi() { return YeniMenu.Suz(YeniMenu.Oku(), YeniMenu.Onbellek(), YeniAcilan()).Where(x => x.Gizli || !x.Yol.Equals(".lnk", StringComparison.OrdinalIgnoreCase)).ToList(); } // .lnk, menüdeki sabit "Kısayol" satırıdır

        void OnizlemeCiz()
        {
            foreach (var c in onizlemeKutusu.Controls.Cast<Control>().ToList()) c.Dispose();
            if (!Onizlemeli(secili)) return;
            List<Onizleme.Satir> satirlar;
            if (secili == "yeni")
            {
                satirlar = new List<Onizleme.Satir> { new Onizleme.Satir { Ad = Dil.T("Klasör", "Folder", "Ordner") }, new Onizleme.Satir { Ad = Dil.T("Kısayol", "Shortcut", "Verknüpfung") }, new Onizleme.Satir { Cizgi = true } };
                satirlar.AddRange(YeniListesi().Where(x => !x.Gizli).Select(x => new Onizleme.Satir { Ad = x.Ad }));
            }
            else
            {
                var ogeler = SagTik.Oku();
                satirlar = Onizleme.Olustur(KlasorMenu.Oku(), GercekMenu.Suz(ogeler, GercekMenu.Al(ogeler)));
            }
            var baslik = new Label { Text = secili == "yeni" ? Dil.T("Ön izleme: Yeni ›", "Preview: New ›", "Vorschau: Neu ›") : Dil.T("Ön izleme (yaklaşık)", "Preview (approximate)", "Vorschau (ungefähr)"), Location = new Point(6, 16), AutoSize = true, ForeColor = Tema.IkincilAcik };
            var resim = new Onizleme(satirlar) { Location = new Point(8, 48) };
            onizlemeKutusu.AutoScrollPosition = new Point(0, 0);
            onizlemeKutusu.Controls.Add(baslik); onizlemeKutusu.Controls.Add(resim);
            Tema.Boya(baslik);
            if (olceklendi && olcek != 1f) { baslik.Scale(new SizeF(olcek, olcek)); resim.Scale(new SizeF(olcek, olcek)); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (olceklendi && WindowState != FormWindowState.Minimized) Yerlestir(ClientSize);
        }

        public AnaForm()
        {
            string surum = Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
            Text = Kisayol.Ad; // görev çubuğu, üst çubuk, Alt+Tab: yalnız kısa ad
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            if (Program.SonKonum.HasValue) { StartPosition = FormStartPosition.Manual; Location = Program.SonKonum.Value; }
            else StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.Zemin;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(980, 780);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Başlık ----
            header = new Panel { Location = new Point(0, 0), Size = new Size(980, 118), BackColor = Koyu, Tag = "baslik" };
            Controls.Add(header);
            var pic = new PictureBox { Location = new Point(16, 11), Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Koyu };
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
                if (s != null) pic.Image = Image.FromStream(s);
            }
            catch { }
            header.Controls.Add(pic);
            var cmbDil = new ComboBox { Location = new Point(864, 12), Size = new Size(102, 24), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f) };
            cmbDil.Items.AddRange(Dil.Adlar);
            cmbDil.SelectedIndex = Dil.K;
            cmbDil.SelectedIndexChanged += (o, e) =>
            {
                if (cmbDil.SelectedIndex == Dil.K) return;
                Dil.K = cmbDil.SelectedIndex;
                YenidenAc();
            };
            header.Controls.Add(cmbDil);
            header.Controls.Add(Tema.Dugmesi(new Point(828, 12), YenidenAc));
            var btnYardim = new Button
            {
                Text = "?", Location = new Point(792, 12), Size = new Size(30, 24), Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Tema.Baslik, ForeColor = Color.White,
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TabStop = false
            };
            btnYardim.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            ipucu.SetToolTip(btnYardim, Dil.T("Bu sekmenin kılavuzu (F1)", "Manual for this tab (F1)", "Handbuch zu diesem Reiter (F1)"));
            btnYardim.Click += (o, e) => KilavuzForm.Goster(secili);
            header.Controls.Add(btnYardim);
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) { e.Handled = true; KilavuzForm.Goster(secili); } };
            SosyalEkle(header, 870);
            header.Controls.Add(new Label { Text = "Windows Kokpit", Location = new Point(126, 22), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 20f), BackColor = Koyu });
            header.Controls.Add(new Label { Text = Dil.T("Windows ayarları ve onarım araçları, tek tıkla", "Windows settings and repair tools, one click away", "Windows-Einstellungen und Reparatur mit einem Klick"), Location = new Point(129, 64), AutoSize = true, UseMnemonic = false, ForeColor = AcikMavi, Font = new Font("Segoe UI", 10.5f), BackColor = Koyu });
            var lblBy = new Label { Text = "by Kamil Özgen  ·  Technoscope  ·  v" + surum, Location = new Point(129, 86), AutoSize = true, ForeColor = Color.FromArgb(120, 140, 170), Font = new Font("Segoe UI", 9f), BackColor = Koyu };
            header.Controls.Add(lblBy);
            Guncelleme.Bagla(this, lblBy, () => temizleniyor, Baslik, Dil.T("Önce temizliğin bitmesini bekleyin.", "Please wait for the clean-up to finish.", "Bitte warten, bis die Bereinigung fertig ist."));

            // ---- Sol menü ----
            nav = new Panel { Location = new Point(12, 130), Size = new Size(220, 538), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(nav);
            int y = 10;
            Action<string, string> dugme = (s, yazi) =>
            {
                var b = new Button
                {
                    Text = "  " + yazi, Location = new Point(6, y), Size = new Size(206, 36), Tag = "sabit", FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.Hand, UseMnemonic = false
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (o, e) =>
                {
                    if (s == "manual") KilavuzForm.Goster(null);
                    else if (s == "kisayol") KisayolOlustur();
                    else Sec(s);
                };
                nav.Controls.Add(b);
                navDugmeleri[s] = b;
                y += 39;
            };
            // "gizle" ve "yeni" solda ayrı düğme değil, "Sağ Tık Menüsü" sayfasının bölümleri
            foreach (var s in TumSekmeler.Where(x => x != "gizle" && x != "yeni")) { dugme(s, Araclar.SekmeAdi(s)); if (s == "fav" || s == "onarim") y += 10; }
            y += 10;
            dugme("manual", "📖  " + Dil.T("Kılavuz", "Manual", "Handbuch"));
            dugme("kisayol", "📌  " + Dil.T("Masaüstüne kısayol", "Desktop shortcut", "Desktop-Verknüpfung"));
            ipucu.SetToolTip(navDugmeleri["kisayol"], Dil.T("Masaüstüne Kokpit adlı kısayol koyar", "Puts a shortcut named Kokpit on the desktop", "Legt eine Verknüpfung namens Kokpit auf den Desktop"));
            surumYazisi = new Label { Text = "technoscope · v" + surum, Location = new Point(12, 510), AutoSize = true, ForeColor = Tema.IkincilAcik, Font = new Font("Segoe UI", 8.5f) };
            nav.Controls.Add(surumYazisi);

            // ---- İçerik ----
            icerik = new Panel { Location = new Point(244, 130), Size = new Size(724, 538), BorderStyle = BorderStyle.FixedSingle, AutoScroll = true };
            Controls.Add(icerik);
            onizlemeKutusu = new Panel { Location = new Point(968, 130), Size = new Size(0, 538), AutoScroll = true, Visible = false };
            Controls.Add(onizlemeKutusu);

            lblAltDurum = new Label { Location = new Point(16, 746), Size = new Size(948, 22), ForeColor = Tema.IkincilAcik, UseMnemonic = false, AutoEllipsis = true };
            Controls.Add(lblAltDurum);

            chkTepsi = new CheckBox { Text = Dil.T("Çarpıya basınca kapanmasın, saatin yanında çalışsın", "Close button keeps it running next to the clock", "Schließen: neben der Uhr weiterlaufen"), Location = new Point(14, 678), AutoSize = true, Checked = Ayar.Al("tepsi", "") == "1" };
            chkTepsi.CheckedChanged += (o, e) => { Ayar.Koy("tepsi", chkTepsi.Checked ? "1" : "0"); Ayar.Kaydet(AyarDosyasi); };
            Controls.Add(chkTepsi);
            chkBaslat = new CheckBox { Text = Dil.T("Windows ile başlat", "Start with Windows", "Mit Windows starten"), Location = new Point(14, 700), AutoSize = true, Checked = WindowsBaslat.Acik };
            chkBaslat.CheckedChanged += (o, e) =>
            {
                try { WindowsBaslat.Ayarla(chkBaslat.Checked); }
                catch (Exception ex) { Durum(Dil.T("Ayarlanamadı: ", "Could not set: ", "Nicht möglich: ") + ex.Message); }
            };
            Controls.Add(chkBaslat);
            chkSaat = new CheckBox { Text = Dil.T("Windows açılışında saatin yanında başlasın", "At Windows start, stay next to the clock", "Beim Windows-Start neben der Uhr starten"), Location = new Point(14, 722), AutoSize = true, Checked = Ayar.Al("acilisTepsi", "") == "1" };
            chkSaat.CheckedChanged += (o, e) => { Ayar.Koy("acilisTepsi", chkSaat.Checked ? "1" : "0"); Ayar.Kaydet(AyarDosyasi); };
            Controls.Add(chkSaat);

            FormClosing += (o, e) =>
            {
                if (WindowState != FormWindowState.Minimized)
                    Ayar.Koy("boyut", WindowState == FormWindowState.Maximized ? "max" : (int)(ClientSize.Width) + "," + ClientSize.Height);
                Ayar.Kaydet(AyarDosyasi);
                // Yalnız çarpı: güncelleme (ApplicationExitCall), Windows kapanışı ve dil/tema için yeniden açma gerçekten kapatır
                if (e.CloseReason == CloseReason.UserClosing && chkTepsi.Checked && !cikiliyor && !Program.Yeniden) { e.Cancel = true; TepsiyeAl(); }
            };
            FormClosed += (o, e) => { TepsiKaldir(); TekKopyaBitir(); };

            string son = Ayar.Al("son", "ses");
            Sec(TumSekmeler.Contains(son) ? son : "ses");
        }

        void YenidenAc()
        {
            Ayar.Kaydet(AyarDosyasi);
            Program.Yeniden = true;
            Program.SonKonum = Location;
            BeginInvoke((Action)Close);
        }

        void NavBoya()
        {
            foreach (var kv in navDugmeleri)
            {
                bool s = kv.Key == secili || (kv.Key == "klasor" && Onizlemeli(secili));
                kv.Value.BackColor = s ? Tema.Secili : Tema.Yuzey;
                kv.Value.ForeColor = s ? Tema.SeciliMetin : Tema.Metin;
                kv.Value.FlatAppearance.MouseOverBackColor = s ? Tema.Secili : (Tema.Koyu ? Color.FromArgb(48, 52, 58) : Color.FromArgb(236, 241, 247));
                kv.Value.Font = new Font("Segoe UI", 10f, s ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        // ---------- Yıldızlar ve kendi komutları ----------
        static List<string> Favoriler() { return Ayar.Al("fav", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).ToList(); }

        internal static List<Arac> KendiKomutlar()
        {
            return Ayar.Al("komutlar", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split('\u001F')).Where(p => p.Length == 2)
                .Select(p => new Arac { Id = "kendi:" + p[1], Sekme = "kendi", Komut = p[1], Simge = 0xE756, Ad = new Yazi(p[0], p[0], p[0]), Acik = new Yazi(p[1], p[1], p[1]), Kendi = true }).ToList();
        }
        static void KomutlariYaz(IEnumerable<Arac> l) { Ayar.Koy("komutlar", string.Join("\n", l.Select(a => a.Ad + "\u001F" + a.Komut))); }
        static string Temiz(string s) { return Regex.Replace(s, @"[\u0000-\u001F]", " ").Trim(); }
        internal static void KomutEkle(string ad, string komut)
        {
            ad = Temiz(ad); komut = Temiz(komut);
            KomutlariYaz(KendiKomutlar().Concat(new[] { new Arac { Ad = new Yazi(ad, ad, ad), Komut = komut } }));
        }

        void KisayolOlustur()
        {
            try
            {
                Kisayol.Olustur(Application.ExecutablePath, Kisayol.Yol);
                Kisayol.EskiAdiSil();
                Durum(Dil.T("Masaüstüne Kokpit kısayolu oluşturuldu.", "The Kokpit shortcut was created on the desktop.", "Die Verknüpfung Kokpit wurde auf dem Desktop erstellt."));
            }
            catch (Exception e) { Durum(Dil.T("Kısayol oluşturulamadı: ", "The shortcut could not be created: ", "Verknüpfung konnte nicht erstellt werden: ") + e.Message); }
        }

        // ---------- Sağ tık klasörleri ----------
        void KlasorEkle()
        {
            using (var f = new FolderBrowserDialog { ShowNewFolderButton = false, Description = Dil.T("Sağ tık menüsüne eklenecek klasörü seçin", "Choose the folder to add to the right-click menu", "Ordner für das Rechtsklick-Menü wählen") })
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                if (!Directory.Exists(f.SelectedPath)) { Durum(Dil.T("Bu seçim gerçek bir klasör değil.", "That selection is not a real folder.", "Diese Auswahl ist kein echter Ordner.")); return; }
                MenuyeEkle(f.SelectedPath, KlasorMenu.VarsayilanAd(f.SelectedPath));
            }
        }

        void DosyaEkle()
        {
            // Kısayol seçilirse kendisi eklenir (içindeki parametreler korunur)
            using (var f = new OpenFileDialog { DereferenceLinks = false, Title = Dil.T("Sağ tık menüsüne eklenecek dosyayı seçin", "Choose the file to add to the right-click menu", "Datei für das Rechtsklick-Menü wählen"), Filter = Dil.T("Tüm dosyalar", "All files", "Alle Dateien") + "|*.*" })
                if (f.ShowDialog(this) == DialogResult.OK) MenuyeEkle(f.FileName, KlasorMenu.VarsayilanAd(f.FileName));
        }

        void MenuyeEkle(string yol, string ad)
        {
            try
            {
                var l = KlasorMenu.Oku();
                if (l.Any(k => string.Equals(k.Yol, yol, StringComparison.OrdinalIgnoreCase))) { Durum(Dil.T("Bu zaten menüde.", "This is already in the menu.", "Das ist schon im Menü.")); return; }
                if (l.Count >= KlasorMenu.EnCok) { Durum(Dil.T("Menü dolu (en fazla 16).", "The menu is full (16 at most).", "Das Menü ist voll (höchstens 16).")); return; }
                l.Add(new Klasor { Ad = ad, Yol = yol, Simge = Simgeler.Varsayilan(yol, Simgeler.Depo) });
                KlasorMenu.Yaz(l);
                Durum(Dil.T("Eklendi. Masaüstünde sağ tıklayın.", "Added. Right-click the desktop.", "Hinzugefügt. Rechtsklick auf den Desktop."));
            }
            catch (Exception e) { Durum(Dil.T("Eklenemedi: ", "Could not add: ", "Hinzufügen fehlgeschlagen: ") + e.Message); }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        void SimgeMenusu(Klasor k, Control yanina)
        {
            var m = new ContextMenuStrip();
            m.Items.Add(Dil.T("Windows simgelerinden seç…", "Choose from Windows icons…", "Aus Windows-Symbolen wählen…"), null, (o, e) => SimgeSec(k, () => Simgeler.WindowsPenceresi(Handle)));
            m.Items.Add(Dil.T("Dosyadan seç (PNG, JPG, ICO, EXE, DLL)…", "Choose a file (PNG, JPG, ICO, EXE, DLL)…", "Datei wählen (PNG, JPG, ICO, EXE, DLL)…"), null, (o, e) => SimgeSec(k, DosyadanSimge));
            m.Items.Add(Dil.T("Kendi simgesine dön", "Back to its own icon", "Zurück zum eigenen Symbol"), null, (o, e) => SimgeSec(k, () => Simgeler.Varsayilan(k.Yol, Simgeler.Depo)));
            m.Show(yanina, new Point(0, yanina.Height));
        }

        string DosyadanSimge()
        {
            using (var f = new OpenFileDialog { Title = Dil.T("Simge olacak dosyayı seçin", "Choose the file to use as the icon", "Datei für das Symbol wählen"), Filter = Dil.T("Resim ve simge", "Pictures and icons", "Bilder und Symbole") + "|*.png;*.jpg;*.jpeg;*.bmp;*.ico;*.exe;*.dll" })
            {
                if (f.ShowDialog(this) != DialogResult.OK) return null;
                return f.FileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? Simgeler.WindowsPenceresi(Handle, f.FileName) : Simgeler.Dosyadan(f.FileName, Simgeler.Depo);
            }
        }

        void SimgeSec(Klasor k, Func<string> sec)
        {
            try
            {
                string simge = sec();
                if (simge == null) return;
                var l = KlasorMenu.Oku();
                foreach (var x in l.Where(x => string.Equals(x.Yol, k.Yol, StringComparison.OrdinalIgnoreCase))) x.Simge = simge;
                KlasorMenu.Yaz(l);
                Durum(Dil.T("Simge değişti.", "The icon was changed.", "Das Symbol wurde geändert."));
            }
            catch (Exception e) { Durum(Dil.T("Simge alınamadı: ", "Could not use that icon: ", "Symbol konnte nicht übernommen werden: ") + e.Message); }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        void KlasorAdlandir(Klasor k)
        {
            using (var f = new AdForm(k.Ad, false))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var l = KlasorMenu.Oku();
                    foreach (var x in l.Where(x => string.Equals(x.Yol, k.Yol, StringComparison.OrdinalIgnoreCase))) x.Ad = f.Ad;
                    KlasorMenu.Yaz(l);
                    Durum(Dil.T("Ad değişti.", "Renamed.", "Umbenannt."));
                }
                catch (Exception e) { Durum(Dil.T("Ad değiştirilemedi: ", "Could not rename: ", "Umbenennen fehlgeschlagen: ") + e.Message); }
            }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        void YeniAdlandir(YeniOgesi oge)
        {
            using (var f = new AdForm(oge.Ad, true))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (!YeniMenu.AdVer(oge.Yol, f.Ad, Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine))
                        Durum(f.Ad == "" ? Dil.T("Zaten Windows'un kendi adında.", "It already has the Windows name.", "Es hat schon den Windows-Namen.") : Dil.T("Bu türün adı değiştirilemiyor.", "This type cannot be renamed.", "Dieser Typ lässt sich nicht umbenennen."));
                    else
                    {
                        YeniAcildi(oge.Yol);
                        uygulanacak = true;
                        Durum(Dil.T("Ad değişti. Sağ tıkta eski ad kalırsa en üstteki \"Masaüstünü yenile\"ye basın.", "Renamed. If the menu keeps the old name, press \"Refresh the desktop\" at the top.", "Umbenannt. Bleibt der alte Name, oben \"Desktop neu laden\" drücken."));
                    }
                }
                catch (Exception e) { Durum(Dil.T("Ad değiştirilemedi: ", "Could not rename: ", "Umbenennen fehlgeschlagen: ") + e.Message); }
            }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        // Kartı tutup başka bir kartın üstüne bırakınca o sıraya geçer
        void Surukle(Kart kart, Klasor k)
        {
            Point ilk = Point.Empty; bool basildi = false;
            kart.MouseDown += (o, e) => { basildi = e.Button == MouseButtons.Left; ilk = e.Location; };
            kart.MouseUp += (o, e) => basildi = false;
            kart.MouseMove += (o, e) =>
            {
                var d = SystemInformation.DragSize;
                if (!basildi || e.Button != MouseButtons.Left || (Math.Abs(e.X - ilk.X) < d.Width && Math.Abs(e.Y - ilk.Y) < d.Height)) return;
                basildi = false;
                kart.DoDragDrop(new SurukleVerisi { Yol = k.Yol }, DragDropEffects.Move);
                if (!kart.IsDisposed) kart.Birak();
            };
            Action<bool> vurgu = v => { kart.Vurgu = v; kart.Invalidate(true); };
            DragEventHandler gir = (o, e) =>
            {
                var v = e.Data.GetData(typeof(SurukleVerisi)) as SurukleVerisi;
                bool olur = v != null && v.Yol != k.Yol;
                e.Effect = olur ? DragDropEffects.Move : DragDropEffects.None;
                if (olur) vurgu(true);
            };
            DragEventHandler birak = (o, e) =>
            {
                var v = e.Data.GetData(typeof(SurukleVerisi)) as SurukleVerisi;
                if (v != null) BeginInvoke((Action)(() => KlasorTasi(v.Yol, k.Yol)));
            };
            foreach (var c in new Control[] { kart }.Concat(kart.Controls.Cast<Control>()))
            {
                c.AllowDrop = true; c.DragEnter += gir; c.DragDrop += birak; c.DragLeave += (o, e) => vurgu(false);
            }
        }

        class SurukleVerisi { public string Yol; }

        // Sürüklenen girdi, bırakıldığı girdinin yerini alır; aradakiler kayar
        public static bool SiraTasi(List<Klasor> l, string yol, string hedefYol)
        {
            int i = l.FindIndex(x => string.Equals(x.Yol, yol, StringComparison.OrdinalIgnoreCase));
            int j = l.FindIndex(x => string.Equals(x.Yol, hedefYol, StringComparison.OrdinalIgnoreCase));
            if (i < 0 || j < 0 || i == j) return false;
            var t = l[i]; l.RemoveAt(i); l.Insert(j, t);
            return true;
        }

        void KlasorTasi(string yol, string hedefYol)
        {
            try
            {
                var l = KlasorMenu.Oku();
                if (!SiraTasi(l, yol, hedefYol)) return;
                KlasorMenu.Yaz(l);
                Durum(Dil.T("Sıra değişti.", "Order changed.", "Reihenfolge geändert."));
                Goster(secili);
            }
            catch (Exception e) { Durum(Dil.T("Sıra değiştirilemedi: ", "Could not change the order: ", "Reihenfolge nicht geändert: ") + e.Message); }
        }

        void KlasorSil(Klasor k)
        {
            try
            {
                var l = KlasorMenu.Oku();
                l.RemoveAll(x => string.Equals(x.Yol, k.Yol, StringComparison.OrdinalIgnoreCase));
                KlasorMenu.Yaz(l);
                Durum(Dil.T("Menüden çıkarıldı. Kendisi silinmedi.", "Removed from the menu. The item itself was not deleted.", "Aus dem Menü entfernt. Das Element selbst wurde nicht gelöscht."));
            }
            catch (Exception e) { Durum(Dil.T("Çıkarılamadı: ", "Could not remove: ", "Entfernen fehlgeschlagen: ") + e.Message); }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        static void YeniAcildi(string yol)
        {
            var acilan = YeniAcilan();
            if (!acilan.Contains(yol)) { acilan.Add(yol); Ayar.Koy("yeniAcilan", string.Join("\n", acilan)); Ayar.Kaydet(AyarDosyasi); }
        }

        void TurEkle()
        {
            using (var f = new TurForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var var_ = YeniMenu.Oku().FirstOrDefault(x => x.Yol.Split('\\')[0].Equals(f.Uzanti, StringComparison.OrdinalIgnoreCase));
                    if (var_ != null)
                    {
                        YeniAcildi(var_.Yol);
                        Durum(var_.Gizli ? Dil.T("Bu tür gizliler arasında; göstermek için kartına tıklayın.", "This type is among the hidden ones; click its card to show it.", "Dieser Typ ist ausgeblendet; Klick auf die Karte zeigt ihn.")
                                         : Dil.T("Bu tür zaten listede.", "This type is already in the list.", "Dieser Typ ist schon in der Liste."));
                    }
                    else
                    {
                        YeniMenu.TurEkle(f.Uzanti, f.Ad, f.Sablon, Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine,
                            Path.Combine(Path.GetDirectoryName(AyarDosyasi), "Sablonlar"));
                        if (f.AdYazildi) YeniMenu.AdVer(f.Uzanti, f.Ad, Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine);
                        YeniAcildi(f.Uzanti);
                        uygulanacak = true;
                        Durum(Dil.T("Eklendi. Sağ tıkta görünmezse en üstteki \"Masaüstünü yenile\"ye basın.", "Added. If it is not in the menu, press \"Refresh the desktop\" at the top.", "Hinzugefügt. Fehlt es im Menü, oben \"Desktop neu laden\" drücken."));
                    }
                }
                catch (Exception e) { Durum(Dil.T("Eklenemedi: ", "Could not add: ", "Hinzufügen fehlgeschlagen: ") + e.Message); }
            }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        void TurSil(YeniOgesi oge)
        {
            try
            {
                YeniMenu.AdVer(oge.Yol, "", Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine);
                YeniMenu.TurSil(oge.Yol, Microsoft.Win32.Registry.CurrentUser);
                Durum(Dil.T("Silindi.", "Deleted.", "Gelöscht."));
            }
            catch (Exception e) { Durum(Dil.T("Silinemedi: ", "Could not delete: ", "Löschen fehlgeschlagen: ") + e.Message); }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        async void YeniDegistir(YeniOgesi oge)
        {
            bool gizle = !oge.Gizli;
            try
            {
                if (oge.Yonetici)
                {
                    var islem = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--yeni " + (gizle ? "gizle" : "goster") + " \"" + oge.Yol + "\"") { UseShellExecute = true, Verb = "runas" });
                    await Task.Run(() => islem.WaitForExit());
                    if (islem.ExitCode != 0) { Durum(Dil.T("Windows bu satırın değiştirilmesine izin vermedi.", "Windows did not allow this line to be changed.", "Windows hat die Änderung dieser Zeile nicht erlaubt.")); return; }
                }
                else YeniMenu.Tasi(Microsoft.Win32.Registry.CurrentUser, oge.Yol, gizle);
                if (!gizle) YeniAcildi(oge.Yol);
                Durum(string.Format(gizle ? Dil.T("{0} gizlendi.", "{0} is hidden.", "{0} ist ausgeblendet.") : Dil.T("{0} artık görünüyor.", "{0} is shown again.", "{0} ist wieder sichtbar."), oge.Ad) + " " +
                      Dil.T("Görmek için masaüstünü yenileyin.", "Refresh the desktop to see it.", "Zum Anzeigen den Desktop neu laden."));
                Goster(secili);
            }
            catch (Win32Exception) { Durum(Dil.T("İzin verilmedi, hiçbir şey yapılmadı.", "Permission was not given, nothing was done.", "Keine Berechtigung erteilt, es wurde nichts getan.")); }
            catch (Exception e) { Durum(Dil.T("Değiştirilemedi: ", "Could not change: ", "Ändern fehlgeschlagen: ") + e.Message); }
        }

        void Degistir(MenuOgesi oge)
        {
            try
            {
                SagTik.Gizle(oge, !oge.Gizli);
                GercekMenu.Unut();
                if (oge.Eklenti) uygulanacak = true;
                Durum(string.Format(oge.Gizli ? Dil.T("{0} artık görünüyor.", "{0} is shown again.", "{0} ist wieder sichtbar.") : Dil.T("{0} gizlendi.", "{0} is hidden.", "{0} ist ausgeblendet."), oge.Ad) +
                      (oge.Eklenti ? " " + Dil.T("Sağ tıkta görmek için en üstteki \"Masaüstünü yenile\"ye basın.", "Press \"Refresh the desktop\" at the top to see it.", "Zum Anzeigen oben \"Desktop neu laden\" drücken.") : ""));
            }
            catch (Exception e) { Durum(Dil.T("Değiştirilemedi: ", "Could not change: ", "Ändern fehlgeschlagen: ") + e.Message); }
            BeginInvoke((Action)(() => Goster(secili)));
        }

        // ---------- Sekmeler ----------
        Panel Kur(string s)
        {
            bool onizlemeli = Onizlemeli(s);
            int sutun = onizlemeli ? Math.Max(1, SutunSayisi - 1) : SutunSayisi; // sağda ön izlemeye yer
            var p = new Panel { Location = new Point(0, 0), Width = (onizlemeli ? 8 : 14) + sutun * (Kart.G + 10) };
            p.Controls.Add(new Label { Text = Araclar.SekmeAdi(onizlemeli ? "klasor" : s).Replace("★  ", ""), Location = new Point(11, 12), AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI Semibold", 12f) });
            var fav = Favoriler();
            var kendi = KendiKomutlar();
            var liste = s == "fav" ? fav.Select(f => Araclar.Liste.FirstOrDefault(a => a.Id == f)).Where(a => a != null).Concat(kendi).ToList() : Araclar.Liste.Where(a => a.Sekme == s).ToList();
            int n = 0;
            int kaydir = 0; // bölüm düğmeleri ve başlıkları için boşluk
            if (onizlemeli)
            {
                int bx = 14;
                foreach (var b_ in new[] { new[] { "klasor", Dil.T("Eklediklerim", "Added by me", "Von mir") }, new[] { "gizle", Dil.T("Görünenler", "Shown", "Sichtbar") }, new[] { "yeni", Dil.T("Yeni listesi", "\"New\" list", "Liste \"Neu\"") } })
                {
                    string hedef = b_[0]; bool acikSekme = hedef == s;
                    var bd = new Button
                    {
                        Text = b_[1], Location = new Point(bx, 44), Size = new Size(108, 30), Tag = "sabit", FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseMnemonic = false,
                        BackColor = acikSekme ? Tema.Secili : Tema.Yuzey, ForeColor = acikSekme ? Tema.SeciliMetin : Tema.Metin,
                        Font = new Font("Segoe UI", 9.5f, acikSekme ? FontStyle.Bold : FontStyle.Regular)
                    };
                    bd.FlatAppearance.BorderColor = acikSekme ? Tema.Mavi : Color.Gray;
                    bd.Click += (o, e) => BeginInvoke((Action)(() => Sec(hedef)));
                    p.Controls.Add(bd);
                    bx += 114;
                }
                kaydir = 40;
            }
            Func<Point> yer = () => { var q = new Point(14 + (n % sutun) * (Kart.G + 10), 48 + kaydir + (n / sutun) * (Kart.Yk + 8)); n++; return q; };
            foreach (var a in liste)
            {
                var arac = a;
                var kart = new Kart(a.Simge, a.Ad.ToString(), a.Acik.ToString()) { Location = yer() };
                if (a.Komut != null) ipucu.SetToolTip(kart, a.Komut);
                kart.Click += (o, e) => Bas(arac);
                bool yildizli = fav.Contains(a.Id);
                var y = new MiniDugme { Simge = char.ConvertFromUtf32(yildizli ? 0xE735 : 0xE734), Dolu = yildizli, Location = new Point(Kart.G - 32, 6) };
                y.AccessibleName = (yildizli ? Dil.T("Yıldızı kaldır: ", "Remove star: ", "Stern entfernen: ") : Dil.T("Yıldızla: ", "Add star: ", "Mit Stern markieren: ")) + a.Ad;
                y.Text = y.AccessibleName;
                ipucu.SetToolTip(y, yildizli ? Dil.T("Sık kullanılanlardan çıkar", "Remove from favourites", "Aus Favoriten entfernen") : Dil.T("Sık kullanılanlara ekle", "Add to favourites", "Zu Favoriten hinzufügen"));
                y.Click += (o, e) => { var f = Favoriler(); if (!f.Remove(arac.Id)) f.Add(arac.Id); Ayar.Koy("fav", string.Join("\n", f)); Degisti(); };
                if (!a.Kendi) kart.Controls.Add(y); // kendi komutu zaten Sık Kullanılan'dadır
                if (a.Kendi)
                {
                    var sil = new MiniDugme { Simge = char.ConvertFromUtf32(0xE74D), Location = new Point(Kart.G - 32, 6), AccessibleName = Dil.T("Sil: ", "Delete: ", "Löschen: ") + a.Ad };
                    sil.Text = sil.AccessibleName;
                    ipucu.SetToolTip(sil, Dil.T("Listeden sil", "Remove from the list", "Aus der Liste löschen"));
                    sil.Click += (o, e) => KomutSil(arac);
                    kart.Controls.Add(sil);
                }
                p.Controls.Add(kart);
            }
            if (s == "gizle" || s == "yeni")
            {
                Action<string> bolum = t =>
                {
                    n += (sutun - n % sutun) % sutun;
                    p.Controls.Add(new Label { Text = t, Location = new Point(11, 48 + kaydir + n / sutun * (Kart.Yk + 8) + 2), AutoSize = true, Font = new Font("Segoe UI Semibold", 11f) });
                    kaydir += 30;
                };
                var yenile = new Kart(0xE72C, Dil.T("Masaüstünü yenile", "Refresh the desktop", "Desktop neu laden"),
                    uygulanacak ? Dil.T("Değişikliği görmek için tıklayın", "Click to see your change", "Klick zeigt die Änderung") : Dil.T("Eklenti değişiklikleri için", "Needed for add-on changes", "Nötig nach Add-on-Änderungen")) { Location = yer(), Vurgu = uygulanacak };
                yenile.Click += (o, e) => Bas(Araclar.Liste.First(x => x.Id == "masaustu"));
                p.Controls.Add(yenile);
                Func<int, string> gorunen = x => Dil.T("Görünenler", "Shown", "Sichtbar") + " (" + x + ")", gizliler = x => Dil.T("Gizliler", "Hidden", "Ausgeblendet") + " (" + x + ")";
                Action<MenuOgesi> kartEkle = og =>
                {
                    var kart = new Kart(og.Gizli ? 0xED1A : 0xE7B3, og.Ad, og.Gizli ? Dil.T("Gizli · göstermek için tıklayın", "Hidden · click to show", "Ausgeblendet · Klick zeigt")
                        : string.IsNullOrEmpty(og.Ekler) ? Dil.T("Görünüyor · gizlemek için tıklayın", "Shown · click to hide", "Sichtbar · Klick blendet aus")
                        : Dil.T("Menüde: ", "In the menu: ", "Im Menü: ") + og.Ekler) { Location = yer(), Pasif = og.Gizli };
                    ipucu.SetToolTip(kart, og.Ad + (string.IsNullOrEmpty(og.Ekler) ? "" : "\n" + og.Ekler));
                    kart.Click += (o, e) => Degistir(og);
                    p.Controls.Add(kart);
                };
                Action<YeniOgesi> yeniEkle = yo =>
                {
                    string tur = yo.Yol.Split('\\')[0];
                    var kart = new Kart(yo.Gizli ? 0xED1A : 0xE7C3, yo.Ad, tur + " · " + (yo.Gizli ? Dil.T("gizli, göster", "hidden, show", "ausgeblendet, zeigen") : Dil.T("görünüyor, gizle", "shown, hide", "sichtbar, ausblenden"))) { Location = yer(), Pasif = yo.Gizli };
                    ipucu.SetToolTip(kart, yo.Ad + " (" + tur + ")" + (yo.Yonetici ? " · " + Dil.T("yönetici izni ister", "needs administrator permission", "braucht Administratorrechte") : ""));
                    kart.Click += (o, e) => YeniDegistir(yo);
                    var adla = new MiniDugme { Simge = char.ConvertFromUtf32(0xE70F), Location = new Point(Kart.G - (yo.Bizim ? 60 : 32), 6), AccessibleName = Dil.T("Adını değiştir: ", "Rename: ", "Umbenennen: ") + yo.Ad };
                    adla.Text = adla.AccessibleName;
                    ipucu.SetToolTip(adla, Dil.T("Menüde görünecek adı siz verin", "Give it your own name in the menu", "Eigenen Namen im Menü vergeben"));
                    adla.Click += (o, e) => YeniAdlandir(yo);
                    kart.Controls.Add(adla);
                    kart.Dugmeler = yo.Bizim ? 2 : 1;
                    if (yo.Bizim)
                    {
                        var sil = new MiniDugme { Simge = char.ConvertFromUtf32(0xE74D), Location = new Point(Kart.G - 32, 6), AccessibleName = Dil.T("Listeden sil: ", "Delete from the list: ", "Aus der Liste löschen: ") + yo.Ad };
                        sil.Text = sil.AccessibleName;
                        ipucu.SetToolTip(sil, Dil.T("Eklediğiniz türü listeden siler (dosyalarınıza dokunmaz)", "Removes the type you added (your files are not touched)", "Entfernt den hinzugefügten Typ (Ihre Dateien bleiben)"));
                        sil.Click += (o, e) => TurSil(yo);
                        kart.Controls.Add(sil);
                    }
                    p.Controls.Add(kart);
                };
                if (s == "gizle")
                {
                    var ogeler = SagTik.Oku();
                    ogeler = GercekMenu.Suz(ogeler, GercekMenu.Al(ogeler));
                    var acik = ogeler.Where(x => !x.Gizli).ToList(); var kapali = ogeler.Where(x => x.Gizli).ToList();
                    bolum(gorunen(acik.Count)); acik.ForEach(kartEkle);
                    if (kapali.Count > 0) { bolum(gizliler(kapali.Count)); kapali.ForEach(kartEkle); }
                }
                else
                {
                    var ekle = new Kart(0xE710, Dil.T("Tür ekle", "Add type", "Typ hinzufügen"), Dil.T("Yeni menüsüne kendinizinkini koyun", "Put your own into the New menu", "Eigenen ins Menü Neu legen")) { Location = yer() };
                    ekle.Click += (o, e) => TurEkle();
                    p.Controls.Add(ekle);
                    var yeniler = YeniListesi(); var yAcik = yeniler.Where(x => !x.Gizli).ToList(); var yKapali = yeniler.Where(x => x.Gizli).ToList();
                    bolum(gorunen(yAcik.Count)); yAcik.ForEach(yeniEkle);
                    if (yKapali.Count > 0) { bolum(gizliler(yKapali.Count)); yKapali.ForEach(yeniEkle); }
                }
                p.Controls.Add(new Label
                {
                    Text = s == "yeni" ? Dil.T("Klasör ve Kısayol satırları Windows'undur, kaldırılamaz. Gizlemek hiçbir programı silmez; çoğu satır için Windows yönetici izni sorar.",
                                 "Folder and Shortcut belong to Windows and cannot be removed. Hiding removes no program; Windows asks for administrator permission for most lines.",
                                 "Ordner und Verknüpfung gehören zu Windows. Ausblenden löscht kein Programm; für die meisten Zeilen fragt Windows nach Administratorrechten.")
                        : Dil.T("Gizlemek hiçbir programı silmez; istediğiniz an geri açarsınız. Görünüm, Sırala, Yenile ve Yapıştır Windows'un kendisinindir, kaldırılamaz.\nBir program eklentisini gizlemek onu dosyaların sağ tık menüsünden de kaldırır.",
                                 "Hiding removes no program and can be undone at any time. View, Sort by, Refresh and Paste belong to Windows and cannot be removed.\nHiding a program add-on also removes it from the right-click menu of files.",
                                 "Ausblenden löscht kein Programm und lässt sich jederzeit zurücknehmen. Ansicht, Sortieren, Aktualisieren und Einfügen gehören zu Windows.\nEin ausgeblendetes Add-on verschwindet auch aus dem Rechtsklick-Menü von Dateien."),
                    Location = new Point(14, 48 + kaydir + (n + sutun - 1) / sutun * (Kart.Yk + 8) + 6), AutoSize = true, MaximumSize = new Size(sutun * (Kart.G + 10) - 10, 0), ForeColor = Tema.IkincilAcik, UseMnemonic = false
                });
            }
            if (s == "klasor")
            {
                var klasorler = KlasorMenu.Oku();
                foreach (var k in klasorler)
                {
                    var klasor = k;
                    var kart = new Kart(0xE8B7, k.Ad, k.Yol) { Location = yer(), Gorsel = Simgeler.Resim(k.Simge) };
                    var degistir = new MiniDugme { Simge = char.ConvertFromUtf32(0xEB9F), Location = new Point(Kart.G - 60, 6), AccessibleName = Dil.T("Simge seç: ", "Choose icon: ", "Symbol wählen: ") + k.Ad };
                    degistir.Text = degistir.AccessibleName;
                    ipucu.SetToolTip(degistir, Dil.T("Simgeyi değiştir", "Change the icon", "Symbol ändern"));
                    var secilen = k;
                    degistir.Click += (o, e) => SimgeMenusu(secilen, degistir);
                    kart.Controls.Add(degistir);
                    var adla = new MiniDugme { Simge = char.ConvertFromUtf32(0xE70F), Location = new Point(Kart.G - 88, 6), AccessibleName = Dil.T("Adını değiştir: ", "Rename: ", "Umbenennen: ") + k.Ad };
                    adla.Text = adla.AccessibleName;
                    ipucu.SetToolTip(adla, Dil.T("Menüde görünecek adı siz verin", "Give it your own name in the menu", "Eigenen Namen im Menü vergeben"));
                    adla.Click += (o, e) => KlasorAdlandir(klasor);
                    kart.Controls.Add(adla);
                    kart.Dugmeler = 3;
                    Surukle(kart, k);
                    ipucu.SetToolTip(kart, k.Yol);
                    kart.Click += (o, e) => Ac(klasor.Yol);
                    var sil = new MiniDugme { Simge = char.ConvertFromUtf32(0xE74D), Location = new Point(Kart.G - 32, 6), AccessibleName = Dil.T("Menüden çıkar: ", "Remove from menu: ", "Aus Menü entfernen: ") + k.Ad };
                    sil.Text = sil.AccessibleName;
                    ipucu.SetToolTip(sil, Dil.T("Menüden çıkar (klasör ya da dosya silinmez)", "Remove from the menu (nothing is deleted)", "Aus dem Menü entfernen (nichts wird gelöscht)"));
                    sil.Click += (o, e) => KlasorSil(klasor);
                    kart.Controls.Add(sil);
                    p.Controls.Add(kart);
                }
                if (klasorler.Count < KlasorMenu.EnCok)
                {
                    var ekle = new Kart(0xE710, Dil.T("Klasör ekle", "Add folder", "Ordner hinzufügen"), Dil.T("Sağ tık menüsüne koyun", "Put it in the right-click menu", "Ins Rechtsklick-Menü legen")) { Location = yer() };
                    ekle.Click += (o, e) => KlasorEkle();
                    p.Controls.Add(ekle);
                    var dosya = new Kart(0xE8E5, Dil.T("Dosya / program ekle", "Add file / program", "Datei / Programm"), Dil.T("Program, belge, kısayol", "Program, document, shortcut", "Programm, Dokument, Verknüpfung")) { Location = yer() };
                    dosya.Click += (o, e) => DosyaEkle();
                    p.Controls.Add(dosya);
                }
                p.Controls.Add(new Label
                {
                    Text = Dil.T("Sırayı değiştirmek için kartı mouse ile tutup sürükleyin. Buradakiler, masaüstünde sağ tıklayınca menüde iki çizgi arasında çıkar. Program kapalıyken de çalışır.\nWindows 11'de: sağ tık, \"Diğer seçenekleri göster\" (ya da Shift + sağ tık).",
                                 "Drag a card with the mouse to change the order. These appear between two lines when you right-click the desktop. It works with this program closed.\nOn Windows 11: right-click, \"Show more options\" (or Shift + right-click).",
                                 "Zum Sortieren eine Karte mit der Maus ziehen. Diese Einträge stehen beim Rechtsklick auf den Desktop zwischen zwei Linien, auch ohne laufendes Programm.\nWindows 11: Rechtsklick, \"Weitere Optionen anzeigen\" (oder Umschalt + Rechtsklick)."),
                    Location = new Point(14, 48 + kaydir + (n + sutun - 1) / sutun * (Kart.Yk + 8) + 6), AutoSize = true, MaximumSize = new Size(sutun * (Kart.G + 10) - 10, 0), ForeColor = Tema.IkincilAcik, UseMnemonic = false
                });
            }
            if (s == "fav")
            {
                var ekle = new Kart(0xE710, Dil.T("Komut ekle", "Add command", "Befehl hinzufügen"), Dil.T("Kendi programınız ya da komutunuz", "Your own program or command", "Eigenes Programm oder Befehl")) { Location = yer() };
                ekle.Click += (o, e) => { using (var f = new KomutForm()) if (f.ShowDialog(this) == DialogResult.OK) { KomutEkle(f.Ad, f.Komut); Degisti(); } };
                p.Controls.Add(ekle);
            }
            if (s == "fav" && n == 1)
                p.Controls.Add(new Label { Text = Dil.T("Henüz yıldızlı yok. Bir düğmenin köşesindeki yıldıza tıklayın, burada görünsün.", "Nothing starred yet. Click the star in the corner of a button and it appears here.", "Noch nichts markiert. Klicken Sie auf den Stern in der Ecke eines Knopfes, dann erscheint er hier."), Location = new Point(14, 52 + Kart.Yk + 8), Size = new Size(670, 48), ForeColor = Tema.IkincilAcik, Font = new Font("Segoe UI", 10f) });
            p.Height = Math.Max(110, 48 + kaydir + (n + sutun - 1) / sutun * (Kart.Yk + 8) + (s == "klasor" ? 130 : s == "gizle" || s == "yeni" ? 150 : 4));
            return p;
        }

        void KomutSil(Arac a)
        {
            using (var o = new Onay(a.Ad.ToString(), Dil.T("Bu komut listeden silinsin mi? Programın kendisi silinmez.", "Remove this command from the list? The program itself is not deleted.", "Diesen Befehl aus der Liste löschen? Das Programm selbst wird nicht gelöscht."), null, false, Dil.T("Sil", "Delete", "Löschen")))
                if (o.ShowDialog(this) != DialogResult.OK) return;
            var l = KendiKomutlar(); int i = l.FindIndex(x => x.Id == a.Id && x.Ad.ToString() == a.Ad.ToString());
            if (i >= 0) l.RemoveAt(i);
            KomutlariYaz(l);
            if (!l.Any(x => x.Id == a.Id)) { var f = Favoriler(); f.Remove(a.Id); Ayar.Koy("fav", string.Join("\n", f)); }
            Degisti();
        }

        void Degisti() { Ayar.Kaydet(AyarDosyasi); BeginInvoke((Action)(() => Goster(secili))); }

        void Goster(string s)
        {
            icerik.SuspendLayout();
            int kayik = secili == s ? -icerik.AutoScrollPosition.Y : 0; // aynı sekmede kaldığımız yerde kalalım
            if (sayfa != null) { icerik.Controls.Remove(sayfa); sayfa.Dispose(); }
            secili = s;
            Duzen(ClientSize);
            sayfa = Kur(s);
            Tema.Boya(sayfa);
            if (olceklendi) { float k; using (var g = CreateGraphics()) k = g.DpiX / 96f; if (k != 1f) sayfa.Scale(new SizeF(k, k)); }
            icerik.AutoScrollPosition = new Point(0, 0);
            icerik.Controls.Add(sayfa);
            icerik.ResumeLayout();
            icerik.AutoScrollPosition = new Point(0, kayik);
            OnizlemeCiz();
            NavBoya();
        }

        void Sec(string s)
        {
            Goster(s);
            Ayar.Koy("son", s);
            Durum(Dil.T("Yıldıza tıklayınca düğme Sık Kullanılan sekmesine de gelir.", "Click a star to have the button in Favourites too.", "Ein Klick auf den Stern legt den Knopf auch in die Favoriten."));
        }

        public string SekmeDene(string s)
        {
            try { using (var p = Kur(s)) Tema.Boya(p); return null; }
            catch (Exception ex) { return ex.GetType().Name + ": " + ex.Message; }
        }

        void Durum(string s) { if (!lblAltDurum.IsDisposed) lblAltDurum.Text = s; }

        // ---------- Düğmeye basınca ----------
        void Bas(Arac a)
        {
            if (a.Id == "gecici") { GeciciSil(); return; }
            try
            {
                if (a.Bilgi == null)
                {
                    Calistir.Ac(a.Komut);
                    Durum(string.Format(Dil.T("Açılıyor: {0}", "Opening: {0}", "Wird geöffnet: {0}"), a.Ad));
                    return;
                }
                using (var o = new Onay(a))
                    if (o.ShowDialog(this) != DialogResult.OK) { Durum(Dil.T("Vazgeçildi, hiçbir şey yapılmadı.", "Cancelled, nothing was done.", "Abgebrochen, es wurde nichts getan.")); return; }
                if (a.Id == "masaustu") { MasaustuYenile(); return; }
                Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--onar " + a.Id + " " + Dil.Kodlar[Dil.K]) { UseShellExecute = true, Verb = "runas" });
                Durum(string.Format(Dil.T("{0}: ayrı pencerede çalışıyor. Bitince orada BİTTİ yazacak.", "{0}: running in its own window. It will say DONE at the end.", "{0}: läuft in einem eigenen Fenster. Am Ende steht dort FERTIG."), a.Ad));
            }
            catch (Win32Exception e)
            {
                Durum(e.NativeErrorCode == 1223 ? Dil.T("İzin verilmedi, hiçbir şey yapılmadı.", "Permission was not given, nothing was done.", "Keine Berechtigung erteilt, es wurde nichts getan.")
                    : string.Format(Dil.T("{0} açılamadı: {1}", "{0} could not be opened: {1}", "{0} konnte nicht geöffnet werden: {1}"), a.Ad, e.Message));
            }
            catch (Exception e) { Durum(string.Format(Dil.T("{0} açılamadı: {1}", "{0} could not be opened: {1}", "{0} konnte nicht geöffnet werden: {1}"), a.Ad, e.Message)); }
        }

        async void MasaustuYenile()
        {
            Durum(Dil.T("Masaüstü yenileniyor…", "Refreshing the desktop…", "Desktop wird neu geladen…"));
            try
            {
                int ben = Process.GetCurrentProcess().SessionId;
                foreach (var p in Process.GetProcessesByName("explorer")) if (p.SessionId == ben) p.Kill();
                await Task.Delay(2500); // Windows çoğu zaman kendisi geri açar
                if (!Process.GetProcessesByName("explorer").Any(p => p.SessionId == ben)) Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
                Durum(Dil.T("Masaüstü yenilendi.", "The desktop was refreshed.", "Der Desktop wurde neu geladen."));
                uygulanacak = false; GercekMenu.Unut();
                if (secili == "gizle" || secili == "yeni") Goster(secili);
            }
            catch (Exception e) { Durum(Dil.T("Masaüstü yenilenemedi: ", "The desktop could not be refreshed: ", "Desktop konnte nicht neu geladen werden: ") + e.Message); }
        }

        async void GeciciSil()
        {
            if (temizleniyor) return;
            temizleniyor = true; header.Enabled = false;
            string ad = Araclar.Liste.First(x => x.Id == "gecici").Ad.ToString();
            try
            {
                Durum(Dil.T("Geçici dosyaların boyutuna bakılıyor…", "Measuring the temporary files…", "Temporäre Dateien werden gemessen…"));
                var r = await Task.Run(() => Temizlik.Tara(Temizlik.Klasor, false));
                Durum("");
                if (r.Dosya == 0) { using (var o = new Onay(ad, Dil.T("Silinecek eski geçici dosya yok.", "There are no old temporary files to delete.", "Es gibt keine alten temporären Dateien."), null, false, null)) o.ShowDialog(this); return; }
                string bilgi = string.Format(Dil.T(
                    "Silinebilecek: {0}, {1} dosya.\n\nSadece programların geçici (Temp) klasörünü temizler. Son 24 saatin dosyaları ve o an kullanılanlar kalır. İndirilenler, belgeler, tarayıcı geçmişi ve şifrelere dokunmaz.",
                    "Can be deleted: {0}, {1} files.\n\nCleans only the temporary (Temp) folder of your programs. Files from the last 24 hours and files in use stay. Downloads, documents, browser history and passwords are not touched.",
                    "Löschbar: {0}, {1} Dateien.\n\nBereinigt nur den temporären Ordner (Temp) Ihrer Programme. Dateien der letzten 24 Stunden und benutzte Dateien bleiben. Downloads, Dokumente, Browserverlauf und Passwörter bleiben unberührt."),
                    Temizlik.Boyut(r.Bayt), r.Dosya.ToString("N0", Dil.Kultur));
                using (var o = new Onay(ad, bilgi, Dil.T("Dosyalar Geri Dönüşüm Kutusu'na gitmez, kalıcı silinir. Önce vMix, DaVinci Resolve gibi programları kapatın.", "The files do not go to the Recycle Bin; they are deleted for good. Close programs such as vMix or DaVinci Resolve first.", "Die Dateien landen nicht im Papierkorb, sondern werden endgültig gelöscht. Programme wie vMix oder DaVinci Resolve vorher schließen."), false, Dil.T("Sil", "Delete", "Löschen")))
                    if (o.ShowDialog(this) != DialogResult.OK) { Durum(Dil.T("Vazgeçildi, hiçbir şey silinmedi.", "Cancelled, nothing was deleted.", "Abgebrochen, es wurde nichts gelöscht.")); return; }
                Durum(Dil.T("Siliniyor…", "Deleting…", "Wird gelöscht…"));
                r = await Task.Run(() => Temizlik.Tara(Temizlik.Klasor, true));
                Durum(string.Format(Dil.T("{0} silindi ({1} dosya).", "{0} deleted ({1} files).", "{0} gelöscht ({1} Dateien)."), Temizlik.Boyut(r.Bayt), r.Dosya.ToString("N0", Dil.Kultur)) +
                    (r.Atlanan > 0 ? string.Format(Dil.T(" Kullanımda olan {0} dosya atlandı.", " {0} files in use were skipped.", " {0} benutzte Dateien wurden übersprungen."), r.Atlanan.ToString("N0", Dil.Kultur)) : ""));
            }
            catch (Exception e) { Durum(Dil.T("Temizlenemedi: ", "Clean-up failed: ", "Bereinigung fehlgeschlagen: ") + e.Message); }
            finally { temizleniyor = false; if (!header.IsDisposed) header.Enabled = true; }
        }

        internal static void Ac(string adres)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + adres + "\"") { UseShellExecute = true }); }
            catch
            {
                try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true }); } catch { }
            }
        }

        static Bitmap Simge(int tur)
        {
            int s = 26;
            var b = new Bitmap(s, s);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                if (tur == 0)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 5, s - 2, s - 10), 6)) g.FillPath(new SolidBrush(Color.FromArgb(255, 0, 0)), yol);
                    g.FillPolygon(Brushes.White, new[] { new PointF(10.5f, 9), new PointF(10.5f, 17), new PointF(17.5f, 13) });
                }
                else if (tur == 1)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 1, s - 2, s - 2), 7))
                    using (var fr = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0, s), new Point(s, 0), Color.FromArgb(254, 218, 117), Color.FromArgb(150, 47, 191)))
                    {
                        fr.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(254, 218, 117), Color.FromArgb(250, 126, 30), Color.FromArgb(214, 41, 118), Color.FromArgb(150, 47, 191) },
                            Positions = new[] { 0f, 0.3f, 0.6f, 1f }
                        };
                        g.FillPath(fr, yol);
                    }
                    using (var pen = new Pen(Color.White, 2f))
                    {
                        using (var yol = Yuvarlak(new Rectangle(6, 6, 14, 14), 4)) g.DrawPath(pen, yol);
                        g.DrawEllipse(pen, 9.5f, 9.5f, 7, 7);
                    }
                    g.FillEllipse(Brushes.White, 16.5f, 7.5f, 2.2f, 2.2f);
                }
                else
                {
                    g.FillEllipse(new SolidBrush(Color.FromArgb(24, 119, 242)), 1, 1, s - 2, s - 2);
                    using (var f = new Font("Arial", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("f", f, Brushes.White, new RectangleF(1, 3, s, s), sf);
                    }
                }
            }
            return b;
        }

        internal static System.Drawing.Drawing2D.GraphicsPath Yuvarlak(Rectangle r, int y)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath();
            int d = y * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void SosyalEkle(Panel header, int x0)
        {
            var ipucu = new ToolTip();
            var liste = new[]
            {
                new { Tur = 0, Adres = YouTubeAdres, Yazi = Dil.T("YouTube'da abone ol", "Subscribe on YouTube", "Auf YouTube abonnieren") },
                new { Tur = 1, Adres = InstagramAdres, Yazi = Dil.T("Instagram'da takip et", "Follow on Instagram", "Auf Instagram folgen") },
                new { Tur = 2, Adres = FacebookAdres, Yazi = Dil.T("Facebook'ta takip et", "Follow on Facebook", "Auf Facebook folgen") },
            };
            int x = x0;
            foreach (var s in liste)
            {
                var pb = new PictureBox { Image = Simge(s.Tur), Location = new Point(x, 44), Size = new Size(26, 26), Cursor = Cursors.Hand, BackColor = Koyu };
                string adres = s.Adres;
                pb.Click += (o, e) => Ac(adres);
                ipucu.SetToolTip(pb, s.Yazi);
                header.Controls.Add(pb);
                x += 34;
            }
            var lnkMail = new LinkLabel { Text = Dil.T("İletişim", "Contact", "Kontakt"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkMail.LinkClicked += (o, e) => MailAc();
            ipucu.SetToolTip(lnkMail, MailAdres);
            header.Controls.Add(lnkMail);
            var lnkGit = new LinkLabel { Text = "GitHub", AutoSize = true, Location = new Point(x0 + 54, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGit.LinkClicked += (o, e) => Ac(GitHubAdres);
            ipucu.SetToolTip(lnkGit, Dil.T("Yeni sürümler", "New versions", "Neue Versionen"));
            header.Controls.Add(lnkGit);
            lnkGit.Left = lnkMail.Right + 4;
            // Deck ve Canlı Altyazı'daki gibi: İletişim'in solunda aynı biçimde bağlantı
            var lnkGuncelle = new LinkLabel { Text = Dil.T("Güncellemeleri denetle", "Check for updates", "Nach Updates suchen"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGuncelle.LinkClicked += (o, e) => Guncelleme.Denetle(this, () => temizleniyor, Baslik, Dil.T("Önce temizliğin bitmesini bekleyin.", "Please wait for the clean-up to finish.", "Bitte warten, bis die Bereinigung fertig ist."), Durum);
            header.Controls.Add(lnkGuncelle);
            lnkGuncelle.Left = x0 - lnkGuncelle.PreferredWidth - 14;
        }

        void MailAc()
        {
            string surum = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            string konu = Dil.T("Technoscope Windows Kokpit – Soru / Öneri", "Technoscope Windows Kokpit – Question / Feedback", "Technoscope Windows Kokpit – Frage / Feedback");
            string govde = Dil.T("Merhaba,\n\n\n\n", "Hello,\n\n\n\n", "Hallo,\n\n\n\n") +
                           "---\n" + Dil.T("Program sürümü: ", "Program version: ", "Programmversion: ") + surum +
                           "\nWindows: " + Environment.OSVersion.Version;
            try { Clipboard.SetText(MailAdres); } catch { }
            Ac("mailto:" + MailAdres + "?subject=" + Uri.EscapeDataString(konu) + "&body=" + Uri.EscapeDataString(govde.Replace("\n", "\r\n")));
            lblAltDurum.Text = Dil.T("Mail adresi kopyalandı: ", "Email address copied: ", "E-Mail-Adresse kopiert: ") + MailAdres;
        }
    }
}
