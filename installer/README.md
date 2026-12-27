# Windows installer

[Download setup](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) · [Installation and recovery](../docs/setup.md) · [Manual install](../docs/manual.md)

The WPF wizard bundles the files in [config](../config). Both installers use the same [PowerShell profile](../config/Microsoft.PowerShell_profile.ps1). The wizard includes only the selected sections, while `install.ps1` links the whole file.

## Build and test

On 64-bit Windows with PowerShell 7 and .NET Framework 4.8, run this command from the repository root.

```powershell
.\installer\build.ps1 -Test
```

The first build downloads [Json.NET 13.0.4](https://www.nuget.org/packages/Newtonsoft.Json/13.0.4) from NuGet and checks the package hash. The build uses the Windows .NET Framework C# compiler and embeds Json.NET and its MIT license in the executable. No .NET SDK is required.

- `installer\bin\PowerShell-Dotfiles-Setup.exe` is the standalone release build.
- `installer\bin\PowerShell-Dotfiles-Setup.exe.sha256` records the hash of that build.
- `installer\bin\Tests.exe` runs the test suite. Tests use temporary homes under `%TEMP%` and a simulated package manager. They render the wizard screens to `installer\obj`, exercise setup and maintenance, and test rollback. Test code is excluded from the release.

## Source

| Path | Contents |
| :--- | :--- |
| [src](src) | Application entry point, wizard, package detection and file installation |
| [tests](tests) | Installation, rollback and interface tests |
| [build.ps1](build.ps1) | Compile, package and optionally run the tests |
| [Set-Acrylic.ps1](Set-Acrylic.ps1) | Windows Terminal appearance helper for the [manual installer](../install.ps1) |
