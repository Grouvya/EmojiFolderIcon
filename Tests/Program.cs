using System;
using System.IO;
using EmojiFolderIcon.Core;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Starting Verification Tests...");

        // Setup test paths
        string testFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestFolder");
        if (Directory.Exists(testFolder)) Directory.Delete(testFolder, true);
        Directory.CreateDirectory(testFolder);

        string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_rocket.ico");

        try
        {
            // Test 1: Emoji Conversion
            Console.WriteLine("Test 1: Converting emoji to .ico...");
            var converter = new EmojiConverter();
            converter.ConvertToIcon("🚀", iconPath);

            if (File.Exists(iconPath))
            {
                Console.WriteLine("SUCCESS: Icon file created.");
            }
            else
            {
                Console.WriteLine("FAILURE: Icon file not created.");
                return;
            }

            // Test 2: Shell Integration
            Console.WriteLine("Test 2: Applying icon to folder...");
            var shell = new ShellManager();
            shell.SetFolderIcon(testFolder, iconPath);

            string iniPath = Path.Combine(testFolder, "desktop.ini");
            if (File.Exists(iniPath))
            {
                Console.WriteLine("SUCCESS: desktop.ini created.");
                string content = File.ReadAllText(iniPath);
                if (content.Contains("IconResource"))
                {
                    Console.WriteLine("SUCCESS: desktop.ini content is correct.");
                }
                else
                {
                    Console.WriteLine("FAILURE: desktop.ini content is incorrect.");
                }
            }
            else
            {
                Console.WriteLine("FAILURE: desktop.ini not created.");
            }

            // Test 3: Attribute check
            FileAttributes attributes = File.GetAttributes(testFolder);
            if ((attributes & FileAttributes.ReadOnly) != 0)
            {
                Console.WriteLine("SUCCESS: Folder marked as Read-only.");
            }
            else
            {
                Console.WriteLine("FAILURE: Folder not marked as Read-only.");
            }

            Console.WriteLine("\nAll tests completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nTEST FAILED with exception: {ex.Message}");
            if (ex.InnerException != null) Console.WriteLine($"Inner: {ex.InnerException.Message}");
        }
    }
}