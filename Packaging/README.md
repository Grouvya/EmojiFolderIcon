# Windows packaging

## Per-user installer

Install the .NET 8 SDK and [NSIS 3](https://nsis.sourceforge.io/Download), then
run these commands from the repository root in PowerShell:

```powershell
dotnet publish .\UI\EmojiFolderIcon.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:IncludeNativeLibrariesForSelfExtract=false -p:DebugType=None -p:DebugSymbols=false -o .\dist\installer-standard-publish
.\Packaging\BuildInstaller.ps1 -PublishDirectory .\dist\installer-standard-publish -OutputFile .\dist\EmojiFolderIcon-2.1.0-standard-setup-win-x64.exe -Compiler 'C:\Program Files (x86)\NSIS\makensis.exe'
```

Adjust the compiler path if NSIS is installed elsewhere. The builder refuses
to overwrite an existing installer and generates an exact-file uninstall
manifest. The installer targets
64-bit Windows, installs per user without administrator rights, creates Start
menu shortcuts, and offers an optional desktop shortcut. Uninstall retains
settings, folder restore records, generated icons, and unrelated files. Disable
the optional Explorer menu in the app before uninstalling to remove its entry.

The installer and app are not code-signed. Windows SmartScreen may show a
warning; signing requires a trusted publisher certificate.

The installer uses a standard multi-file .NET deployment rather than a nested
self-extracting app bundle. All runtime files stay in the installation directory.
This is not a guarantee of antivirus acceptance. Scan release artifacts before
distribution; do not disable protection or add exclusions. If a known-clean build
is detected, submit it for review at
https://www.microsoft.com/en-us/wdsi/filesubmission.
Sign the app and installer with a trusted publisher certificate when available;
do not install a self-signed certificate into users' trust stores.

## MSIX packaging

The MSIX builder produces a self-contained, x64 Windows desktop package targeting Windows 10 version 2004 and later. It declares the `runFullTrust` capability because the app is a WPF desktop application.

## Build for Microsoft Store submission

1. Reserve the app in Microsoft Partner Center. From its **Product management > Product identity** page, obtain the exact package identity name, publisher, and publisher display name. Use the reserved Store display name.
2. Install the .NET 8 SDK and Windows SDK, including `MakeAppx.exe`.
3. From the project root, substitute your actual identity values, package version, and SDK path:

   ```powershell
   dotnet run --project .\Packaging\MsixBuilder\MsixBuilder.csproj -c Release -- `
     '<package identity name>' '<publisher>' '<publisher display name>' `
     '<reserved app display name>' '1.0.0.0' `
     '.\dist\EmojiFolderIcon-store.msix' `
     'C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\MakeAppx.exe'
   ```

The publisher and package identity must match Partner Center exactly. Pick a version newer than any previously submitted version; the fourth component must be zero. The builder does not overwrite an existing package. Its generated package is unsigned and must be submitted and certified by the Store before Store distribution. The Store signs packages it publishes.

## Local test package

The included `EmojiFolderIcon-LOCAL-TEST-UNSIGNED.msix`, if present in `dist`, uses a placeholder identity and is **not** a Store submission package. An unsigned package cannot be installed normally. Local installation requires appropriate signing and certificate trust; use Microsoft's [MSIX signing guide](https://learn.microsoft.com/en-us/windows/msix/package/sign-msix-package-guide). Do not use a test identity or certificate as your Store identity.

Test a correctly signed, installed package, including folder selection, icon application, the hidden Documents icon folder, links, and theme switching. Run the Windows App Certification Kit and test the package through Partner Center before publishing. The builder does not install a certificate, change system trust, submit the app, or certify Store acceptance.
