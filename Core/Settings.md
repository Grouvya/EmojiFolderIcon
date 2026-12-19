# Settings persistence

`EmojiFolderIcon.Core.SettingsService` can be used without UI dependencies:

```csharp
var service = new SettingsService(); // optional full file path for tests
UserSettings settings = service.Load();
settings.AddFavorite("😀");
settings.AddRecentEmoji("😀");
settings.SelectedEmoji = "😀";
settings.Theme = "Dark";
settings.PortableMode = true;
settings.BackgroundPreview = "Keep"; // also "White" or "Black"
service.Save(settings);
```

The default path is `%LOCALAPPDATA%\EmojiFolderIcon\settings.json`;
`FilePath` exposes the resolved path. The model also provides `Favorites`,
`RecentEmojis` (newest first, at most `MaxRecentEmojis`), `RemoveFavorite`,
`Version`, and `AdditionalProperties`. Loading a missing file returns defaults.
Unknown JSON fields and newer positive version numbers survive saves. Blank and
duplicate list entries are removed and recents bounded on load and save.

Malformed JSON, invalid settings and I/O failures throw; callers should present
the error and not replace the file with defaults. Save checks existing data,
writes and flushes a unique sibling file, then atomically moves or replaces it;
it does not delete the original on failure. An unsupported filesystem can reject
atomic replacement, in which case the error is propagated rather than falling
back to a destructive write. Coordinate concurrent writers externally; this API
does not provide conflict detection or synchronize across processes. Atomic file
replacement does not guarantee directory metadata durability across power loss.

Run the isolated, dependency-free test executable from its project directory:

```powershell
Set-Location F:\Development\EmojiFolderIcon\Tests\Settings
dotnet run --project Settings.csproj
```

It compiles the same settings source files directly and creates disposable test
data under its current directory, never in the user's settings directory.
