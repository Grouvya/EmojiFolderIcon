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
        string documents = Path.Combine(root, "Documents");
        string centralFolder = Path.Combine(root, "central-folder");
        string centralMoved = Path.Combine(root, "central-moved");
        Directory.CreateDirectory(folder);
        try
        {
            string icon = Path.Combine(folder, "folder.ico");
            string source = Path.Combine(AppContext.BaseDirectory, "App.ico");
            File.Copy(source, icon);
            var shell = new ShellManager();
            shell.SetFolderIcon(folder, icon);
            string ini = Path.Combine(folder, "desktop.ini");
            if ((File.GetAttributes(ini) & FileAttributes.Hidden) == 0)
                throw new Exception("desktop.ini must be hidden.");
            File.SetAttributes(ini, File.GetAttributes(ini) | FileAttributes.System);
            shell.SetFolderIcon(folder, icon);
            if ((File.GetAttributes(ini) & (FileAttributes.Hidden | FileAttributes.System)) !=
                (FileAttributes.Hidden | FileAttributes.System))
                throw new Exception("Reapplying the icon must preserve desktop.ini attributes.");
            CheckIconLocation(folder, icon);
            Directory.Move(folder, moved);
            CheckIconLocation(moved, Path.Combine(moved, "folder.ico"));

            string externalIcon = Path.Combine(root, "external.ico");
            File.Copy(source, externalIcon);
            shell.SetFolderIcon(moved, externalIcon);
            if (!File.ReadAllText(Path.Combine(moved, "desktop.ini")).Contains($"IconResource={externalIcon}"))
                throw new Exception("External icon paths must remain absolute.");
            shell.RemoveFolderIcon(moved);

            Directory.CreateDirectory(documents);
            Directory.CreateDirectory(centralFolder);
            string storageDirectory = Path.Combine(documents, "EmojiFolderIcon");
            Directory.CreateDirectory(storageDirectory);
            File.SetAttributes(storageDirectory, File.GetAttributes(storageDirectory) | FileAttributes.ReadOnly);
            string storedIcon = IconStorage.CreateIconPath(documents);
            var storageAttributes = File.GetAttributes(storageDirectory);
            if (Path.GetDirectoryName(storedIcon) != storageDirectory ||
                (storageAttributes & (FileAttributes.Hidden | FileAttributes.ReadOnly)) !=
                (FileAttributes.Hidden | FileAttributes.ReadOnly))
                throw new Exception("The icon directory must be hidden without losing existing attributes.");
            if (storedIcon == IconStorage.CreateIconPath(documents))
                throw new Exception("Icon paths must be unique.");
            try
            {
                IconStorage.CreateIconPath("");
                throw new Exception("A missing Documents folder must be rejected.");
            }
            catch (DirectoryNotFoundException) { }
            var converter = new EmojiConverter();
            converter.ConvertToIcon("🚀", storedIcon);
            if ((File.GetAttributes(storedIcon) & FileAttributes.Hidden) == 0)
                throw new Exception("Generated emoji icons must be hidden.");
            File.SetAttributes(storedIcon, File.GetAttributes(storedIcon) | FileAttributes.System);
            converter.ConvertToIcon("🚀", storedIcon);
            if ((File.GetAttributes(storedIcon) & (FileAttributes.Hidden | FileAttributes.System)) !=
                (FileAttributes.Hidden | FileAttributes.System))
                throw new Exception("Rewriting an icon must preserve its attributes.");
            shell.SetFolderIcon(centralFolder, storedIcon);
            CheckExternalIconLocation(centralFolder, storedIcon);
            Directory.Move(centralFolder, centralMoved);
            CheckExternalIconLocation(centralMoved, storedIcon);
            shell.RemoveFolderIcon(centralMoved);

            string imagePath = Path.Combine(root, "custom.png");
            converter.RenderPng("😀", imagePath);
            string imageIcon = IconStorage.CreateIconPath(documents);
            converter.ConvertImageToIcon(imagePath, imageIcon);
            if (!File.Exists(imageIcon) || (File.GetAttributes(imageIcon) & FileAttributes.Hidden) == 0)
                throw new Exception("The custom image icon was not saved as a hidden file in Documents.");
            Console.WriteLine("Portable folder icon checks passed.");
        }
        finally
        {
            if (Directory.Exists(folder)) File.SetAttributes(folder, FileAttributes.Normal);
            if (Directory.Exists(moved)) File.SetAttributes(moved, FileAttributes.Normal);
            if (Directory.Exists(centralFolder)) File.SetAttributes(centralFolder, FileAttributes.Normal);
            if (Directory.Exists(centralMoved)) File.SetAttributes(centralMoved, FileAttributes.Normal);
            string storageDirectory = Path.Combine(documents, "EmojiFolderIcon");
            if (Directory.Exists(storageDirectory)) File.SetAttributes(storageDirectory, FileAttributes.Normal);
            Directory.Delete(root, true);
        }

        static void CheckExternalIconLocation(string folder, string expected)
        {
            var ini = File.ReadAllText(Path.Combine(folder, "desktop.ini"));
            if (!ini.Contains($"IconResource={expected}"))
                throw new Exception("The stored icon path was not written to desktop.ini.");

            var info = new ShellFileInfo();
            if (SHGetFileInfo(folder, 0, ref info, (uint)Marshal.SizeOf<ShellFileInfo>(), 0x1000) == IntPtr.Zero ||
                !string.Equals(Path.GetFullPath(info.DisplayName), expected, StringComparison.OrdinalIgnoreCase))
                throw new Exception($"Windows did not resolve the stored icon: {info.DisplayName}");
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
