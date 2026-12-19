# Development Guide

## Project Structure

```
EmojiFolderIcon/
├── Core/                          # Library with core logic
│   ├── EmojiConverter.cs          # Renders emoji glyphs to .ico files
│   ├── ShellManager.cs            # Windows shell integration (desktop.ini)
│   ├── EmojiLibrary.cs            # Emoji catalog and categories
│   └── EmojiFolderIcon.Core.csproj
│
├── UI/                            # WPF desktop application
│   ├── MainWindow.xaml            # UI layout (XAML)
│   ├── MainWindow.xaml.cs         # Event handlers and UI logic
│   ├── App.xaml                   # Application configuration
│   ├── App.xaml.cs
│   ├── App.ico                    # Application icon
│   └── EmojiFolderIcon.UI.csproj
│
├── Tests/                         # Verification tests
│   ├── Program.cs                 # Test suite
│   └── TestRunner.csproj
│
├── publish/                       # Compiled binaries (ready to run)
│   ├── EmojiFolderIcon.UI.exe     # Main executable
│   ├── EmojiFolderIcon.Core.dll   # Core library
│   ├── *.dll                      # Dependencies (SkiaSharp, etc.)
│   ├── Run.bat                    # Batch launcher
│   └── Run.ps1                    # PowerShell launcher
│
├── plan.md                        # Original implementation plan
├── README.md                      # User-facing documentation
├── GETTING_STARTED.md             # Quick start guide
├── DEPLOYMENT.md                  # Distribution guide
├── CHANGELOG.md                   # Version history
├── DEVELOPMENT.md                 # This file
└── LICENSE                        # MIT License

```

## Technology Stack

| Component | Technology | Version | Purpose |
|-----------|-----------|---------|---------|
| Language | C# | 11.0 | Development language |
| Framework | .NET | 8.0 | Runtime & base libraries |
| UI Framework | WPF | 8.0 | Windows desktop UI |
| Graphics | SkiaSharp | 2.88.8 | Emoji rendering with color support |
| System Integration | P/Invoke | - | Windows shell APIs |
| IDE | Visual Studio / VSCode | - | Development environment |

## Key Classes & Components

### EmojiConverter (`Core/EmojiConverter.cs`)

**Purpose**: Renders Unicode emojis to multi-size `.ico` files with full color.

**Key Methods**:
- `ConvertToIcon(emoji, outputPath)` - Renders emoji to .ico file
- `RenderPng(emoji, outputPath, size)` - Renders to PNG for preview
- `RenderBitmapSource(emoji, size)` - Renders to WPF BitmapSource (for UI)

**Algorithm**:
1. Create 512x512 master surface with SkiaSharp
2. Load "Segoe UI Emoji" font with `EmbeddedBitmaps=true`
3. Render emoji glyph at 256px
4. Crop to non-transparent bounding box
5. For each size (16-256): scale, center, and render
6. Convert RGBA to straight-alpha BGRA (bottom-up for BMP)
7. Build BITMAPINFOHEADER for each size
8. Write multi-entry `.ico` file

**Why SkiaSharp?**
- System.Drawing and WPF don't access embedded color tables (CBDT/CPAL)
- SkiaSharp's `EmbeddedBitmaps=true` correctly extracts color emoji data
- Result: True full-color emoji instead of monochrome

### ShellManager (`Core/ShellManager.cs`)

**Purpose**: Integrates emoji icons with Windows Shell via `desktop.ini`.

**Key Methods**:
- `SetFolderIcon(folderPath, iconPath)` - Apply icon to folder
- `RemoveFolderIcon(folderPath)` - Remove icon and restore default
- `RefreshCache(folderPath)` - Toggle Read-only to force icon refresh

**How It Works**:
1. Create/update `desktop.ini` in target folder
2. Set `[.ShellClassInfo]` section with `IconResource=<full path to .ico>`
3. Apply Read-only attribute to folder (required by Windows)
4. Windows reads `desktop.ini` on next folder view and applies icon

**Windows Integration**:
- Uses P/Invoke to call `SetFileAttributes` and `GetFileAttributes`
- Read-only attribute acts as a "hint" for Windows to check `desktop.ini`
- Toggling attribute twice forces Windows to invalidate icon cache

