# Deployment & Distribution Guide

## For End Users

### Direct Execution (Simplest)
1. Navigate to the `publish` folder
2. Double-click `EmojiFolderIcon.UI.exe`
3. The app launches immediately

**Pros**: No installation, no admin privileges needed
**Cons**: Requires manual folder navigation

### Using Batch Launcher
1. Navigate to the `publish` folder
2. Double-click `Run.bat`
3. The app launches in a new window

**Pros**: Simple, familiar Windows interaction
**Cons**: Still requires folder navigation

### Using PowerShell Launcher
1. Right-click on `Run.ps1`
2. Select **Run with PowerShell**
3. The app launches

**Pros**: Can be customized for advanced scenarios
**Cons**: May require PowerShell execution policy adjustment

### Create Desktop Shortcut
1. Right-click on `EmojiFolderIcon.UI.exe`
2. Select **Send to** → **Desktop (create shortcut)**
3. A shortcut icon appears on your desktop
4. Double-click it to launch

**Pros**: Easy, one-click access
**Cons**: Only works for that user account

---

## For Administrators / Enterprise Deployment

### Network Share Deployment
1. Copy the entire `publish` folder to a network share
   ```
   \\server\applications\EmojiFolderIcon\
   ```

2. Create a shortcut pointing to `\\server\applications\EmojiFolderIcon\EmojiFolderIcon.UI.exe`

3. Distribute the shortcut via Group Policy or manual deployment

**Considerations**:
- All clients need .NET 8.0 Runtime installed
- Network access required to run the app
- Consider installing .NET via SCCM or Chocolatey

### Batch Installation Script
```batch
@echo off
REM Deploy EmojiFolderIcon to all user desktops

set SOURCE=\\server\applications\EmojiFolderIcon
set DEST=%ProgramFiles%\EmojiFolderIcon

REM Copy application files
xcopy /E /I /Y "%SOURCE%" "%DEST%"

REM Create shortcuts for all users
for /d %%i in (C:\Users\*) do (
    if exist "%%i\Desktop" (
        powershell -Command "$WshShell = New-Object -ComObject WScript.Shell; $Shortcut = $WshShell.CreateShortCut('%%i\Desktop\EmojiFolderIcon.lnk'); $Shortcut.TargetPath = '%DEST%\EmojiFolderIcon.UI.exe'; $Shortcut.Save()"
    )
)

echo Installation complete
```

### Pre-requisites Installation
Ensure .NET 8.0 Runtime is installed via your IT deployment system:

**Option 1: Windows Package Manager**
```powershell
winget install Microsoft.DotNet.Runtime.8
```

**Option 2: Chocolatey**
```powershell
choco install dotnet-8.0-runtime
```

**Option 3: Manual Download**
- Download from: https://dotnet.microsoft.com/en-us/download/dotnet/8.0
- Choose **Runtime** (not SDK)
- Use SCCM or ConfigMgr to deploy

---

## Building from Source

### Prerequisites
- Windows 10/11
- [.NET 8.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Visual Studio 2022 or Visual Studio Code (optional)

### Build Steps
```bash
cd EmojiFolderIcon

# Restore dependencies
dotnet restore

# Build in Release mode
dotnet build --configuration Release

# Publish to publish folder
dotnet publish UI --configuration Release --output ./publish
```

### Output
The `publish` folder contains:
- `EmojiFolderIcon.UI.exe` - Main application
- All required DLLs and runtime dependencies
- Ready to run without installation

---

## Creating an Installer (MSIX)

### Prerequisites
- Windows 10/11 SDK
- Visual Studio 2022 with MSIX tooling

### Steps
1. Create an MSIX packaging project in Visual Studio
2. Reference the published application
3. Set package identity and metadata
4. Build the MSIX package
5. Sign it with a certificate (self-signed for testing)
6. Deploy via Microsoft Store or direct distribution

### Benefits
- One-click installation
- Automatic updates via Store
- Professional appearance
- System integration
- Can be deployed via MDM

---

## Troubleshooting Deployments

### ".NET Runtime not found"
**Problem**: Users get this error on startup.

**Solution**:
- Ensure .NET 8.0 Runtime is installed on the target machine
- Provide installation link: https://dotnet.microsoft.com/download/dotnet/8.0
- For enterprise, pre-install via SCCM/ConfigMgr

### "Access Denied" Errors
**Problem**: App can't access certain folders.

**Solution**:
- Run as Administrator (create shortcut with admin privileges)
- Avoid applying icons to system-protected folders
- Check folder permissions

### Network Share Performance
**Problem**: Launching from network is slow.

**Solution**:
- Copy to local disk instead: `xcopy "\\server\share" "%APPDATA%\EmojiFolderIcon"`
- Create a local launcher that updates from network periodically
- Pre-cache the application on user machines

---

## Version Control & Updates

### Semantic Versioning
- **MAJOR.MINOR.PATCH**
- Major: Breaking changes
- Minor: New features
- Patch: Bug fixes

### Current Version
- v1.0.0 (Release)
- Status: Stable
- Build Date: 2024-12-19

### Update Strategy
1. Post release notes to GitHub/website
2. Users manually download new `publish` folder
3. Run new version (old settings/icons persist)
4. Future: Implement auto-update mechanism

---

## Support & Feedback

### For Users
- Check **GETTING_STARTED.md** for common issues
- Review **README.md** for feature details
- Verify .NET Runtime is installed

### For Developers
- Review **plan.md** for architecture
- Check source code comments for implementation details
- Run tests to verify core functionality

### Reporting Issues
- Provide Windows version and .NET Runtime version
- Include error messages and screenshots
- Describe steps to reproduce

---

## Checklist for Release

- [x] Core functionality complete (EmojiConverter, ShellManager)
- [x] UI implementation done (WPF with search, folder selection, apply/remove)
- [x] Test suite passes (icon generation, shell integration)
- [x] Published binaries available and tested
- [x] Documentation complete (README, GETTING_STARTED, CHANGELOG)
- [x] Launcher scripts provided (batch, PowerShell)
- [x] License included (MIT)
- [ ] MSIX installer created (future)
- [ ] Windows Store listing (future)
- [ ] Auto-updater implemented (future)

---

## Questions?

Refer to the main README.md or GETTING_STARTED.md for comprehensive guidance.
