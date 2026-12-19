using System;
using System.IO;

namespace EmojiFolderIcon.Core
{
    public static class IconStorage
    {
        public static string CreateIconPath()
        {
            return CreateIconPath(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        }

        public static string CreateIconPath(string documentsPath)
        {
            if (string.IsNullOrWhiteSpace(documentsPath))
                throw new DirectoryNotFoundException("The user's Documents folder could not be located.");

            string directory = Path.Combine(documentsPath, "EmojiFolderIcon");
            Directory.CreateDirectory(directory);
            File.SetAttributes(directory, File.GetAttributes(directory) | FileAttributes.Hidden);
            return Path.Combine(directory, $"EmojiFolderIcon_{Guid.NewGuid():N}.ico");
        }
    }
}
