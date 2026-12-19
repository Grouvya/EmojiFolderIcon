# 🛠️ EmojiFolderIcon v2.0.0 - Build Instructions

## Current Build Status

✅ **Source Code**: Complete and ready  
✅ **UI Redesign**: Grid layout implemented  
✅ **Search Logic**: Multi-field filtering ready  
✅ **Build Scripts**: Created (build.ps1, build.bat)  

⚠️ **.NET 8.0 SDK**: Not available on this machine (only Runtime is installed)

## Options to Get v2.0.0 Built

### Option 1: Use Pre-Compiled v1.0 Binary (Immediate - No Build Needed)

The app is **immediately usable** with the pre-compiled v1.0 binary:

```
F:\Development\EmojiFolderIcon\publish\EmojiFolderIcon.UI.exe
```

This binary is fully functional. The source code for v2.0.0 is ready but needs to be compiled.

### Option 2: Build v2.0.0 on This Machine (Requires SDK Installation)

#### Step 1: Install .NET 8.0 SDK

**Method A: Download from Microsoft** (Recommended)
1. Visit: https://dotnet.microsoft.com/download/dotnet/8.0
2. Download "SDK" (not Runtime - Runtime is already installed)
3. Run installer and choose default options
4. Restart PowerShell/Command Prompt

**Method B: Use Windows Package Manager (winget)**
```powershell
winget install Microsoft.dotnet-sdk.8
```

**Method C: Use Chocolatey**
```powershell
choco install dotnet-sdk -version=8.0.0
```

#### Step 2: Verify Installation

```powershell
dotnet --version
```

Should output: `8.0.xxx` or higher

#### Step 3: Build the App

**Using PowerShell:**
```powershell
cd F:\Development\EmojiFolderIcon
.\build.ps1 -Publish
```

**Using Command Prompt:**
```batch
cd F:\Development\EmojiFolderIcon
build.bat
```

**Manual Build:**
```bash
cd F:\Development\EmojiFolderIcon\Core
dotnet build -c Release

cd ../UI
dotnet build -c Release

dotnet publish UI --configuration Release --output ./publish
```

#### Step 4: Verify Build Success

The compiled v2.0.0 binary should be at:
```
F:\Development\EmojiFolderIcon\publish\EmojiFolderIcon.UI.exe
```

### Option 3: Build on Another Machine

If this machine cannot have the SDK installed due to restrictions:

1. **Copy the source code**:
   - Copy entire `F:\Development\EmojiFolderIcon` folder
   - Or just `Core/` and `UI/` subdirectories

2. **Build on another machine** that has .NET 8.0 SDK:
   ```powershell
   cd EmojiFolderIcon
   .\build.ps1 -Publish
   ```

3. **Copy compiled binary** back:
   - From: `EmojiFolderIcon\publish\EmojiFolderIcon.UI.exe`
   - To: `F:\Development\EmojiFolderIcon\publish\`

### Option 4: Use Cloud Build Service

Upload to a cloud build service (GitHub Actions, Azure Pipelines, etc.):

```yaml
# Example: GitHub Actions
- uses: actions/setup-dotnet@v3
  with:
    dotnet-version: '8.0.x'
- run: dotnet build --configuration Release
- run: dotnet publish UI --configuration Release --output ./publish
```

---

## Understanding the Build Process

### What Gets Built

```
Core/
├── EmojiConverter.cs      → Converts emoji to ICO files
├── ShellManager.cs        → Windows shell integration
└── EmojiLibrary.cs        → 2,000 emojis catalog
         ↓
    EmojiFolderIcon.Core.dll (compiled library)

UI/
├── MainWindow.xaml        → Grid layout (REDESIGNED IN v2.0)
├── MainWindow.xaml.cs     → Search logic (NEW IN v2.0)
└── App.xaml              → Application configuration
         ↓
    EmojiFolderIcon.UI.exe (compiled application)
```

### Build Output

After successful build:
```
publish/
├── EmojiFolderIcon.UI.exe           ← Main executable (new v2.0!)
├── EmojiFolderIcon.Core.dll         ← Library
├── SkiaSharp.dll                    ← Emoji rendering
├── [other dependencies]
└── [config files]
```

---

## Troubleshooting Build Issues

### Error: "No .NET SDKs were found"

**Solution**: Install .NET 8.0 SDK from https://dotnet.microsoft.com/download

### Error: "The build failed with exit code"

**Solution**: 
1. Ensure .NET SDK is installed: `dotnet --version`
2. Try clean build: `.\build.ps1 -Clean`
3. Check source code paths are correct

### Error: "Cannot access file, it is in use"

**Solution**:
1. Close EmojiFolderIcon.UI.exe if running
2. Close any file explorer windows
3. Try build again

### Error: "Network access denied"

**Solution**:
1. If build script can't download dependencies, try:
   ```powershell
   dotnet restore
   ```
   Before running build.ps1

---

## Build Requirements

| Requirement | Version | Status |
|-------------|---------|--------|
| .NET Runtime | 8.0+ | ✅ Installed |
| .NET SDK | 8.0 | ⚠️ Required |
| MSBuild | 17.0+ | (included in SDK) |
| Visual Studio | Optional | Not needed |

---

## Project Files

| File | Purpose | Status |
|------|---------|--------|
| **UI/MainWindow.xaml** | Grid layout design | ✅ Ready |
| **UI/MainWindow.xaml.cs** | Search & logic | ✅ Ready |
| **Core/EmojiLibrary.cs** | Emoji data | ✅ Ready |
| **build.ps1** | PowerShell build script | ✅ Ready |
| **build.bat** | Batch build script | ✅ Ready |
| **.csproj files** | Project configuration | ✅ Ready |

---

## Post-Build

After successful compilation:

1. **Test the app**:
   ```
   F:\Development\EmojiFolderIcon\publish\EmojiFolderIcon.UI.exe
   ```

2. **Verify features**:
   - ✅ Grid displays emojis (ItemsControl + WrapPanel)
   - ✅ Search works (keyword filtering)
   - ✅ Colors match BillTracker design
   - ✅ Buttons work (Apply, Remove, Refresh)

3. **Share the executable**:
   - Zip `publish/` folder
   - Distribute to users
   - No installation needed!

---

## Documentation

For more information, see:
- **README.md** - Full project overview
- **QUICK_REFERENCE.md** - Quick start guide
- **GRID_UI_GUIDE.md** - Feature guide
- **DEPLOYMENT.md** - Distribution guide
- **DEVELOPMENT.md** - Architecture reference

---

## Support

**Can't build due to SDK issues?**
1. Use pre-compiled v1.0 binary (fully functional)
2. Build on another machine with SDK
3. Contact system administrator for SDK installation

**Build failed?**
1. Ensure .NET 8.0 SDK is installed: `dotnet --version`
2. Try clean build: `.\build.ps1 -Clean`
3. Check all source files are present in Core/ and UI/ folders
4. Run from project root: `F:\Development\EmojiFolderIcon\`

---

**Version**: 2.0.0  
**Last Updated**: December 19, 2024  
**Status**: Source Ready, Awaiting SDK for Compilation
