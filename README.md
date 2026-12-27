<h1 align="center">
  <img src="assets/mark.svg" width="38" height="38" align="top" alt=""> PowerShell&nbsp;dotfiles
</h1>

<p align="center">
  <strong>A PowerShell 7 profile for Windows&nbsp;Terminal.</strong><br>
  See your system details at startup and your Git status as you work.
</p>

<p align="center">
  <a href="https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe"><picture>
    <source media="(min-width: 440px) and (max-width: 610px)" srcset="assets/links/install.svg 0.7x">
    <img src="assets/links/install.svg" alt="Download setup for Windows">
  </picture></a>
  <a href="#manual-install"><picture>
    <source media="(min-width: 440px) and (max-width: 610px)" srcset="assets/links/manual.svg 0.7x">
    <img src="assets/links/manual.svg" alt="Manual install">
  </picture></a>
  <a href="#shell-tools"><picture>
    <source media="(min-width: 440px) and (max-width: 610px)" srcset="assets/links/tools.svg 0.7x">
    <img src="assets/links/tools.svg" alt="Shell tools">
  </picture></a>
  <a href="#customize"><picture>
    <source media="(min-width: 440px) and (max-width: 610px)" srcset="assets/links/customize.svg 0.7x">
    <img src="assets/links/customize.svg" alt="Customize">
  </picture></a>
</p>

<p align="center">
  <a href="assets/preview.png"><picture>
    <source media="(max-width: 640px)" srcset="assets/mobile.png">
    <img src="assets/preview.png" width="960" alt="Fastfetch’s blue globe above the two-line PowerShell prompt in the dotfiles repository on the main branch.">
  </picture></a><br>
  <sub>Shown in <a href="#larp-mode">Larp mode</a> with the <a href="assets/fjord.png">fjord wallpaper</a>.</sub>
</p>

## Install on Windows