### EmojiLibrary (`Core/EmojiLibrary.cs`)

**Purpose**: Maintains comprehensive emoji catalog organized by category.

**Data Structure**:
```csharp
Categories[] = new[] {
    ("Category Name", new[] { emojis }, new[] { keywords }),
    ...
}
```

**Features**:
- ~2,000 emojis from Windows 11 standard
- 7 categories: Smileys, People, Animals, Food, Activities, Travel, Objects, Symbols
- De-duplication via HashSet
- Searchable by emoji character or keywords

### MainWindow (UI/MainWindow.xaml.cs)

**Purpose**: WPF interface for user interactions.

**Components**:
- **TxtSearch**: TextBox for emoji filtering
- **EmojiList**: ListBox displaying filtered emojis
- **BtnSelectFolder**: Opens folder picker dialog
- **TxtSelectedFolder**: Displays selected folder path
- **BtnApply**: Applies selected emoji to folder
- **BtnRemove**: Removes custom icon from folder
- **BtnRefresh**: Forces Windows icon cache refresh

**Event Handlers**:
- `TxtSearch_TextChanged` - Filters emoji list
- `BtnSelectFolder_Click` - Opens folder browser dialog
- `BtnApply_Click` - Generates icon and applies to folder
- `BtnRemove_Click` - Removes icon from folder
- `BtnRefresh_Click` - Toggles folder Read-only attribute

## Building & Testing

### Prerequisites
1. Install .NET 8.0 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
2. Install Visual Studio 2022 (optional, can use VSCode)
3. Clone/download the repository

### Build Commands

**Restore Dependencies**
```bash
dotnet restore
```

**Build in Debug Mode**
```bash
dotnet build --configuration Debug
```

**Build in Release Mode**
```bash
dotnet build --configuration Release
```

**Publish to publish Folder**
```bash
dotnet publish UI --configuration Release --output ./publish
```

**Run Tests**
```bash
cd Tests
dotnet run
```

Expected output:
```
Starting Verification Tests...
Test 1: Converting emoji to .ico...
SUCCESS: Icon file created.
Test 2: Applying icon to folder...
SUCCESS: desktop.ini created.
SUCCESS: desktop.ini content is correct.
Test 3: Attribute check
SUCCESS: Folder marked as Read-only.

All tests completed successfully!
```

### Test Coverage

**Test Suite** (`Tests/Program.cs`):
1. ✅ Icon generation (EmojiConverter)
2. ✅ desktop.ini creation (ShellManager)
3. ✅ Read-only attribute setting
4. ✅ File content validation

**Manual Testing Checklist**:
- [ ] Launch app without errors
- [ ] Search filters work correctly
- [ ] Folder selection dialog opens
- [ ] Icon applies to folder (visible in Explorer)
- [ ] Icon persists after app restart
- [ ] Remove button deletes desktop.ini
- [ ] Refresh cache button works
- [ ] Multiple folders can have different icons
- [ ] No errors when folder is in use

## Common Development Tasks

### Add New Emojis

Edit `Core/EmojiLibrary.cs`:
```csharp
("Category Name", new[]
{
    "😀", "😃", "😄",  // Add new emojis here
    // ...
}, new[] { 
    "smile", "happy", "laughing",  // And matching keywords
    // ...
}),
```

Then rebuild:
```bash
dotnet build
```

### Add New UI Features

1. Edit `UI/MainWindow.xaml` to add controls
2. Add event handlers in `UI/MainWindow.xaml.cs`
3. Use `_converter` and `_shellManager` instances
4. Test the feature
5. Update documentation

### Optimize Icon Size

In `Core/EmojiConverter.cs`, adjust:
```csharp
private const int MasterSize = 512;        // Resolution of master render
private const float MasterFontSize = 256f; // Font size for rendering
private const float FitRatio = 0.86f;      // Glyph padding (0-1)
private static readonly int[] IconSizes = { 16, 24, 32, 48, 64, 128, 256 }; // Icon sizes
```

Smaller `FitRatio` = more padding, larger emojis in preview.

### Debug Icon Issues

Add debug output to `EmojiConverter.cs`:
```csharp
Console.WriteLine($"Master render: {master.Width}x{master.Height}");
Console.WriteLine($"Bounds: minX={master.MinX}, minY={master.MinY}");
Console.WriteLine($"Has glyph: {master.HasGlyph}");
```

