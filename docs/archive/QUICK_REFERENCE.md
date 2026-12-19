# 🎨 EmojiFolderIcon v2.0 - Quick Reference

## 🚀 Launch
```
publish/EmojiFolderIcon.UI.exe
```

## 🔍 Search Examples

| Search Term | Results |
|------------|---------|
| `smile` | 😀 😃 😄 😁 😆 😅 🤣 😂 🙂 😇 |
| `animal` | 🐶 🐱 🐭 🐹 🐰 🦊 🐻 🐼 ... |
| `❤️` | ❤️ 🧡 💛 💚 💙 💜 🖤 🤍 🤎 💔 |
| `pizza` | 🍕 |
| `Food` | 🍏 🍎 🍌 🍕 🍔 🍜 ☕ 🍰 ... |
| `Activity` | ⚽ 🏀 🎾 🎮 🎪 ... |
| (empty) | All 2,000+ emojis |

## 🛠️ Build

**PowerShell**:
```powershell
.\build.ps1 -Publish
```

**Command Prompt**:
```batch
build.bat
```

**Manual**:
```bash
cd Core && dotnet build -c Release
cd ../UI && dotnet build -c Release
```

## 📋 Steps to Apply Icon

1. **Search** - Type emoji name or category
2. **Select** - Click emoji in grid
3. **Choose** - Click "📁 Browse..." and pick folder
4. **Apply** - Click "✅ Apply Icon"
5. **Done** - Folder icon updated!

## 🎯 UI Sections

**Header**: Dark background, app title  
**Search**: Find emojis by keyword or character  
**Grid**: 2,000+ emojis in responsive layout  
**Folder**: Select target folder for icon  
**Actions**: Apply, Remove, or Refresh cache  

## 🎨 Colors

- **Green** ✅ Apply (success)
- **Red** ❌ Remove (danger)
- **Orange** 🔄 Refresh (warning)
- **Blue** Primary (hover)

## ⚙️ System Requirements

- Windows 10/11
- .NET 8.0 Runtime
- Administrator privileges (recommended)

## 📂 File Structure

```
EmojiFolderIcon/
├── publish/              # Ready-to-run executable
├── Core/                 # Icon conversion library
├── UI/                   # WPF application
├── build.ps1            # PowerShell build script
├── build.bat            # Command prompt build script
├── GRID_UI_GUIDE.md     # Full grid UI documentation
└── README.md            # Main documentation
```

## 🐛 Common Issues

**Q: Emojis appear as boxes**
A: Ensure Segoe UI Emoji font is installed (standard on Windows 10/11)

**Q: Icon doesn't update**
A: Try "🔄 Refresh Cache" or restart Explorer

**Q: Search doesn't work**
A: Type in search box; try searching "smile" or leave blank

**Q: Can't find emoji**
A: Search by keyword (e.g., "animal") or category

## 📞 Need Help?

- **User Guide**: See GRID_UI_GUIDE.md
- **Troubleshooting**: See README.md
- **Technical Details**: See DEVELOPMENT.md
- **Change Log**: See CHANGELOG.md

## 📊 Emoji Categories

🎭 **Smileys & Emotion**  
👥 **People & Body**  
🐾 **Animals & Nature**  
🍔 **Food & Drink**  
⚽ **Activities & Travel**  
🏠 **Objects**  
❤️ **Symbols**  

## 💡 Tips

- **Search is case-insensitive** - type "SMILE" or "smile"
- **Keywords are powerful** - search "happy", "cute", "sad", etc.
- **Category search** - type "Food" to see all food emojis
- **Direct emoji** - paste emoji: 😀, then apply
- **Multiple folders** - apply to different folders, same or different emojis

## 🔄 Version Info

**Current**: 2.0.0  
**Features**: Grid UI, Keyword Search, Modern Design  
**Compatibility**: 100% backward compatible with v1.0  
**Last Updated**: December 19, 2024  

## 📚 Documentation Map

```
START HERE
    ↓
README.md (overview)
    ↓
Choose your path:
    ├─→ GETTING_STARTED.md (first-time setup)
    ├─→ GRID_UI_GUIDE.md (how to use grid UI)
    ├─→ VISUAL_COMPARISON.md (v1.0 vs v2.0)
    ├─→ DEVELOPMENT.md (technical details)
    └─→ CHANGELOG.md (version history)
```

---

**Happy emoji foldering! 🎉**
