using System.Runtime.InteropServices;
using System.Text;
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
        string root = Path.Combine(Directory.GetCurrentDirectory(), "EmojiFolderIconTest-" + Guid.NewGuid().ToString("N"));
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
            DesktopIconTests.Run(source);
            TestRestoreAndPortable(root, source, shell);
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
            foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            foreach (string directory in Directory.GetDirectories(root, "*", SearchOption.AllDirectories))
                File.SetAttributes(directory, FileAttributes.Normal);
            Directory.Delete(root, true);
        }

        static void TestRestoreAndPortable(string root, string source, ShellManager shell)
        {
            string folder = Path.Combine(root, "restore");
            Directory.CreateDirectory(folder);
            string ini = Path.Combine(folder, "desktop.ini");
            string original = "[Other]\r\nKeep=é\r\n[.ShellClassInfo]\r\nInfoTip=hello\r\nIconFile=old.ico\r\nIconIndex=7\r\n[More]\r\nValue=1\r\n";
            byte[] bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(original)).ToArray();
            File.WriteAllBytes(ini, bytes);
            File.SetAttributes(ini, File.GetAttributes(ini) | FileAttributes.System | FileAttributes.ReadOnly);
            File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.ReadOnly);
            shell.SetFolderIcon(folder, source, true);
            string applied = File.ReadAllText(ini);
            if (!applied.Contains("Keep=é") || !applied.Contains("InfoTip=hello") ||
                !applied.Contains("[More]") || applied.Contains("old.ico") || !applied.Contains("IconIndex=0"))
                throw new Exception("Applying must preserve unrelated ini data and replace old icon keys.");
            string portable = applied.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Single(line => line.StartsWith("IconFile=")).Substring("IconFile=".Length);
            if (Path.IsPathRooted(portable) || !File.Exists(Path.Combine(folder, portable)))
                throw new Exception("Portable mode must create a relative, local icon copy.");
            string record = Path.Combine(folder, ".EmojiFolderIcon.restore.json");
            if ((File.GetAttributes(record) & FileAttributes.Hidden) == 0)
                throw new Exception("The restore record must be hidden.");
            File.SetAttributes(record, (File.GetAttributes(record) | FileAttributes.System) & ~FileAttributes.Hidden);
            shell.SetFolderIcon(folder, source);
            if ((File.GetAttributes(record) & (FileAttributes.Hidden | FileAttributes.System)) !=
                (FileAttributes.Hidden | FileAttributes.System))
                throw new Exception("Rewriting the restore record must retain its attributes and keep it hidden.");
            byte[] externalBytes = File.ReadAllBytes(ini);
            File.SetAttributes(ini, File.GetAttributes(ini) & ~FileAttributes.ReadOnly);
            File.AppendAllText(ini, "; user edit", Encoding.Unicode);
            byte[] changed = File.ReadAllBytes(ini);
            ExpectConflict(() => shell.RemoveFolderIcon(folder));
            ExpectConflict(() => shell.UndoFolderIcon(folder));
            ExpectConflict(() => shell.SetFolderIcon(folder, source));
            if (!File.ReadAllBytes(ini).SequenceEqual(changed))
                throw new Exception("User changes must not be overwritten on conflict.");
            Overwrite(ini, Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(applied)).ToArray());
            // Reapply wrote an external reference, so restoring the prior version is also a conflict.
            ExpectConflict(() => shell.RemoveFolderIcon(folder));
            // Return exactly to the last applied bytes for a safe restore.
            Overwrite(ini, externalBytes);
            if (!shell.UndoFolderIcon(folder)) throw new Exception("Undo must report a restoration.");
            if (File.ReadAllText(ini) != applied) throw new Exception("Undo must restore the immediately previous icon.");
            if (!shell.UndoFolderIcon(folder)) throw new Exception("Second undo must restore the original state.");
            if (shell.RemoveFolderIcon(folder) || shell.UndoFolderIcon(folder))
                throw new Exception("Undo and restore must report missing history.");
            if (!File.ReadAllBytes(ini).SequenceEqual(bytes) ||
                (File.GetAttributes(ini) & FileAttributes.System) == 0 ||
                (File.GetAttributes(folder) & FileAttributes.ReadOnly) == 0)
                throw new Exception("Restore must retain the original bytes and pre-existing attributes.");
            if (!File.Exists(Path.Combine(folder, portable)) || !File.Exists(source))
                throw new Exception("Restore must not delete icon files.");

            string history = Path.Combine(root, "history");
            Directory.CreateDirectory(history);
            string historyIni = Path.Combine(history, "desktop.ini");
            shell.SetFolderIcon(history, source, true);
            byte[] firstIcon = File.ReadAllBytes(historyIni);
            shell.SetFolderIcon(history, source, true);
            byte[] secondIcon = File.ReadAllBytes(historyIni);
            shell.SetFolderIcon(history, source, true);
            if (!shell.UndoFolderIcon(history) || !File.ReadAllBytes(historyIni).SequenceEqual(secondIcon) ||
                !shell.UndoFolderIcon(history) || !File.ReadAllBytes(historyIni).SequenceEqual(firstIcon) ||
                !shell.UndoFolderIcon(history) || File.Exists(historyIni))
                throw new Exception("Multiple undo steps must restore each prior version and the original.");

            foreach (bool replaced in new[] { false, true })
            {
                string interrupted = Path.Combine(root, "interrupted-" + replaced);
                Directory.CreateDirectory(interrupted);
                shell.SetFolderIcon(interrupted, source, true);
                string interruptedIni = Path.Combine(interrupted, "desktop.ini");
                string interruptedState = Path.Combine(interrupted, ".EmojiFolderIcon.restore.json");
                byte[] before = File.ReadAllBytes(interruptedIni);
                byte[] after = Encoding.UTF8.GetBytes("[.ShellClassInfo]\r\nIconFile=second.ico\r\nIconIndex=0\r\n");
                var journal = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(interruptedState))!.AsObject();
                journal["Expected"] = System.Text.Json.JsonSerializer.SerializeToNode(new byte[]?[] { before, after });
                journal["PendingHistory"] = System.Text.Json.JsonSerializer.SerializeToNode(new byte[]?[] { null, before });
                Overwrite(interruptedState, Encoding.UTF8.GetBytes(journal.ToJsonString()));
                if (replaced) Overwrite(interruptedIni, after);
                if (!shell.UndoFolderIcon(interrupted))
                    throw new Exception("Interrupted application must retain usable history.");
                if (replaced)
                {
                    if (!File.ReadAllBytes(interruptedIni).SequenceEqual(before) || !shell.UndoFolderIcon(interrupted))
                        throw new Exception("A completed interrupted application must undo both steps.");
                }
                if (File.Exists(interruptedIni))
                    throw new Exception("Interrupted history must eventually restore the original state.");
            }

            string migrated = Path.Combine(root, "migrated");
            Directory.CreateDirectory(migrated);
            shell.SetFolderIcon(migrated, source, true);
            string migratedIni = Path.Combine(migrated, "desktop.ini");
            byte[] migratedFirst = File.ReadAllBytes(migratedIni);
            shell.SetFolderIcon(migrated, source, true);
            string migratedState = Path.Combine(migrated, ".EmojiFolderIcon.restore.json");
            var oldState = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(migratedState))!.AsObject();
            oldState.Remove("History");
            oldState.Remove("PendingHistory");
            oldState["HasPrevious"] = true;
            oldState["PreviousBytes"] = Convert.ToBase64String(migratedFirst);
            File.SetAttributes(migratedState, File.GetAttributes(migratedState) & ~FileAttributes.Hidden);
            File.WriteAllText(migratedState, oldState.ToJsonString());
            if (!shell.UndoFolderIcon(migrated) || !File.ReadAllBytes(migratedIni).SequenceEqual(migratedFirst))
                throw new Exception("Earlier single-step restore records must migrate.");

            string empty = Path.Combine(root, "empty-restore");
            Directory.CreateDirectory(empty);
            shell.SetFolderIcon(empty, source, true);
            string emptyIni = Path.Combine(empty, "desktop.ini");
            string local = File.ReadAllText(emptyIni).Split('\n').First(s => s.StartsWith("IconFile=")).Trim().Substring("IconFile=".Length);
            string moved = Path.Combine(root, "portable-moved");
            Directory.Move(empty, moved);
            CheckLocalReference(moved, local);
            if (!shell.UndoFolderIcon(moved)) throw new Exception("First undo must report a restoration.");
            if (File.Exists(Path.Combine(moved, "desktop.ini")) || !File.Exists(Path.Combine(moved, local)) ||
                (File.GetAttributes(moved) & FileAttributes.ReadOnly) != 0)
                throw new Exception("First undo must restore the original state without deleting the portable icon.");

            string legacy = Path.Combine(root, "legacy");
            Directory.CreateDirectory(legacy);
            string legacyIni = Path.Combine(legacy, "desktop.ini");
            File.WriteAllText(legacyIni, "[.ShellClassInfo]\r\nIconResource=legacy.ico\r\n");
            byte[] legacyBytes = File.ReadAllBytes(legacyIni);
            if (shell.RemoveFolderIcon(legacy) || shell.UndoFolderIcon(legacy))
                throw new Exception("Legacy folders have no restore history.");
            if (!File.ReadAllBytes(legacyIni).SequenceEqual(legacyBytes))
                throw new Exception("Legacy icons without backups must be left alone.");
            shell.SetFolderIcon(legacy, source);
            shell.RemoveFolderIcon(legacy);
            if (!File.ReadAllBytes(legacyIni).SequenceEqual(legacyBytes))
                throw new Exception("A legacy icon must be restored after a new application.");
            File.WriteAllText(Path.Combine(legacy, ".EmojiFolderIcon.restore.json"), "not our record");
            try { shell.SetFolderIcon(legacy, source); throw new Exception("Invalid backup must be rejected."); }
            catch (InvalidDataException) { }
            if (!File.ReadAllBytes(legacyIni).SequenceEqual(legacyBytes))
                throw new Exception("Invalid backup must not alter desktop.ini.");

            string encodedFolder = Path.Combine(root, "encoded");
            Directory.CreateDirectory(encodedFolder);
            string encodedIni = Path.Combine(encodedFolder, "desktop.ini");
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var ansi = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage);
            byte[] ansiBytes = ansi.GetBytes("[.ShellClassInfo]\r\nInfoTip=café\r\nIconResource=old.ico\r\n");
            File.WriteAllBytes(encodedIni, ansiBytes);
            shell.SetFolderIcon(encodedFolder, source);
            if (!ansi.GetString(File.ReadAllBytes(encodedIni)).Contains("InfoTip=café"))
                throw new Exception("Applying must preserve ANSI ini content.");
            shell.RemoveFolderIcon(encodedFolder);
            if (!File.ReadAllBytes(encodedIni).SequenceEqual(ansiBytes))
                throw new Exception("Restore must preserve ANSI bytes.");

            string failed = Path.Combine(root, "failed");
            Directory.CreateDirectory(failed);
            try { shell.SetFolderIcon(failed, Path.Combine(root, "missing.ico"), true); throw new Exception("Missing source must fail."); }
            catch (FileNotFoundException) { }
            if (Directory.GetFiles(failed).Length != 0)
                throw new Exception("A missing icon must not change the destination.");

            static void ExpectConflict(Action action)
            {
                try { action(); }
                catch (IOException) { return; }
                throw new Exception("Expected a conflict.");
            }
            static void CheckLocalReference(string folder, string name)
            {
                if (!File.Exists(Path.Combine(folder, name)) ||
                    !File.ReadAllText(Path.Combine(folder, "desktop.ini")).Contains("IconFile=" + name))
                    throw new Exception("Portable icon did not survive a folder move.");
            }
            static void Overwrite(string path, byte[] data)
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Write);
                stream.SetLength(0);
                stream.Write(data);
            }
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
