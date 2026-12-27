<h1 align="center">
  <img src="docs/images/mark.svg" width="38" height="38" align="top" alt=""> PowerShell&nbsp;dotfiles
</h1>

<p align="center">
  A two-line Git prompt and a Fastfetch globe for PowerShell 7 on Windows.
</p>

<p align="center">
  <a href="https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe"><img src="docs/links/install.svg" alt="Download setup for Windows" height="36"></a>
  <a href="#manual-install"><img src="docs/links/manual.svg" alt="Manual install" height="36"></a>
</p>

<p align="center">
  <a href="docs/images/preview.png"><picture>
    <source media="(max-width: 640px)" srcset="docs/images/mobile.png">
    <img src="docs/images/preview.png" width="960" alt="The blue Fastfetch globe and the dotfiles prompt on the main branch in Windows Terminal.">
  </picture></a><br>
  <sub>Shown in <a href="docs/customize.md#larp-mode">Larp mode</a> with the <a href="docs/images/fjord.png">fjord wallpaper</a>.</sub>
</p>

## Windows setup

Open [PowerShell-Dotfiles-Setup.exe](https://github.com/alvin-cmd/powershell-dotfiles/releases/latest/download/PowerShell-Dotfiles-Setup.exe) and choose **Recommended** for the prompt, globe, font and acrylic blur. Choose **Custom** to pick individual tools. Review the changes, select **Install** and reopen Windows Terminal.

Setup uses WinGet for missing tools and backs up files it replaces. No Git checkout is required.

Windows shows **Unknown publisher** for v0.1.0. [Verify the download](docs/setup.md#verify-the-download) · [Code signing policy](docs/setup.md#code-signing-policy)

## Manual install

Install [the tools you want](docs/manual.md#1-install-the-tools), then run these commands in PowerShell 7 with Git installed. `-Force` backs up and replaces existing files. Add `-SkipTerminalAppearance` to keep your current Terminal settings.

```powershell
git clone https://github.com/alvin-cmd/powershell-dotfiles "$HOME\dotfiles"
& "$HOME\dotfiles\install.ps1" -Force
```

[Manual install guide](docs/manual.md) · [Customize your shell](docs/customize.md) · [Manage or uninstall](docs/setup.md#manage-your-installation)
