using System;
using System.IO;
using System.Runtime.InteropServices;

namespace EmojiFolderIcon.Core
{
    public class ShellManager
    {
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetFileAttributes(string lpFileName, uint dwFileAttributes);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetFileAttributes(string lpFileName);

        private const uint FILE_ATTRIBUTE_READONLY = 0x01;

        /// <summary>
        /// Configures a folder to use a custom icon.
        /// </summary>
        /// <param name="folderPath">The path to the folder.</param>
        /// <param name="iconPath">The absolute path to the .ico file.</param>
        public void SetFolderIcon(string folderPath, string iconPath)
        {
            string iconPathFull = Path.GetFullPath(iconPath);
            if (!File.Exists(iconPathFull))
            {
                throw new FileNotFoundException("Icon file not found.", iconPathFull);
            }

            string folderFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
            bool iconIsInFolder = string.Equals(Path.GetDirectoryName(iconPathFull), folderFull, StringComparison.OrdinalIgnoreCase);

            // 1. Create or update desktop.ini
            string iniPath = Path.Combine(folderPath, "desktop.ini");
            string content = iconIsInFolder
                ? $"\n[.ShellClassInfo]\nIconFile={Path.GetFileName(iconPathFull)}\nIconIndex=0\n"
                : $"\n[.ShellClassInfo]\nIconResource={iconPathFull}\n";
            using (var stream = new FileStream(iniPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                stream.SetLength(0);
                writer.Write(content);
            }
            File.SetAttributes(iniPath, File.GetAttributes(iniPath) | FileAttributes.Hidden);

            // 2. Set the folder's Read-Only attribute (required for Windows to honor desktop.ini)
            SetReadOnly(folderPath, true);
        }

        /// <summary>
        /// Removes the custom icon from a folder.
        /// </summary>
        /// <param name="folderPath">The path to the folder.</param>
        public void RemoveFolderIcon(string folderPath)
        {
            string iniPath = Path.Combine(folderPath, "desktop.ini");
            if (File.Exists(iniPath))
            {
                // desktop.ini is protected while the folder is read-only; clear the flag first.
                SetReadOnly(folderPath, false);
                File.Delete(iniPath);
            }
            SetReadOnly(folderPath, false);
        }

        /// <summary>
        /// Toggles the Read-only attribute of a folder to force Windows to refresh the icon cache.
        /// </summary>
        /// <param name="folderPath">The path to the folder.</param>
        public void RefreshCache(string folderPath)
        {
            SetReadOnly(folderPath, false);
            Thread.Sleep(150);
            SetReadOnly(folderPath, true);
        }

        private static void SetReadOnly(string folderPath, bool readOnly)
        {
            uint attributes = GetFileAttributes(folderPath);
            if (attributes == 0xFFFFFFFF)
            {
                throw new IOException($"Cannot access '{folderPath}'.");
            }
            if (readOnly)
            {
                attributes |= FILE_ATTRIBUTE_READONLY;
            }
            else
            {
                attributes &= ~FILE_ATTRIBUTE_READONLY;
            }
            if (!SetFileAttributes(folderPath, attributes))
            {
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "Could not change folder attributes.");
            }
        }
    }
}