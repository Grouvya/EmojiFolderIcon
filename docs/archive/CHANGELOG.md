# Changelog

All notable changes to this project will be documented in this file.

## [2.0.0] - 2024-12-19

### Added
- **UI Redesign**
  - Modern grid-based emoji picker (instead of list view)
  - WrapPanel layout for responsive emoji display
  - Larger emoji buttons (70x70px) with better hover effects
  - Improved visual hierarchy with styled sections

- **Search Enhancements**
  - Keyword-based emoji search (search by name like "smile", "animal", "food")
  - Multi-field search: searches emoji character, keywords, AND categories
  - Real-time filtering as you type
  - Helpful search tips in the UI

- **UI/UX Improvements**
  - Modern dark header inspired by BillTracker design
  - Rounded corners and subtle shadows on buttons
  - Color-coded action buttons (green for apply, red for remove, orange for refresh)
  - Hover effects for better interactivity
  - Better visual feedback on button presses
  - Improved typography and spacing
  - Scrollable emoji grid with max-height constraint

- **Styling & Design**
  - Applied color scheme from BillTracker reference (blues, greens, grays)
  - Custom button styles with hover animations
  - Modern card-based layout design
  - Better section organization with clear labels
  - Improved accessibility with better contrast

### Changed
- Replaced ListBox with ItemsControl + WrapPanel for grid display
- Updated emoji storage from string array to EmojiItem objects with metadata
- Enhanced search algorithm to match keywords instead of just character containment
- Improved window size (1100x750) for better grid display
- Refined folder selection section layout

### Technical Details
- **New Class**: `EmojiItem` - stores emoji, keyword, and category
- **Updated Method**: `LoadEmojis()` - builds emoji items and filters by search
- **New Handler**: `EmojiButton_Click()` - handles emoji selection with visual feedback
- **Resource Dictionary**: Added modern button styles and hover effects

### Maintained
- All core functionality from v1.0.0
- Full emoji library (~2,000 emojis in 7 categories)
- Folder icon application/removal functionality
- Icon cache refresh capability
- Complete backward compatibility with existing folder customizations

### Dependencies (Unchanged)
- .NET 8.0 / WPF
- SkiaSharp 2.88.8
- System.Drawing.Common 8.0.0
- Vortice.Direct2D1 3.9.0

---

## [1.0.0] - 2024-12-19

### Added
- **Core Functionality**
  - Emoji-to-ICO converter using SkiaSharp with full color support
  - Windows Shell integration via `desktop.ini` configuration
  - Multi-size icon generation (16x16, 24x24, 32x32, 48x48, 64x64, 128x128, 256x256)
  
- **User Interface**
  - WPF-based GUI with searchable emoji gallery
  - Folder selection dialog with path display
  - Real-time emoji search filtering
  - One-click icon application/removal
  - Cache refresh button for Windows icon cache management

- **Features**
  - Support for ~2,000 Windows 11 emojis
  - Organized emoji categories (Smileys, Animals, Food, Activities, Travel, Objects, Symbols)
  - Automatic icon file management with UUID-based naming
  - Read-only folder attribute toggle for cache invalidation

- **Testing & Verification**
  - Automated test suite verifying icon generation
  - `desktop.ini` creation and content validation
  - File attribute verification

- **Documentation**
  - Comprehensive README with usage instructions
  - Getting Started guide for new users
  - Troubleshooting section for common issues
  - Technical architecture documentation
  - License and contribution guidelines

### Technical Details
- **Language**: C# 11.0
- **Framework**: .NET 8.0 / WPF
- **Graphics**: SkiaSharp 2.88.8 for emoji rendering
- **Platform**: Windows 10/11 (x64)
- **Dependencies**: 
  - System.Drawing.Common 8.0.0
  - Vortice.Direct2D1 3.9.0 (required by SkiaSharp)

### Known Limitations
- Windows-only (relies on shell integration APIs)
- Requires Segoe UI Emoji font (standard on Windows 10/11)
- No undo history (icons are permanent until manually removed)
- Icon cache can be aggressive; refresh may require restart

### Future Roadmap
- v2.0: **[COMPLETED]** Grid-based UI with keyword search
- v2.1: Undo/history tracking
- v2.2: Custom background colors for emoji
- v2.3: Favorites and collections
- v3.0: Cloud sync support
- v3.1: Command-line interface

---

## Version History

### Pre-release
- Core library implementation
- UI framework setup
- Icon generation testing
- Shell integration verification

---

## Migration Guide

### From v1.0 to v2.0
No breaking changes. The new grid-based UI provides the same functionality with:
- Faster emoji discovery through keyword search
- Better visual organization
- Improved user experience

All existing folder customizations remain valid and unchanged.

---

## Support

For bug reports or feature requests, please refer to the main repository.

