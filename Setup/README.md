# Windows setup

[Download the latest installer](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) · [Manual installation](../README.md#manual-install)

Setup runs as the current user on Windows 10 or 11 with .NET Framework 4.8. It bundles the dotfiles, reads installed tools from the system and uses the [WinGet community source](https://learn.microsoft.com/en-us/windows/package-manager/winget/install) for missing packages. You can use setup offline if all selected tools are already installed. Individual package installers may prompt for elevation.

![Setup with the recommended and custom installation options](../assets/setup.png)

## Build and test

On 64-bit Windows with PowerShell 7 and .NET Framework 4.8, run this command from the repository root.

```powershell
.\Setup\build.ps1 -Test
```

The first build downloads [Json.NET 13.0.4](https://www.nuget.org/packages/Newtonsoft.Json/13.0.4) from NuGet and checks the package hash. The build uses the Windows .NET Framework C# compiler and embeds Json.NET and its MIT license in the executable. No .NET SDK is required.

- `Setup\bin\PowerShell-Dotfiles-Setup.exe` is the standalone release build.
- `Setup\bin\PowerShell-Dotfiles-Setup.exe.sha256` records the hash of that build.
- `Setup\bin\Tests.exe` runs the test suite. Tests use temporary homes under `Setup\obj` and a simulated package manager. They render the wizard screens, exercise setup and maintenance, and test rollback. Test code is excluded from the release.

## What changes

The wizard installs copies. The [manual installer](../install.ps1) creates hard links. Avoid switching between them while a wizard installation is active.

| Component | Destination or behavior |
| :--- | :--- |
| PowerShell 7 | The current user's console profile in the Windows Documents folder under `PowerShell\Microsoft.PowerShell_profile.ps1` |
| Oh My Posh | `$HOME\.config\oh-my-posh\star.omp.json` |
| Fastfetch | `$HOME\.config\fastfetch\config.jsonc` and `earth.txt` |
| Font and acrylic | Windows Terminal profile defaults in `settings.json`. Existing per-profile overrides take precedence. Clear both options to leave Terminal settings alone on a fresh install. |
| zoxide, uv and Python | Optional tools and their corresponding sections of the [profile](../PowerShell/Microsoft.PowerShell_profile.ps1). If Python is missing, setup requests Python 3.13. |

The font and acrylic choices require Windows Terminal. Setup uses Terminal Preview's settings when only its settings file exists. It preserves unrelated values when rewriting JSON, but comments and formatting can change. Acrylic uses 85% opacity.

## Review and recovery

Hover over a filename on the review screen to see its full path. The wizard asks for confirmation before installing packages or changing files. WinGet installs missing packages one at a time. If a download fails, completed packages remain installed and no dotfiles are written.

Setup keeps its installation record in `%LOCALAPPDATA%\PowerShellDotfiles\state.json`. Keep this file for updates and removal. Replaced files are backed up in dated subfolders of `%LOCALAPPDATA%\PowerShellDotfiles\Backups`. Backups and the installation record can contain personal settings from your previous profile. Keep them private.

If a write fails, setup attempts to roll back earlier writes. Close any editors and review the plan again. To recover a specific edit, open **Manage your setup → Open backups** and copy the relevant file back to the path shown on the review screen.

**Uninstall** restores original file contents and removes files created by setup. It leaves installed packages and backups in place. If Terminal settings have changed since installation, setup restores only the settings it still controls. To reconnect an earlier manual checkout, rerun [the manual installation command](../README.md#2-link-your-profile).

Setup leaves PowerShell execution policies unchanged. If your organization restricts startup scripts, check [PowerShell’s execution policy documentation](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_execution_policies) or contact your administrator.
