# MSIX packaging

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
