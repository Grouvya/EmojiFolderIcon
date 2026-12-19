using System.IO;
using System.Text.Json;

namespace EmojiFolderIcon.Core;

/// <summary>Loads and atomically saves settings. I/O and JSON errors are propagated to the caller.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public string FilePath { get; }

    /// <param name="filePath">Optional full settings file path; defaults to LocalApplicationData\EmojiFolderIcon\settings.json.</param>
    public SettingsService(string? filePath = null)
    {
        if (filePath != null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            FilePath = Path.GetFullPath(filePath);
            return;
        }

        string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
            throw new InvalidOperationException("The local application data directory is unavailable.");
        FilePath = Path.Combine(localData, "EmojiFolderIcon", "settings.json");
    }

    /// <summary>Returns defaults only when the file or its parent directory does not exist.</summary>
    public UserSettings Load()
    {
        try
        {
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return ReadSettings(stream);
        }
        catch (FileNotFoundException) { return new UserSettings(); }
        catch (DirectoryNotFoundException) { return new UserSettings(); }
    }

    /// <summary>
    /// Writes a flushed sibling file and atomically replaces the destination. Existing invalid
    /// settings are never overwritten. Callers must coordinate concurrent writers.
    /// </summary>
    public void Save(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        UserSettings snapshot = Normalize(settings);
        string directory = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(directory);

        // Validate existing data and carry forward fields from newer versions even if the
        // caller constructed a fresh settings object rather than loading it first.
        UserSettings? existing = null;
        try
        {
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            existing = ReadSettings(stream);
        }
        catch (FileNotFoundException) { }

        if (existing != null)
        {
            snapshot.Version = Math.Max(snapshot.Version, existing.Version);
            if (existing.AdditionalProperties != null)
            {
                snapshot.AdditionalProperties ??= new();
                foreach (var item in existing.AdditionalProperties)
                    snapshot.AdditionalProperties.TryAdd(item.Key, item.Value);
            }
        }

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(snapshot, JsonOptions);
        string tempPath = Path.Combine(directory, "." + Path.GetFileName(FilePath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            if (existing == null)
                File.Move(tempPath, FilePath);
            else
                File.Replace(tempPath, FilePath, null);
            created = false;
        }
        catch (Exception error)
        {
            if (created)
            {
                try { File.Delete(tempPath); }
                catch (Exception cleanupError) { throw new AggregateException("Saving settings and cleaning up the temporary file both failed.", error, cleanupError); }
            }
            throw;
        }
    }

    private static UserSettings ReadSettings(Stream stream)
    {
        UserSettings? settings = JsonSerializer.Deserialize<UserSettings>(stream, JsonOptions);
        if (settings == null)
            throw new JsonException("Settings must be a JSON object.");
        return Normalize(settings);
    }

    private static UserSettings Normalize(UserSettings settings)
    {
        if (settings.Version < 1)
            throw new JsonException("The settings version must be positive.");
        if (settings.Favorites == null || settings.RecentEmojis == null ||
            settings.Theme == null || settings.BackgroundPreview == null || settings.Presets == null)
            throw new JsonException("Settings collections, theme, and background preview cannot be null.");
        if (settings.Presets.Any(p => p == null || string.IsNullOrWhiteSpace(p.Name) ||
            (string.IsNullOrWhiteSpace(p.Emoji) == (p.Image == null)) ||
            (p.Image != null && (p.Image.Length == 0 || p.Image.Length > 10 * 1024 * 1024)) ||
            p.Background < 0 || p.Background > 3 || p.Crop < 0 || p.Crop > 1 ||
            !double.IsFinite(p.Zoom) || p.Zoom < 1 || p.Zoom > 4 ||
            !double.IsFinite(p.CropX) || p.CropX < 0 || p.CropX > 1 ||
            !double.IsFinite(p.CropY) || p.CropY < 0 || p.CropY > 1 ||
            p.Tolerance < 0 || p.Tolerance > 100))
            throw new JsonException("A preset contains invalid data.");
        if (settings.Presets.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
            throw new JsonException("Preset names must be unique.");

        return new UserSettings
        {
            Version = settings.Version,
            Favorites = settings.Favorites.Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.Ordinal).ToList(),
            RecentEmojis = settings.RecentEmojis.Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.Ordinal).Take(UserSettings.MaxRecentEmojis).ToList(),
            Theme = settings.Theme,
            SelectedEmoji = settings.SelectedEmoji,
            PortableMode = settings.PortableMode,
            BackgroundPreview = settings.BackgroundPreview,
            Presets = settings.Presets,
            AdditionalProperties = settings.AdditionalProperties == null ? null : new(settings.AdditionalProperties)
        };
    }
}