[Download PowerShell-Dotfiles-Setup.exe](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) and open it. The wizard includes the dotfiles and uses [WinGet](https://learn.microsoft.com/en-us/windows/package-manager/winget/) for missing tools. You can install without Git.

1. Choose **Recommended** for PowerShell 7, Windows Terminal, Oh My Posh, Fastfetch, JetBrainsMono Nerd Font and acrylic blur. Choose **Custom** to pick components, add zoxide, uv or Python, or enable Larp mode.
2. Select **Review changes**. Check the downloads and files, tick the confirmation box and select **Install**.
3. Restart Windows Terminal and open a **PowerShell 7** tab. You should see your system details beside the globe.

The executable is unsigned. [Release notes and SHA-256 checksum](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest) · [Preview setup](assets/setup.png) · [Build from source](Setup/README.md)

<details>
<summary>Change, update or uninstall a wizard installation</summary>

Run setup again and choose **Modify** to change components, **Repair** to restore the bundled files or **Uninstall** to restore your previous files. To update, run the [latest installer](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) and choose **Update** when a newer version is available.

Setup saves backups in `%LOCALAPPDATA%\PowerShellDotfiles\Backups` before replacing files. Uninstall keeps downloaded apps, fonts and backups. If you previously used the manual installer, rerun it to reconnect your checkout after uninstalling.

</details>

## Manual install

Use this option if you want to manage the files in a Git checkout. Choose one installation method per Windows account.

### 1. Set up the tools

You need [PowerShell 7](https://learn.microsoft.com/en-us/powershell/scripting/install/install-powershell-on-windows) and Git. The last three commands add the terminal, prompt and globe. Skip tools you already have.

```powershell
winget install Microsoft.PowerShell
winget install Git.Git
winget install Microsoft.WindowsTerminal
winget install JanDeDobbeleer.OhMyPosh
winget install Fastfetch-cli.Fastfetch
```

### 2. Link your profile

Open **PowerShell 7** (`pwsh`) in Windows Terminal. The [installer](install.ps1) links your profile and configuration files to this repository. Skip the clone if you already have it at `$HOME\dotfiles`.

- **`-Force`** saves a timestamped backup of each file it replaces. Omit this flag to keep existing files.
- Add **`-SkipTerminalAppearance`** to keep your Terminal settings. Without it, the installer backs up `settings.json` before enabling [acrylic blur](WindowsTerminal/Set-Acrylic.ps1) at **85% opacity**.

```powershell
git clone https://github.com/alvin-cmd/powershell-dotfiles "$HOME\dotfiles"
& "$HOME\dotfiles\install.ps1" -Force
```

### 3. Check the prompt

Open a new PowerShell tab. Fastfetch should show your system details beside the globe. Run `Set-Location "$HOME\dotfiles"` to see `dotfiles` and your Git branch above the green arrow.

> <img src="assets/tip.svg" height="22" alt="Tip">
>
> **Seeing squares instead of icons?** Run `oh-my-posh font install JetBrainsMono`. In Windows Terminal, go to **Settings → PowerShell → Appearance → Font face**, select [JetBrainsMono Nerd Font](https://ohmyposh.dev/docs/installation/fonts) and save.

## Shell tools

With Git installed, Oh My Posh shows your branch and file changes inside a repository. In a Node.js project, it also shows the Node version. A red `x` means the last command failed.

Here, `~1` means one file has unstaged edits. `+1` means one new file is staged for commit.

<p align="center">
  <img src="assets/prompt.png" width="668" alt="The dashboard project on main with Node.js 24.22.3. Git status shows a modified README.md and a staged package.json.">
</p>

The profile enables UTF-8 and keeps your working directory when you duplicate a Terminal pane. It also loads Chocolatey’s profile if installed.

Select optional tools under **Custom** in the wizard. For a manual install, run `winget install ajeetdsouza.zoxide astral-sh.uv` and open a new tab.

| Command | What it does |
| :--- | :--- |
| `z dotfiles` | Jumps back to the dotfiles folder once you’ve visited it with zoxide enabled. |
| `py` | Aliases `python` when available. The profile prefers the newest CPython installed by uv. |
| `venv` | Activates the current project’s existing `.venv`. |
| `uv` or `uvx` | Press <kbd>Tab</kbd> after a space to complete a command. |

## Larp mode

Fastfetch normally reports your PC’s hardware. **Larp mode** shows a [fictional workstation](.config/fastfetch/larp.jsonc) with a Threadripper CPU and 512 GiB of RAM. Both modes show your real Windows username and computer name.

**Wizard** users can run setup again, select **Modify** and toggle **Larp mode** under **Appearance**. Keep Fastfetch selected.

For a **manual install**, enable Larp mode with this command and open a new tab.

```powershell
& "$HOME\dotfiles\install.ps1" -Force -Larp
```

To restore live system details, run it without `-Larp`.

```powershell
& "$HOME\dotfiles\install.ps1" -Force
```

Include `-SkipTerminalAppearance` on either command to preserve your Terminal settings.

## Customize

With the **wizard**, edit `$PROFILE` and the selected files in `$HOME\.config`. The active Fastfetch file is always `fastfetch\config.jsonc`, even in Larp mode. Repairing or updating can replace local edits.

With a **manual install**, edit the files in `$HOME\dotfiles`. The checkout and your profile must be on the same drive for [hard links](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) to work. Open a new tab to load changes.

| File | What to change |
| :--- | :--- |
| [PowerShell profile](PowerShell/Microsoft.PowerShell_profile.ps1) | Startup commands, aliases and helpers |
| [star.omp.json](.config/oh-my-posh/star.omp.json) | Prompt colors and segments |
| [config.jsonc](.config/fastfetch/config.jsonc) | Live system details and greeting colors |
| [larp.jsonc](.config/fastfetch/larp.jsonc) | Fictional specs and greeting colors |
| [earth.txt](.config/fastfetch/earth.txt) | ASCII globe in both modes |

<details>
<summary>Update a manual installation</summary>

Git can replace files when you pull changes. Rerun the installer to refresh the links. Add `-Larp` to stay in Larp mode.

```powershell
git -C "$HOME\dotfiles" pull --ff-only
& "$HOME\dotfiles\install.ps1" -Force -SkipTerminalAppearance
```

To recover an earlier file, look for its `.bak.yyyyMMddHHmmss` backup in the same folder.

</details>
