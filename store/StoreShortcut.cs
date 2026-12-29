#if STORE_BUILD
using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;

internal static class StoreShortcut
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetCurrentPackageFamilyName(ref int size, StringBuilder name);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, PreserveSig = false)]
    static extern void SHParseDisplayName(string name, IntPtr context, out IntPtr pidl, uint flags, IntPtr attributes);

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        void GetPath(IntPtr path, int length, IntPtr data, uint flags);
        void GetIDList(out IntPtr pidl);
        void SetIDList(IntPtr pidl);
    }

    // Keep the package identity in the shortcut, never the versioned WindowsApps path.
    internal static void Save(string target, string path)
    {
        IntPtr pidl = IntPtr.Zero;
        object link = null;
        string temp = Path.Combine(Path.GetDirectoryName(path), Guid.NewGuid().ToString("N") + ".lnk");
        try
        {
            SHParseDisplayName(target, IntPtr.Zero, out pidl, 0, IntPtr.Zero);
            if (pidl == IntPtr.Zero) return;
            link = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
            ((IShellLinkW)link).SetIDList(pidl);
            ((IPersistFile)link).Save(temp, false);
            File.Move(temp, path); // never replace an existing user shortcut
        }
        finally
        {
            if (link != null) Marshal.FinalReleaseComObject(link);
            Marshal.FreeCoTaskMem(pidl);
            File.Delete(temp);
        }
    }

    // A per-user package directory predating this build proves this isn't a new install,
    // even when an older version was installed but never opened or saved no preferences.
    internal static bool IsNewPackage(string package, string stamp)
    {
        long ticks;
        if (!Directory.Exists(package) || !Int64.TryParse(File.ReadAllText(stamp).Trim(), out ticks) || ticks <= 0)
            return false;
        return Directory.GetCreationTimeUtc(package).Ticks >= ticks;
    }

    internal static bool Claim(string state, bool firstRun)
    {
        Directory.CreateDirectory(state);
        // Consume the opportunity before the prompt, even on cancellation or a failed write.
        try
        {
            using (File.Open(Path.Combine(state, "desktop-offer-v1"), FileMode.CreateNew, FileAccess.Write, FileShare.None)) {}
            return firstRun;
        }
        catch (IOException) { return false; }
    }

    internal static string[] Labels(CultureInfo culture)
    {
        switch (culture.TwoLetterISOLanguageName)
        {
            case "ja": return new[] { "WakeRipple – テレビの自動電源連動", "デスクトップにショートカットを作成しますか？" };
            default: return new[] { "WakeRipple – Automatic TV Power Sync", "Create a desktop shortcut?" };
            case "ko": return new[] { "WakeRipple – TV 전원 자동 연동", "바탕 화면에 바로 가기를 만들까요?" };
            case "zh":
                if (culture.Name.Contains("Hant") || culture.Name.EndsWith("-TW") || culture.Name.EndsWith("-HK") || culture.Name.EndsWith("-MO"))
                    return new[] { "WakeRipple – 電視電源自動連動", "要建立桌面捷徑嗎？" };
                return new[] { "WakeRipple – 电视电源自动联动", "是否创建桌面快捷方式？" };
            case "de": return new[] { "WakeRipple – TV automatisch ein- und ausschalten", "Eine Desktopverknüpfung erstellen?" };
            case "fr": return new[] { "WakeRipple – Synchronisation de l’alimentation TV", "Créer un raccourci sur le bureau ?" };
            case "es": return new[] { "WakeRipple – Encendido y apagado automático del TV", "¿Crear un acceso directo en el escritorio?" };
            case "pt": return new[] { "WakeRipple – Liga e desliga automático da TV", "Criar um atalho na área de trabalho?" };
        }
    }

    internal static void Offer(bool firstRun)
    {
        try
        {
            int size = 256;
            var family = new StringBuilder(size);
            if (GetCurrentPackageFamilyName(ref size, family) != 0) return;
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (String.IsNullOrEmpty(root)) return;
            string package = Path.Combine(root, "Packages", family.ToString());
            string stamp = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shortcut-build.txt");
            if (!Claim(Path.Combine(package, "LocalState"), firstRun && IsNewPackage(package, stamp))) return;
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (String.IsNullOrEmpty(desktop) || !Directory.Exists(desktop)) return;
            var labels = Labels(CultureInfo.CurrentUICulture);
            string path = Path.Combine(desktop, labels[0] + ".lnk");
            if (File.Exists(path) || File.Exists(Path.Combine(desktop, "WakeRipple.lnk"))) return;
            if (MessageBox.Show(labels[1], labels[0], MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Save(@"shell:AppsFolder\" + family + "!App", path);
        }
        catch (Exception error) { System.Diagnostics.Trace.WriteLine(error); }
    }
#if SHORTCUT_HELPER
    [STAThread] static void Main() { Offer(true); }
#endif
}
#endif
