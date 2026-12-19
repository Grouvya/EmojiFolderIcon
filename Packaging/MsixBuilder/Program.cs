using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 7 || args.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Expected: <identity-name> <publisher> <publisher-display-name> <display-name> <version> <output.msix> <makeappx.exe>");

            var (identity, publisher, publisherDisplay, display, version, output, makeAppx) =
                (args[0], args[1], args[2], args[3], args[4], Path.GetFullPath(args[5]), Path.GetFullPath(args[6]));
            string[] parts = version.Split('.');
            if (parts.Length != 4 || parts.Any(part => !ushort.TryParse(part, out _)) ||
                ushort.Parse(parts[0]) == 0 || ushort.Parse(parts[3]) != 0)
                throw new ArgumentException("The Store version must have four numeric components, start above zero, and end in .0.");
            if (!output.EndsWith(".msix", StringComparison.OrdinalIgnoreCase) || File.Exists(output))
                throw new ArgumentException("Output must be a new .msix file.");
            if (!File.Exists(makeAppx))
                throw new FileNotFoundException("MakeAppx.exe was not found.", makeAppx);

            string projectRoot = FindProjectRoot();
            string stage = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-msix-{Guid.NewGuid():N}");
            Directory.CreateDirectory(stage);
            try
            {
                Run("dotnet", "publish", Path.Combine(projectRoot, "UI", "EmojiFolderIcon.UI.csproj"),
                    "-c", "Release", "-r", "win-x64", "--self-contained", "true",
                    "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true", "-o", stage);
                CreateAssets(Path.Combine(projectRoot, "UI", "App.ico"), Path.Combine(stage, "Assets"));
                CreateManifest(Path.Combine(projectRoot, "Packaging", "AppxManifest.xml"),
                    Path.Combine(stage, "AppxManifest.xml"), identity, publisher, publisherDisplay, display, version);
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                Run(makeAppx, "pack", "/d", stage, "/p", output, "/h", "SHA256");
                Console.WriteLine($"Created unsigned MSIX: {output}");
            }
            finally
            {
                Directory.Delete(stage, true);
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static string FindProjectRoot()
    {
        for (var directory = new DirectoryInfo(Environment.CurrentDirectory); directory != null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Packaging", "AppxManifest.xml")) &&
                File.Exists(Path.Combine(directory.FullName, "UI", "EmojiFolderIcon.UI.csproj")))
                return directory.FullName;
        throw new DirectoryNotFoundException("Run the builder from the EmojiFolderIcon project directory.");
    }

    private static void Run(string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {executable}.");
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{executable} failed with exit code {process.ExitCode}.");
    }

    private static void CreateAssets(string iconPath, string destination)
    {
        Directory.CreateDirectory(destination);
        using var input = File.OpenRead(iconPath);
        var decoder = new IconBitmapDecoder(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var icon = decoder.Frames.OrderByDescending(frame => frame.PixelWidth).First();
        foreach (var (name, size) in new[] { ("StoreLogo.png", 50), ("Square150x150Logo.png", 150), ("Square44x44Logo.png", 44) })
        {
            var drawing = new DrawingVisual();
            using (var context = drawing.RenderOpen())
                context.DrawImage(icon, new Rect(0, 0, size, size));
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(drawing);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(destination, name));
            encoder.Save(file);
        }
    }

    private static void CreateManifest(string template, string output, string identity, string publisher,
        string publisherDisplay, string display, string version)
    {
        XNamespace foundation = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
        XNamespace uap = "http://schemas.microsoft.com/appx/manifest/uap/windows10";
        var document = XDocument.Load(template);
        var package = document.Root ?? throw new InvalidDataException("Manifest has no package element.");
        var identityElement = package.Element(foundation + "Identity")!;
        identityElement.SetAttributeValue("Name", identity);
        identityElement.SetAttributeValue("Publisher", publisher);
        identityElement.SetAttributeValue("Version", version);
        var properties = package.Element(foundation + "Properties")!;
        properties.Element(foundation + "DisplayName")!.Value = display;
        properties.Element(foundation + "PublisherDisplayName")!.Value = publisherDisplay;
        package.Element(foundation + "Applications")!.Element(foundation + "Application")!
            .Element(uap + "VisualElements")!.SetAttributeValue("DisplayName", display);
        document.Save(output);
    }
}
