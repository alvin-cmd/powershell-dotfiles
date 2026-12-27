# Windows setup

[Download setup](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) · [Release notes and checksum](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest) · [Manual install](manual.md)

The wizard runs on Windows 10 and 11 with .NET Framework 4.8. The dotfiles are included. Missing packages require [WinGet](https://learn.microsoft.com/en-us/windows/package-manager/winget/install) and an internet connection. If every selected tool is already installed, you can run setup offline.

## Install

1. Open `PowerShell-Dotfiles-Setup.exe` and choose **Recommended** for the prompt, globe, font and acrylic blur. Choose **Custom** to pick components, add zoxide, uv or Python, or enable [Larp mode](customize.md#larp-mode).
2. Select **Review changes**. Check the downloads and files, tick the confirmation box and select **Install**. Individual packages may ask for administrator permission.
3. Restart Windows Terminal and open a **PowerShell 7** tab. You should see your system details beside the globe.

![Windows setup with the recommended and custom installation options](images/setup.png)

## Manage your installation

Run the wizard again to manage an existing installation. Use one installation method per Windows account.

| Choose | To |
| :--- | :--- |
| **Modify** | Change components or switch between live and fictional system details. |
| **Update** | Install a newer version by running the [latest installer](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe). |
| **Repair** | Reinstall missing packages and restore the bundled files. |
| **Uninstall** | Restore your original files and remove files added by the wizard. Apps, fonts and backups remain available. |

## What changes

The wizard installs copies. The [manual installer](../install.ps1) creates hard links. Avoid switching between them while a wizard installation is active.

| Component | Destination or behavior |
| :--- | :--- |
| PowerShell 7 | The current user's console profile in the Windows Documents folder under `PowerShell\Microsoft.PowerShell_profile.ps1` |
| Oh My Posh | `$HOME\.config\oh-my-posh\star.omp.json` |
| Fastfetch | `$HOME\.config\fastfetch\config.jsonc` and `earth.txt` |
| Font and acrylic | Windows Terminal profile defaults in `settings.json`. Existing per-profile overrides take precedence. Clear both options to leave Terminal settings alone on a fresh install. |
| zoxide, uv and Python | Optional tools and their corresponding sections of the [profile](../config/Microsoft.PowerShell_profile.ps1). If Python is missing, setup requests Python 3.13. |

The font and acrylic choices require Windows Terminal. Setup uses Terminal Preview's settings when only its settings file exists. It preserves unrelated values when rewriting JSON, but comments and formatting can change. Acrylic uses 85% opacity.

## Backups and recovery

Hover over a filename on the review screen to see its full path. The wizard asks for confirmation before installing packages or changing files. WinGet installs missing packages one at a time. If a download fails, completed packages remain installed and no dotfiles are written.

Setup keeps its installation record in `%LOCALAPPDATA%\PowerShellDotfiles\state.json`. Keep this file for updates and removal. Replaced files are backed up in dated subfolders of `%LOCALAPPDATA%\PowerShellDotfiles\Backups`. Backups and the installation record can contain personal settings from your previous profile. Keep them private.

If a write fails, setup attempts to roll back earlier writes. Close any editors and review the plan again. To recover a specific edit, open **Manage your setup → Open backups** and copy the relevant file back to the path shown on the review screen.

If Terminal settings have changed since installation, uninstall restores only the settings the wizard still controls. To reconnect an earlier manual checkout, rerun [the manual installation command](manual.md#2-link-your-profile).

Setup leaves PowerShell execution policies unchanged. If your organization restricts startup scripts, check [PowerShell’s execution policy documentation](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_execution_policies) or contact your administrator.
