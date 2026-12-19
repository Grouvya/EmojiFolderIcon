using EmojiFolderIcon.Core;
using Microsoft.Win32;

internal static class DesktopIconTests
{
    public static void Run(string icon)
    {
        string prefix = @"Software\EmojiFolderIconTest-" + Guid.NewGuid().ToString("N");
        string shell = prefix + @"\shell";
        string backup = prefix + @"\backups";
        int refreshes = 0;
        var manager = new DesktopIconManager(Registry.CurrentUser, shell, backup, () => refreshes++);
        var computer = DesktopIconManager.Targets[0];
        var bin = DesktopIconManager.Targets.Single(t => t.RecycleBin);
        string computerPath = $@"{shell}\{computer.ClassId}\DefaultIcon";
        string binPath = $@"{shell}\{bin.ClassId}\DefaultIcon";
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(computerPath))
                key.SetValue("", @"%SystemRoot%\old.dll,3", RegistryValueKind.ExpandString);
            manager.Apply(computer, icon);
            manager.Apply(computer, icon);
            using (var key = Registry.CurrentUser.OpenSubKey(computerPath))
                if (key?.GetValue("") is not string path || !path.Contains(icon, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Desktop icon was not applied.");
            if (!manager.Restore(computer) || manager.Restore(computer))
                throw new Exception("Desktop icon restore record was not consumed.");
            using (var key = Registry.CurrentUser.OpenSubKey(computerPath))
                if (key?.GetValue("", null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string value ||
                    value != @"%SystemRoot%\old.dll,3" || key.GetValueKind("") != RegistryValueKind.ExpandString)
                    throw new Exception("Original expanded registry value was not restored.");

            manager.Apply(bin, icon);
            using (var key = Registry.CurrentUser.OpenSubKey(binPath, true)!)
                key.SetValue("full", "third-party", RegistryValueKind.String);
            try { manager.Restore(bin); throw new Exception("A conflicting icon was overwritten."); }
            catch (IOException) { }
            using (var key = Registry.CurrentUser.OpenSubKey(binPath, true)!)
            {
                if ((string?)key.GetValue("full") != "third-party") throw new Exception("Conflict was not preserved.");
                key.SetValue("full", $"\"{Path.GetFullPath(icon)}\",0", RegistryValueKind.String);
            }
            if (!manager.Restore(bin) || Registry.CurrentUser.OpenSubKey(binPath) != null)
                throw new Exception("Originally absent recycle bin values and key were not restored.");
            if (refreshes != 5) throw new Exception("Successful icon changes must notify Explorer.");

            using (var key = Registry.CurrentUser.CreateSubKey(binPath))
            {
                key.SetValue("", "default-icon", RegistryValueKind.String);
                key.SetValue("full", @"%SystemRoot%\full.dll,2", RegistryValueKind.ExpandString);
            }
            manager.Apply(bin, icon);
            if (!manager.Restore(bin)) throw new Exception("Recycle Bin restore failed.");
            using (var key = Registry.CurrentUser.OpenSubKey(binPath)!)
            {
                if ((string?)key.GetValue("") != "default-icon" ||
                    (string?)key.GetValue("full", null, RegistryValueOptions.DoNotExpandEnvironmentNames) != @"%SystemRoot%\full.dll,2" ||
                    key.GetValueKind("full") != RegistryValueKind.ExpandString ||
                    key.GetValueNames().Contains("empty", StringComparer.OrdinalIgnoreCase))
                    throw new Exception("Recycle Bin values and registry types were not restored.");
            }
            manager.Apply(computer, icon);
            using (var key = Registry.CurrentUser.OpenSubKey(backup, true)!)
                key.SetValue(computer.ClassId, "{\"Version\":1,\"Entries\":[]}", RegistryValueKind.String);
            try { manager.Restore(computer); throw new Exception("Incomplete restore records must be rejected."); }
            catch (System.Text.Json.JsonException) { }
            using (var key = Registry.CurrentUser.OpenSubKey(computerPath)!)
                if (!((string?)key.GetValue(""))!.Contains(icon, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("An invalid restore record modified the icon.");
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(prefix, false);
        }
    }
}
