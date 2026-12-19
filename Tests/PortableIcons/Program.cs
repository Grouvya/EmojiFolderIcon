using System.Runtime.InteropServices;
using EmojiFolderIcon.Core;

class Program
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct ShellFileInfo
    {
        public IntPtr Icon;
        public int IconIndex;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string TypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attributes, ref ShellFileInfo info, uint infoSize, uint flags);

    static void Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "EmojiFolderIconTest-" + Guid.NewGuid().ToString("N"));
        string folder = Path.Combine(root, "original");
        string moved = Path.Combine(root, "moved-📁");
        Directory.CreateDirectory(folder);
        try
        {
            string icon = Path.Combine(folder, "folder.ico");
            string source = Path.Combine(AppContext.BaseDirectory, "App.ico");
            File.Copy(source, icon);
            var shell = new ShellManager();
            shell.SetFolderIcon(folder, icon);
            CheckIconLocation(folder, icon);
            Directory.Move(folder, moved);
            CheckIconLocation(moved, Path.Combine(moved, "folder.ico"));

            string externalIcon = Path.Combine(root, "external.ico");
            File.Copy(source, externalIcon);
            shell.SetFolderIcon(moved, externalIcon);
            if (!File.ReadAllText(Path.Combine(moved, "desktop.ini")).Contains($"IconResource={externalIcon}"))
                throw new Exception("External icon paths must remain absolute.");
            shell.RemoveFolderIcon(moved);
            Console.WriteLine("Portable folder icon checks passed.");
        }
        finally
        {
            if (Directory.Exists(folder)) File.SetAttributes(folder, FileAttributes.Normal);
            if (Directory.Exists(moved)) File.SetAttributes(moved, FileAttributes.Normal);
            Directory.Delete(root, true);
        }
    }

    static void CheckIconLocation(string folder, string expected)
    {
        var ini = File.ReadAllText(Path.Combine(folder, "desktop.ini"));
        if (!ini.Contains("IconFile=folder.ico") || !ini.Contains("IconIndex=0"))
            throw new Exception("The icon reference is not relative to the folder.");

        var info = new ShellFileInfo();
        if (SHGetFileInfo(folder, 0, ref info, (uint)Marshal.SizeOf<ShellFileInfo>(), 0x1000) == IntPtr.Zero ||
            !string.Equals(Path.GetFullPath(info.DisplayName), expected, StringComparison.OrdinalIgnoreCase))
            throw new Exception($"Windows did not resolve the folder icon: {info.DisplayName}");
    }
}
