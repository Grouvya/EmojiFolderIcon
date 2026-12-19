# EmojiFolderIcon 🎨

Apply beautiful emoji as custom folder icons on Windows. No complex configuration—just search, select, and apply!

**Version 2.0.0** features a modern grid-based emoji picker with powerful keyword search!

## ✨ Features

🎨 **Grid-Based Emoji Picker** - Browse 2,000+ emojis in a responsive grid layout  
🔍 **Smart Keyword Search** - Search emojis by name ("smile"), category ("animal"), or emoji character  
✅ **Full-Color Emoji Icons** - True color rendering using Segoe UI Emoji font via SkiaSharp  
📁 **Easy Folder Selection** - Simple folder picker dialog  
⚡ **Quick Apply/Remove** - One-click icon application or removal  
🔄 **Cache Refresh** - Force Windows to refresh icon cache  
📦 **Multi-Size Icons** - Auto-generates 7 icon variants (16x16 to 256x256)  
🎯 **Modern UI** - Professional design inspired by modern desktop applications  
👁️ **Live Preview and Themes** - Preview your selection and choose a light, dark, or colorful theme  
🖼️ **Custom Images** - Use your own image instead of an emoji  

## System Requirements

- **Windows 10/11** (requires shell integration support)
- **.NET 8.0 Runtime** for framework-dependent builds; not needed for the portable build
- Administrator privileges recommended for some operations

## Quick Start

### Pre-built Executable
1. Extract the Windows x64 portable ZIP to a writable folder.
2. Run `EmojiFolderIcon.UI.exe`; no .NET installation is required.

Newly generated icon files are saved in the selected folder, and `desktop.ini`
references them by relative path. Keep both files with the folder to retain its icon
when moving it. Previously applied icons are not migrated.

