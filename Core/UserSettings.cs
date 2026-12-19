using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmojiFolderIcon.Core;

/// <summary>Preferences stored by <see cref="SettingsService"/>.</summary>
public sealed class UserSettings
{
    public const int CurrentVersion = 1;
    public const int MaxRecentEmojis = 30;

    public int Version { get; set; } = CurrentVersion;
    public List<string> Favorites { get; set; } = new();
    public List<string> RecentEmojis { get; set; } = new();
    public string Theme { get; set; } = "Light";
    public string? SelectedEmoji { get; set; }
    public bool PortableMode { get; set; }
    public string BackgroundPreview { get; set; } = "Keep";
    public List<IconPreset> Presets { get; set; } = new();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; set; }

    /// <summary>Adds an emoji to the front of the recent list, removing duplicates and older entries.</summary>
    public void AddRecentEmoji(string emoji)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(emoji);
        RecentEmojis ??= new();
        RecentEmojis.RemoveAll(item => string.Equals(item, emoji, StringComparison.Ordinal));
        RecentEmojis.Insert(0, emoji);
        if (RecentEmojis.Count > MaxRecentEmojis)
            RecentEmojis.RemoveRange(MaxRecentEmojis, RecentEmojis.Count - MaxRecentEmojis);
    }

    public sealed class IconPreset
    {
        public string Name { get; set; } = "";
        public string? Emoji { get; set; }
        public byte[]? Image { get; set; }
        public int Background { get; set; }
        public int Crop { get; set; }
        public double Zoom { get; set; } = 1;
        public double CropX { get; set; } = 0.5;
        public double CropY { get; set; } = 0.5;
        public int Tolerance { get; set; } = 16;
    }

    /// <summary>Adds a favorite once, retaining its original position if already present.</summary>
    public void AddFavorite(string emoji)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(emoji);
        Favorites ??= new();
        if (!Favorites.Contains(emoji, StringComparer.Ordinal))
            Favorites.Add(emoji);
    }

    public bool RemoveFavorite(string emoji)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(emoji);
        return Favorites?.RemoveAll(item => string.Equals(item, emoji, StringComparison.Ordinal)) > 0;
    }
}
