# Getting Started with EmojiFolderIcon

## Quick Start (5 minutes)

### Option 1: Run the Pre-Built App (Easiest)

1. Download or navigate to the `publish` folder
2. Double-click `EmojiFolderIcon.UI.exe`
3. The app will launch immediately

That's it! No installation required.

### Option 2: Create a Shortcut

1. Right-click on `EmojiFolderIcon.UI.exe` in the `publish` folder
2. Select **Send to** → **Desktop (create shortcut)**
3. Now you can launch the app from your desktop

### Option 3: Pin to Start Menu

1. Right-click on the executable
2. Select **Pin to Start**
3. Find it in your Windows Start menu

---

## First-Time Setup

1. **Launch the app**
   - Double-click `EmojiFolderIcon.UI.exe`
   - Wait for the WPF window to appear (first launch takes a few seconds)

2. **Grant Permissions** (if prompted)
   - Windows may ask for elevated privileges
   - Click **Yes** to allow (required for shell integration)

3. **Choose an Emoji**
   - Browse the emoji list or search for one
   - For example: 🎵 (music), 🎮 (games), 📚 (documents)

4. **Select a Folder**
   - Click **Select Folder**
   - Choose any folder you want to customize
   - The path appears below the button

5. **Apply the Icon**
   - Ensure an emoji is selected in the list
   - Click **Apply Icon**
   - You'll see a success message
   - The folder icon changes immediately (or within seconds)

---

## Common Tasks

### How to Search for Emojis

The search box filters emojis by their standard names. Try:
- `smile` - all smiley faces
- `animal` - all animals
- `food` - all food items
- `sport` - all sports
- `heart` - all heart variations
- `star` - all star emojis

You can also paste an emoji directly: `🎉`

### How to Remove an Icon

1. Select the folder (the one you customized)
2. Click **Remove Icon**
3. The folder returns to its default appearance

### Why isn't the icon changing?

If the icon doesn't appear after applying:

1. **Click Refresh Cache** in the app
2. **Close and reopen File Explorer** (Ctrl+Alt+Delete, then restart)
3. **Wait a few seconds** (Windows caches icons for performance)

Rarely, you may need to:
- Restart your computer
- Log out and back in
- Refresh the entire system icon cache (see troubleshooting below)

### I want to customize multiple folders

Just repeat:
1. Select a new folder
2. Pick a different emoji
3. Click **Apply Icon**

Each folder stores its own icon independently.

---

## Troubleshooting

### "Access Denied" Error

**Problem**: The app can't access a folder.

**Solutions**:
- Run the app as Administrator (right-click → Run as administrator)
- Avoid system folders like `C:\Windows` or `Program Files`
- Try a user folder like `My Documents` or `Downloads` first

### Icon Doesn't Update

**Problem**: You applied an icon but the folder still looks normal.

**Solutions** (in order):
1. Click **Refresh Cache** in the app
2. Close and reopen File Explorer (press F5 to refresh)
3. Restart File Explorer
   - Ctrl + Shift + Esc → Task Manager
   - Find "Windows Explorer"
   - Restart it
4. Restart your computer (last resort)

### Error: ".NET Runtime not found"

**Problem**: The app crashes on startup with a runtime error.

**Solution**:
- Download and install [.NET 8.0 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Run the installer
- Restart the app

### Emoji Renders as Monochrome

**Problem**: The emoji appears in black and white instead of color.

**Causes**:
- Segoe UI Emoji font not installed (rare on Windows 10/11)
- Font corruption

**Solutions**:
- Restart Windows (forces font cache refresh)
- Reinstall Windows font pack
- Contact support

### desktop.ini Keeps Disappearing

**Problem**: The folder loses its icon after a few seconds.

**Causes**:
- Another app (antivirus, sync service) is deleting `desktop.ini`
- Folder is being synced to cloud (OneDrive, Google Drive)

**Solutions**:
- Exclude the folder from antivirus scanning
- Move it outside synced folders
- Use local folders instead

### I Applied the Wrong Emoji

**Solution**:
1. Select the folder again
2. Choose a different emoji
3. Click **Apply Icon** (it overwrites the old one)

---

## Tips & Tricks

### Use Descriptive Emojis for Organization

- 📚 for folders with documents/books
- 🎵 for music/audio files
- 🎮 for games
- 🛠️ for projects/development
- 🎨 for creative/design work
- 📊 for data/spreadsheets
- 🌐 for web/internet files

### Organize Project Folders

Create a folder structure where each subfolder has a unique emoji:
```
Projects/
├── 🎮 GameDev/
├── 🌐 WebsiteRedesign/
├── 📱 MobileApp/
└── 🤖 ML_Experiments/
```

### Group by Category

Create emoji-themed folder sets:
```
Media/
├── 🎬 Videos/
├── 🖼️ Photos/
├── 🎵 Music/
└── 🎙️ Podcasts/
```

---

## Need Help?

If you encounter issues not listed above:

1. **Check the README.md** for technical details
2. **Review this guide** for common solutions
3. **Verify permissions** (run as administrator if needed)
4. **Restart Windows** (often solves icon cache issues)

---

## Next Steps

- Explore all emoji categories (search helps!)
- Customize folders that you use most frequently
- Share the app with friends!

**Enjoy your custom emoji folder icons!** 🎉