### From Source
1. Install [.NET 8.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
2. Clone/download this repository
3. Run one of the build scripts:
   ```powershell
   # PowerShell (Windows)
   .\build.ps1 -Publish
   
   # Command Prompt
   build.bat
   
   # Or manual dotnet CLI
   dotnet build --configuration Release
   ```

To build the self-contained Windows x64 portable executable:

```powershell
dotnet publish .\UI\EmojiFolderIcon.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\dist\EmojiFolderIcon-portable-win-x64
```

## Usage Guide

### 1. Search for Emojis 🔍
Type in the search box to find emojis by:
- **Keyword**: "smile", "animal", "food", "heart"
- **Category**: "Animals", "Food & Drink", "Activities"
- **Character**: Type the emoji directly

### 2. Select a Folder 📁
Click **Browse** under **Target folder** to choose the target folder.

### 3. Apply Icon ✅
1. Click an emoji to select it, or click **Browse** under **Custom image**
2. Check the preview below the gallery and click **Apply icon**
3. Windows applies the emoji as the folder icon

### 4. Remove or Refresh 🔄
- Click "❌ Remove Icon" to restore the default folder icon
- Click "🔄 Refresh Cache" to force Windows to reload the icon

## v2.0 What's New

✨ **Modern Grid Layout** - Replaced list view with responsive grid for better emoji discovery  
🔍 **Keyword Search** - Search emojis by name, keyword, or category  
🎨 **Professional Styling** - Modern design inspired by applications like BillTracker  
🎯 **Better UX** - Hover effects, color-coded buttons, helpful tips  
💚 **Same Core** - Full backward compatibility with v1.0 customizations  

**See [GRID_UI_GUIDE.md](GRID_UI_GUIDE.md) for detailed grid UI documentation.**

## Supported Emojis

~2,000 Windows 11 emojis organized in 7 categories:
- 😀 **Smileys & Emotion** (87 emojis)
- 👋 **People & Body** (120+ emojis)
- 🐶 **Animals & Nature** (150+ emojis)
- 🍎 **Food & Drink** (110+ emojis)
- ⚽ **Activities & Travel** (200+ emojis)
- 🏠 **Objects** (200+ emojis)
- ❤️ **Symbols** (200+ emojis)

## Project Structure

```
EmojiFolderIcon/
├── Core/                          # Core library (C#)
│   ├── EmojiLibrary.cs           # Emoji data with keywords
│   ├── EmojiConverter.cs          # Emoji → ICO conversion
│   ├── ShellManager.cs            # Windows shell integration
│   └── EmojiFolderIcon.Core.csproj
├── UI/                            # WPF User Interface
│   ├── MainWindow.xaml            # Modern grid-based layout
│   ├── MainWindow.xaml.cs         # Grid UI logic
│   ├── App.xaml                   # Application configuration
│   └── EmojiFolderIcon.UI.csproj
├── Tests/                         # Unit tests
├── publish/                       # Compiled binaries
├── CHANGELOG.md                   # Version history
├── GRID_UI_GUIDE.md              # Grid UI documentation
├── VISUAL_COMPARISON.md           # v1.0 vs v2.0 comparison
├── build.ps1                      # PowerShell build script
├── build.bat                      # Batch build script
└── README.md                      # This file
```

## Technical Details

### Technology Stack
- **Language**: C# 11.0
- **UI Framework**: WPF (Windows Presentation Foundation)
- **Graphics**: SkiaSharp 2.88.8 for emoji rendering
- **Target Framework**: .NET 8.0 / .NET 8.0-windows
- **Platform**: Windows 10/11 (x64)

### Architecture
- **Core Library**: Handles emoji conversion and shell integration
- **UI Layer**: WPF with responsive grid layout
- **Data Model**: EmojiItem class with emoji, keyword, and category
- **Search**: Real-time LINQ-based filtering with multi-field matching

## Building from Source

### Requirements
- .NET 8.0 SDK or later
- Windows 10/11

### Build Steps

**Option 1: PowerShell (Recommended)**
```powershell
# Clean, build, and publish
.\build.ps1 -Clean -Publish

# Just build (output in UI/bin/Release/net8.0-windows/)
.\build.ps1
```

**Option 2: Command Prompt**
```batch
# Full build with publish
build.bat
```

**Option 3: Manual dotnet CLI**
```bash
# Build Core
cd Core
dotnet build --configuration Release

# Build UI
cd ../UI
dotnet build --configuration Release

# Publish (optional)
dotnet publish --configuration Release --output ../publish
```

## Troubleshooting

### Q: Search doesn't show any results
**A**: Make sure you're typing in the search box and try searching for common terms like "smile" or leave it blank to see all emojis.

### Q: Emojis appear as boxes
**A**: Ensure Segoe UI Emoji font is installed (standard on Windows 10/11). Update to latest Windows.

### Q: Icon doesn't update in Explorer
**A**: Click "🔄 Refresh Cache" or restart Windows Explorer (End Task in Task Manager).

### Q: Need administrator rights
**A**: Some folder operations may require administrator privileges. Run the app as administrator if needed.

### Q: .NET Runtime not found
**A**: Download and install [.NET 8.0 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).

## Documentation

- **[GETTING_STARTED.md](GETTING_STARTED.md)** - First-time setup guide
- **[GRID_UI_GUIDE.md](GRID_UI_GUIDE.md)** - Comprehensive grid UI documentation
- **[VISUAL_COMPARISON.md](VISUAL_COMPARISON.md)** - v1.0 vs v2.0 UI comparison
- **[DEVELOPMENT.md](DEVELOPMENT.md)** - Technical architecture and contributing
- **[DEPLOYMENT.md](DEPLOYMENT.md)** - Publishing and distribution guide
- **[CHANGELOG.md](CHANGELOG.md)** - Complete version history
- **[UI_IMPLEMENTATION_SUMMARY.md](UI_IMPLEMENTATION_SUMMARY.md)** - Detailed implementation notes

## Roadmap

**v2.0** ✅ **Complete**
- Grid-based emoji picker
- Keyword search
- Modern UI design

**v2.1** - Planned
- Undo/history tracking
- Recently used emojis

**v2.2** - Planned
- Custom background colors for emojis
- Emoji collections/favorites

**v3.0** - Planned
- Cloud sync support
- Command-line interface (CLI)

## License

This project is licensed under the **MIT License** - see [LICENSE](LICENSE) file for details.

## Contributing

Contributions are welcome! Please feel free to:
- Report bugs via GitHub Issues
- Suggest features or improvements
- Submit pull requests
- Improve documentation

## Technical Notes

### How It Works
1. App reads emoji from library
2. Renders emoji to PNG using SkiaSharp
3. Converts PNG to multi-size ICO file
4. Creates `desktop.ini` in target folder
5. Sets ICO path in `desktop.ini`
6. Sets folder attributes to read-only (triggers cache refresh)

### Why Read-Only?
Windows caches folder icons. Setting the folder to read-only triggers a cache invalidation, forcing Windows to reload the icon from `desktop.ini`.

### Emoji Keywords
Each emoji has an associated keyword for searching (e.g., "smile", "animal", "pizza"). Keywords come from the EmojiLibrary and enable smart filtering.

## Credits

- **SkiaSharp** - Graphics rendering library
- **Windows Shell** - Folder icon integration
- **Segoe UI Emoji** - Emoji font

## Support & Contact

For issues, questions, or suggestions:
- 📧 Check the repository issues section
- 📖 Refer to the documentation files
- 🔧 See DEVELOPMENT.md for technical details

---

**Made with ❤️ for Windows users who love emoji**

**Current Version**: 2.0.0  
**Last Updated**: December 19, 2024

4. **Remove Icon**
   - Select the folder (the one you previously customized)
   - Click "Remove Icon" to restore the default folder appearance

5. **Refresh Cache**
   - If Windows doesn't update the icon immediately, click "Refresh Cache"
   - This toggles the folder's Read-only attribute to force a refresh

## How It Works

### Core Components

**EmojiConverter**
- Renders emoji glyphs using SkiaSharp's embedded bitmap font support
- Generates high-resolution master render (512x512)
- Scales and centers glyph for each icon size (16–256px)
- Outputs multi-size `.ico` files in BITMAPINFOHEADER format with 32bpp color + alpha

**ShellManager**
- Creates `desktop.ini` file in the target folder
- Sets `IconResource` to point to the generated `.ico` file
- Applies the Read-only attribute to the folder (required by Windows)
- Implements cache refresh by toggling the Read-only flag

**EmojiLibrary**
- Complete Windows 11 emoji catalog (~2,000 emojis)
- Organized by standard categories
- De-duplicated, order-preserved access to all glyphs

### Generated Files
- **Icon Files**: `icon_<UUID>.ico` stored in `AppData\Local\EmojiFolderIcon\icons`
- **desktop.ini**: Created in each customized folder
- **Mapping Data**: Optional persistent storage for undo functionality (future feature)

## Troubleshooting

### Icon doesn't appear immediately
- Click "Refresh Cache" to force Windows to reload
- Restart File Explorer
- Wait a few seconds (Windows caches icons aggressively)

### "Access Denied" errors
- Run as Administrator if applying icons to system folders
- Ensure the folder is not write-protected by an external process

### Missing dependencies
- Ensure `.NET 8.0 Runtime` is installed
- If using the publish folder, all dependencies are included

## Architecture

```
EmojiFolderIcon/
├── Core/
│   ├── EmojiConverter.cs      # Renders emoji → .ico files
│   ├── ShellManager.cs         # Windows shell integration
│   └── EmojiLibrary.cs         # Emoji catalog
├── UI/
│   ├── MainWindow.xaml         # WPF UI
│   └── MainWindow.xaml.cs      # Event handlers & logic
├── Tests/
│   └── Program.cs              # Verification tests
└── publish/
    └── EmojiFolderIcon.UI.exe  # Compiled executable
```

## Development

### Running Tests
```bash
cd Tests
dotnet run
```

This verifies:
- Icon generation works correctly
- `desktop.ini` is properly created
- Read-only attribute is applied

### Building Release
```bash
dotnet build --configuration Release
dotnet publish UI --configuration Release --output ./publish
```

## Known Limitations

- **Windows Only**: Shell integration relies on Windows-specific APIs
- **Font Dependency**: Relies on "Segoe UI Emoji" font (standard on Windows 10/11)
- **No Undo History**: Removed icons cannot be recovered (feature planned for v2)
- **Icon Cache**: Windows caches icons aggressively; refresh may require restart

## Technical Notes

### Why SkiaSharp?
System.Drawing and WPF's TextFormattedText render Segoe UI Emoji as monochrome because they don't access the font's color bitmap tables (CBDT/CPAL). SkiaSharp, with `EmbeddedBitmaps` enabled, correctly extracts and renders full-color emoji glyphs.

### Why desktop.ini?
Windows folder icons are configured via `desktop.ini` with the `IconResource` key. This is the standard, supported method and requires no shell extensions or registry hacks.

### Multi-Size Icons
The `.ico` file format requires separate entries for different sizes. We generate 7 sizes (16–256px) so Windows can pick the best one for each context (taskbar, Explorer, shortcuts, etc.).

## Future Enhancements

- 📋 Undo/Remove history
- 🎨 Custom color backgrounds
- 🏷️ Favorites/collections
- 🌐 Cloud sync for icon mappings
- 🔧 Command-line interface
- 📦 MSIX installer with Windows Store integration

## License

This project is provided as-is for personal use. Modify and distribute freely, but include attribution.

## Contributing

Found a bug or have a suggestion? Open an issue or submit a pull request!

---

**Made with ❤️ for Windows**
