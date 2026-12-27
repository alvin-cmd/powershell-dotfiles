# Manual install

[Home](../README.md) · [Windows setup](setup.md) · [Customize your shell](customize.md)

Use the Git checkout if you want to edit the dotfiles directly. If you already use the Windows wizard, [uninstall its copies](setup.md#manage-your-installation) before linking the checkout.

## 1. Install the tools

Run the [WinGet](https://learn.microsoft.com/en-us/windows/package-manager/winget/install) commands for the tools you need. The first two provide [PowerShell 7](https://learn.microsoft.com/en-us/powershell/scripting/install/install-powershell-on-windows) and Git. The rest add Windows Terminal, the prompt and the globe.

```powershell
winget install Microsoft.PowerShell
winget install Git.Git
winget install Microsoft.WindowsTerminal
winget install JanDeDobbeleer.OhMyPosh
winget install Fastfetch-cli.Fastfetch
```

## 2. Link your profile

Open PowerShell 7 (`pwsh`) in Windows Terminal. Skip the clone if the repository already exists at `$HOME\dotfiles`. The [installer](../install.ps1) uses [hard links](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions), so the checkout, profile and configuration files must share a drive.

```powershell
git clone https://github.com/alvin-cmd/powershell-dotfiles "$HOME\dotfiles"
& "$HOME\dotfiles\install.ps1" -Force
```

| Option | Effect |
| :--- | :--- |
| `-Force` | Backs up existing files next to the originals with a `.bak.yyyyMMddHHmmss` suffix before replacing them. Without it, existing files are skipped. |
| `-SkipTerminalAppearance` | Keeps your Terminal settings. Otherwise the [appearance script](../installer/Set-Acrylic.ps1) backs up `settings.json` before enabling acrylic at 85% opacity. |
| `-Larp` | Uses [fictional hardware details](customize.md#larp-mode) in Fastfetch. |

## 3. Check the prompt

Open a new PowerShell tab and run `Set-Location "$HOME\dotfiles"`. With Fastfetch and Oh My Posh installed, you should see the globe at startup and the folder and Git branch above a green arrow.

> <img src="images/tip.svg" height="22" alt="Tip">
>
> **Seeing squares instead of icons?** Run `oh-my-posh font install JetBrainsMono`. In Windows Terminal, open **Settings → PowerShell → Appearance → Font face**, select [JetBrainsMono Nerd Font](https://ohmyposh.dev/docs/installation/fonts) and save.

## Update an existing checkout

Save any local changes before pulling. Rerun the installer after the update to reconnect the links, including when upgrading from the old folder layout. Add `-Larp` to keep Larp mode.

```powershell
git -C "$HOME\dotfiles" pull --ff-only
& "$HOME\dotfiles\install.ps1" -Force -SkipTerminalAppearance
```

Your editable files are under [config](../config). Installed paths under `$HOME\.config` stay the same.

## Remove a manual install

1. In PowerShell 7, run `$PROFILE.CurrentUserCurrentHost` to find your profile. The other links are `$HOME\.config\fastfetch\config.jsonc`, `$HOME\.config\fastfetch\earth.txt` and `$HOME\.config\oh-my-posh\star.omp.json`.
2. Rename only the linked files you installed. To restore an original, rename its `.bak.yyyyMMddHHmmss` backup to the original filename. Your checkout stays intact.
3. If you enabled acrylic, restore your previous opacity and acrylic settings in Windows Terminal. The dated backup beside `settings.json` contains the old values. Reopen Terminal to check the result.
