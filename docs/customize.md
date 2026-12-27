# Customize your shell

[Home](../README.md) · [Windows setup](setup.md) · [Manual install](manual.md)

## Choose what to edit

**Windows setup** installs a copy of the profile at `$PROFILE` and the selected tools’ files under `$HOME\.config`. The active Fastfetch file is always `fastfetch\config.jsonc`. Save your changes before repairing or updating.

**Manual install** links the files in `$HOME\dotfiles\config`. Edit them in the checkout, then open a new PowerShell tab.

| File in the repository | What it controls |
| :--- | :--- |
| [PowerShell profile](../config/Microsoft.PowerShell_profile.ps1) | Startup commands, aliases and helpers |
| [star.omp.json](../config/oh-my-posh/star.omp.json) | Prompt colors and segments |
| [config.jsonc](../config/fastfetch/config.jsonc) | Live system details and greeting colors |
| [larp.jsonc](../config/fastfetch/larp.jsonc) | Fictional specs and greeting colors |
| [earth.txt](../config/fastfetch/earth.txt) | ASCII globe in both modes |

## Read the prompt

Oh My Posh shows the current folder, Git branch and file changes. In Node.js projects it also shows the Node version. A red `x` means the last command failed.

<p align="center">
  <img src="images/prompt.png" width="668" alt="A modified README and staged package.json in a Node project on main.">
</p>

Here, `~1` marks one file with unstaged edits and `+1` marks one new file staged for commit.

## Shell tools

Choose **Custom** in the wizard or **Modify** after installation. For a manual install, run `winget install ajeetdsouza.zoxide astral-sh.uv` and open a new tab. The profile uses available tools and enables UTF-8. Duplicated Terminal panes inherit the current folder.

| Command | What it does |
| :--- | :--- |
| `z dotfiles` | Returns to the dotfiles folder after you visit it with zoxide enabled. |
| `py` | Runs `python` when available. The profile prefers the newest CPython installed by uv. |
| `venv` | Activates the current project’s existing `.venv`. |
| `uv` or `uvx` | Press <kbd>Tab</kbd> after a space to complete a command. |

The profile also loads Chocolatey’s PowerShell module if installed.

## Larp mode

Fastfetch normally reports your PC’s hardware. Larp mode shows a fictional workstation with a Threadripper CPU and 512 GiB of RAM. Both modes show your real Windows username and computer name.

**Windows setup** users can run the wizard again, choose **Modify**, keep Fastfetch selected and toggle **Larp mode** under **Appearance**.

For a **manual install**, enable Larp mode without changing your Terminal settings.

```powershell
& "$HOME\dotfiles\install.ps1" -Force -Larp -SkipTerminalAppearance
```

To restore live system details, run the same command without `-Larp` and open a new tab.

```powershell
& "$HOME\dotfiles\install.ps1" -Force -SkipTerminalAppearance
```
