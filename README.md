# Emoji Folder Icon

A Windows desktop app for customizing folder icons with colorful emoji or your own pictures. Created with ❤️ by [Grouvya!](https://grouvya.site/).

![Emoji Folder Icon showing the emoji gallery, custom-image background selector, and folder controls](docs/images/app.jpg)

## Download

Download the [latest portable Windows x64 release](https://github.com/Grouvya/EmojiFolderIcon/releases/latest), extract the ZIP, and run `EmojiFolderIcon.UI.exe`. No .NET installation is needed.

## Features

- Browse a colorful emoji grid by category and search by emoji, name, or keyword.
- Preview the selected emoji or custom picture before applying it.
- Make a custom image's white or black background transparent.
- Apply or remove a folder icon, or request a Windows icon-cache refresh.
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

For the unsigned MSIX builder and Microsoft Store submission requirements, see [Packaging/README.md](Packaging/README.md).

## Usage

1. Select an emoji in the gallery, or choose a custom image with **Browse** under **Custom image**.
2. For a custom image, optionally choose **Remove white** or **Remove black** under **Background**.
3. Select a folder using **Browse** under **Target folder**.
4. Check the preview and choose **Apply icon**. If Explorer does not update, try **Refresh cache**.
5. Choose **Remove icon** to remove the folder customization.

Background removal affects near-white or near-black pixels connected to the image edges. Matching parts of the subject that touch the background may also be removed; enclosed details are preserved.

The app stores new hidden `EmojiFolderIcon_*.ico` files in a hidden `EmojiFolderIcon` folder inside the user's Documents folder. It writes a hidden `desktop.ini` in the selected folder with the icon's full path and sets the folder's read-only attribute for Windows shell customization. Moving the selected folder on the same computer retains the reference, but moving it to another computer does not carry the icon with it. Previously generated icons are not migrated automatically.

**Important:** Applying an icon overwrites the folder's existing `desktop.ini`, and removing an icon deletes that file. Back it up first if the folder already has other customizations. Generated icon files are not automatically deleted.

## Known limitations

- Explorer may cache old folder icons; an icon-cache refresh or restarting Explorer may be needed.
- Folder customization and rendering depend on Windows and its installed emoji font.

## Project layout

- `UI` — WPF window, emoji gallery, themes, and actions.
- `Core` — emoji catalog, color rendering, icon generation, and Windows shell integration.
- `Tests` — focused rendering and portable-folder checks.
- `Packaging` — MSIX manifest and builder.
- `docs/images` — application screenshot.
- `docs/archive` — historical plans, build notes, guides, and project summaries. These documents are preserved for reference and may describe older behavior; this README is the current guide.

## Validation

On Windows, run:

```powershell
dotnet run --project .\Tests\EmojiRendering\EmojiRendering.csproj -c Release
dotnet run --project .\Tests\PortableIcons\PortableIcons.csproj -c Release
```

The portable icon check creates and moves temporary test folders and checks Windows shell icon resolution.

## License

[MIT](LICENSE)

Emoji names and keywords use Unicode CLDR 47 English annotations under the [Unicode License](Core/Data/UNICODE-LICENSE.txt).