### Test Shell Integration

```csharp
var shell = new ShellManager();
shell.SetFolderIcon(@"C:\TestFolder", @"C:\test.ico");

// Verify desktop.ini
string iniPath = Path.Combine(@"C:\TestFolder", "desktop.ini");
Console.WriteLine(File.ReadAllText(iniPath));

// Check Read-only flag
FileAttributes attrs = File.GetAttributes(@"C:\TestFolder");
Console.WriteLine($"Read-only: {(attrs & FileAttributes.ReadOnly) != 0}");
```

## Performance Considerations

### Icon Generation
- **Master render**: 512x512 cached once
- **Per-size rendering**: ~1-2ms each (7 sizes = ~10-14ms total)
- **File I/O**: ~50-100ms (depends on disk speed)
- **Total**: ~100-150ms per icon

### UI Responsiveness
- Emoji search filters ~2,000 emojis in <10ms
- Icon application should run on background thread (future improvement)
- Consider progress indicator for slow disks

### Memory Usage
- Core library: ~5MB
- UI + SkiaSharp: ~20-30MB
- Generated icons: ~300KB each (stored on disk, not memory)

## Known Issues & Limitations

### Windows Limitations
- **Icon cache aggressiveness**: Windows caches icons heavily. Refresh may not be immediate.
- **System folders**: Can't customize `C:\Windows`, `C:\Program Files` without admin
- **Network folders**: Icon files must be local; can't point to network .ico files
- **Cloud sync**: Synced folders (OneDrive, etc.) may lose icons

### Implementation Gaps
- No undo history (icons are permanent until manually removed)
- No automatic update mechanism
- No command-line interface
- No dark mode in UI
- Limited error messages for edge cases

### Future Improvements
- Background thread for icon application
- Persistent mapping database (enable undo)
- Cloud sync support
- MSIX installer
- Windows Store listing
- Auto-updater
- Advanced UI (dark mode, favorites, collections)

## Contributing Guidelines

### Code Style
- Use C# 11 features where appropriate
- Follow .NET naming conventions (PascalCase for public, camelCase for private)
- Add XML documentation comments for public methods
- Keep methods focused and reasonably small

### Commit Messages
```
[Component] Brief description

Detailed explanation of change and why it's needed.
Fixes #123 (if applicable)
```

Example:
```
[Core] Improve emoji search performance

Optimize EmojiLibrary filtering to use binary search instead of linear scan.
Improves search response from 50ms to <5ms with 2000 emojis.
```

### Pull Request Process
1. Create a feature branch: `git checkout -b feature/my-feature`
2. Implement changes with tests
3. Update documentation
4. Verify all tests pass: `dotnet test`
5. Submit PR with description
6. Address review feedback

## Debugging

### Visual Studio Debugger
1. Open solution in Visual Studio 2022
2. Set breakpoints in code
3. Press F5 to start debugging
4. Use Watch window to inspect variables

### Console Output
Add debug prints:
```csharp
Console.WriteLine($"Debug: {variable}");
```

Visible when running from terminal.

### Event Log
Check Windows Event Log for shell-related errors:
- Event Viewer → Windows Logs → System

## Performance Profiling

### CPU Usage
```bash
dotnet build --configuration Release
# Run with profiler (Windows Performance Toolkit)
```

### Memory Leaks
- Use Visual Studio Profiler
- Monitor for large allocations in `RenderMaster`
- Ensure `using` statements dispose SkiaSharp objects

## Resources & References

- [.NET 8.0 Documentation](https://docs.microsoft.com/dotnet/core/whats-new/dotnet-8)
- [SkiaSharp Documentation](https://docs.microsoft.com/en-us/xamarin/xamarin-forms/user-interface/graphics/skiasharp/)
- [Windows Icon Format (.ICO)](https://en.wikipedia.org/wiki/ICO_(file_format))
- [Windows desktop.ini Reference](https://docs.microsoft.com/en-us/windows/win32/shell/how-to-customize-folders-with-desktop-ini)
- [P/Invoke.net](http://pinvoke.net/) - Windows API signatures

## License

This project is licensed under the MIT License - see LICENSE file for details.

---

**Happy coding! 🚀**
