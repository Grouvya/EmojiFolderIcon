# Emoji Folder Icon

A Windows desktop app for customizing folder icons with colorful emoji or your own pictures. Created with ❤️ by [Grouvya!](https://grouvya.site/).

![Emoji Folder Icon 2.1.0 showing its guided emoji gallery, preview, folder controls, and apply action](docs/images/app-2.1.0.jpg)

## Download

**Current release: [v2.1.0](https://github.com/Grouvya/EmojiFolderIcon/releases/tag/v2.1.0)**

- [Windows x64 installer](https://github.com/Grouvya/EmojiFolderIcon/releases/download/v2.1.0/EmojiFolderIcon-2.1.0-standard-setup-win-x64.exe) — standard multi-file deployment; installs for the current user with Start menu shortcuts and an optional desktop shortcut.
- [Windows x64 portable ZIP](https://github.com/Grouvya/EmojiFolderIcon/releases/download/v2.1.0/EmojiFolderIcon-2.1.0-portable-win-x64.zip) — extract and run `EmojiFolderIcon.UI.exe`.

Neither requires .NET to be installed. The installer is unsigned, so Windows SmartScreen may show a warning. See [all releases](https://github.com/Grouvya/EmojiFolderIcon/releases) for other versions.

The original v2.1.0 installer was detected by Defender and has been replaced.
Microsoft Defender found no threats in the replacement installer and its app
files during local scans on December 19, 2026. This does not guarantee acceptance
by every antivirus product. The portable ZIP remains the original single-file build.

## What's new in 2.1.0

A guided three-step interface, clearer destination previews, and colorful controls make choosing and applying icons easier. This release also adds multi-folder changes with undo and restoration, per-user desktop-icon customization, automatic solid-background removal, favorites, presets, and a Windows installer.

## Features

- Browse a colorful emoji grid by category and search by emoji, name, or keyword.
- Preview the selected emoji or custom picture before applying it.
- Automatically remove a solid image background, or choose white, black, or no removal.
- Apply icons to multiple folders, undo changes, and restore original settings.
- Customize and restore This PC, User's Files, Network, and Recycle Bin icons for the current user.
- Save favorites, presets, and recent choices; share settings and icon packs.
- Optionally store generated icons inside their target folders.
- Choose from light, dark, and colorful themes.
- Use a self-contained, portable Windows x64 build without installing .NET.
- Open the creator's site or [donate via Revolut](https://revolut.me/grouvya) from the app.

## Requirements

- Windows 10 or 11 with the Segoe UI Emoji font.
- .NET 8 SDK to build from source. Framework-dependent builds also require the .NET Desktop Runtime; self-contained builds do not.
- Write access to the folder being customized and the user's Documents folder.

## Build and run

From the repository root in PowerShell:

```powershell
dotnet run --project .\UI\EmojiFolderIcon.UI.csproj -c Release
```

To publish a portable, self-contained Windows x64 executable:

```powershell
dotnet publish .\UI\EmojiFolderIcon.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\dist\EmojiFolderIcon-portable-win-x64
```

Run `EmojiFolderIcon.UI.exe` from that output directory. Windows may extract bundled native libraries to the user's temporary folder.

For installer and MSIX build instructions, see [Packaging/README.md](Packaging/README.md).

## Usage

1. Select an emoji in the gallery, or choose a custom image with **Browse** under **Custom image**. Press **Ctrl+F** to search.
2. For a custom image, adjust the crop and background options as needed.
3. Use **Choose** or **+ Add** under **Choose folders** to select destinations.
4. Check the preview and choose **Apply icon**. If Explorer does not update, try **Refresh cache**.
5. Use **Undo last** or **Restore original** to revert changes.

Automatic removal detects a dominant, nearly solid edge color; complex or already transparent edges are left unchanged. It is not AI and may be imperfect. Background removal affects matching colors connected to the image edges, including parts of the subject that touch the background; inspect the preview before applying.

By default the app stores generated icons in a hidden `EmojiFolderIcon` folder inside Documents. Select **Store icon inside each folder** for icons that travel with their folders. Existing icons are not migrated automatically.

The app preserves unrelated `desktop.ini` settings and keeps a hidden restore record in each customized folder. If `desktop.ini` is changed externally, restoration is refused rather than overwriting the change. Older customizations without restore records cannot be automatically undone. Generated icons are not automatically deleted.

Use **Tools** for presets, settings, Explorer integration, and desktop-icon customization. Desktop-icon changes affect only This PC, User's Files, Network, and the Recycle Bin for the current user, not every system icon. The optional Explorer menu points to the app's executable: disable it in Tools before moving or uninstalling the app.

Uninstall retains settings, restore records, and generated icons so existing customizations keep working. Settings and preset packs may contain your images; share exported JSON only with trusted people.

## Known limitations

- Explorer may cache old folder icons; an icon-cache refresh or restarting Explorer may be needed.
- Folder customization and rendering depend on Windows and its installed emoji font.

## Project layout

- `UI` — WPF window, emoji gallery, themes, and actions.
- `Core` — emoji catalog, color rendering, icon generation, and Windows shell integration.
- `Tests` — focused rendering, image editing, settings, and portable-folder checks.
- `Packaging` — installer script and MSIX builder.
- `docs/images` — application screenshot.
- `docs/archive` — historical plans, build notes, guides, and project summaries. These documents are preserved for reference and may describe older behavior; this README is the current guide.

## Validation

On Windows, run:

```powershell
dotnet run --project .\Tests\EmojiRendering\EmojiRendering.csproj -c Release
dotnet run --project .\Tests\PortableIcons\PortableIcons.csproj -c Release
dotnet run --project .\Tests\ImageEditing\ImageEditing.csproj -c Release
dotnet run --project .\Tests\Settings\Settings.csproj -c Release
```

The portable icon check creates and moves temporary test folders and checks Windows shell icon resolution.

## License

[MIT](LICENSE)

Emoji names and keywords use Unicode CLDR 47 English annotations under the [Unicode License](Core/Data/UNICODE-LICENSE.txt).
