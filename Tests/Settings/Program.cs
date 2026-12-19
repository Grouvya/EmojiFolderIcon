using System.Text.Json;
using EmojiFolderIcon.Core;

string root = Path.Combine(Directory.GetCurrentDirectory(), "settings-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var service = new SettingsService(Path.Combine(root, "nested", "settings.json"));
    var defaults = service.Load();
    Check(defaults.Theme == "Light" && defaults.Favorites.Count == 0 &&
          defaults.RecentEmojis.Count == 0 && defaults.BackgroundPreview == "Keep" &&
          !defaults.PortableMode && defaults.SelectedEmoji == null, "Defaults");

    defaults.AddFavorite("😀");
    defaults.AddFavorite("😀");
    defaults.AddFavorite("🦊");
    Check(defaults.RemoveFavorite("🦊") && !defaults.RemoveFavorite("🦊"), "Favorite removal");
    for (int i = 0; i < UserSettings.MaxRecentEmojis + 5; i++)
        defaults.AddRecentEmoji("emoji-" + i);
    defaults.AddRecentEmoji("emoji-10");
    defaults.Theme = "Nordic Forest";
    defaults.SelectedEmoji = "😀";
    defaults.PortableMode = true;
    defaults.BackgroundPreview = "Black";
    defaults.Presets.Add(new UserSettings.IconPreset { Name = "Rocket", Emoji = "🚀" });
    defaults.Presets.Add(new UserSettings.IconPreset
    {
        Name = "Image", Image = new byte[] { 1, 2, 3 }, Background = 3, Crop = 1,
        Zoom = 2, CropX = 0.1, CropY = 0.9, Tolerance = 30
    });
    service.Save(defaults);
    var loaded = service.Load();
    Check(loaded.Favorites.SequenceEqual(new[] { "😀" }) &&
          loaded.RecentEmojis.Count == UserSettings.MaxRecentEmojis &&
          loaded.RecentEmojis[0] == "emoji-10" &&
          loaded.RecentEmojis.Count(x => x == "emoji-10") == 1 &&
          loaded.Theme == "Nordic Forest" && loaded.SelectedEmoji == "😀" &&
          loaded.PortableMode && loaded.BackgroundPreview == "Black" &&
          loaded.Presets.Count == 2 && loaded.Presets[0].Emoji == "🚀" &&
          loaded.Presets[1].Image!.SequenceEqual(new byte[] { 1, 2, 3 }) &&
          loaded.Presets[1].Background == 3 &&
          loaded.Presets[1].Zoom == 2, "Round trip");
    Throws<JsonException>(() => service.Save(new UserSettings
    {
        Presets = new() { new UserSettings.IconPreset { Name = "Invalid", Emoji = "x", Image = new byte[] { 1 } } }
    }), "Invalid preset rejected");
    Check(service.Load().Presets.Count == 2, "Invalid preset did not overwrite settings");

    loaded.Theme = "Dark";
    service.Save(loaded);
    Check(service.Load().Theme == "Dark", "Atomic replacement");
    Check(!Directory.EnumerateFiles(Path.GetDirectoryName(service.FilePath)!, "*.tmp").Any(), "No temporary files after success");

    File.WriteAllText(service.FilePath, """
        {"Version":7,"Theme":"Future","RecentEmojis":["a","a","b"],"FutureOption":{"value":42}}
        """);
    loaded = service.Load();
    Check(loaded.Version == 7 && loaded.RecentEmojis.SequenceEqual(new[] { "a", "b" }) &&
          loaded.Favorites.Count == 0, "Version-tolerant load and defaults");
    service.Save(new UserSettings { Theme = "Updated" });
    using (var json = JsonDocument.Parse(File.ReadAllText(service.FilePath)))
        Check(json.RootElement.GetProperty("Version").GetInt32() == 7 &&
              json.RootElement.GetProperty("FutureOption").GetProperty("value").GetInt32() == 42,
              "Future fields preserved even with fresh model");

    foreach (string corrupt in new[] { "{broken", "null", "{\"Favorites\":null}", "{\"Version\":0}" })
    {
        File.WriteAllText(service.FilePath, corrupt);
        Throws<JsonException>(() => service.Load(), "Corrupt read");
        Throws<JsonException>(() => service.Save(new UserSettings()), "Corrupt overwrite");
        Check(File.ReadAllText(service.FilePath) == corrupt, "Corrupt data retained");
    }

    File.WriteAllText(service.FilePath, "{\"Theme\":\"Locked\"}");
    using (new FileStream(service.FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    {
        Throws<IOException>(() => service.Load(), "Unreadable settings");
        Throws<IOException>(() => service.Save(new UserSettings()), "Locked settings");
    }
    Check(service.Load().Theme == "Locked", "Locked data retained");

    File.SetAttributes(service.FilePath, File.GetAttributes(service.FilePath) | FileAttributes.ReadOnly);
    try
    {
        Throws<UnauthorizedAccessException>(() => service.Save(new UserSettings()), "Replace failure");
        Check(!Directory.EnumerateFiles(Path.GetDirectoryName(service.FilePath)!, "*.tmp").Any(), "Temporary file cleaned after failure");
    }
    finally { File.SetAttributes(service.FilePath, File.GetAttributes(service.FilePath) & ~FileAttributes.ReadOnly); }
    Check(service.Load().Theme == "Locked", "Replacement failure retained original");

    string blockingFile = Path.Combine(root, "not-a-directory");
    File.WriteAllText(blockingFile, "preserve");
    Throws<IOException>(() => new SettingsService(Path.Combine(blockingFile, "settings.json")).Save(new()), "Directory failure");
    Check(File.ReadAllText(blockingFile) == "preserve", "Directory failure retained data");
    Throws<ArgumentException>(() => loaded.AddRecentEmoji(" "), "Reject blank emoji");
    Console.WriteLine("All settings checks passed.");
}
finally
{
    Directory.Delete(root, recursive: true);
}

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception("Failed: " + name);
}

static void Throws<T>(Action action, string name) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name + ": " + name);
}
