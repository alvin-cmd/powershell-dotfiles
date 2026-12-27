using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.Win32;

namespace Dotfiles
{
    internal sealed class Package
    {
        public readonly string Name, Id, Command;
        public readonly Features Feature;

        public Package(string name, string id, string command, Features feature)
        {
            Name = name;
            Id = id;
            Command = command;
            Feature = feature;
        }
    }

    internal class Packages
    {
        public static readonly Package[] Catalog = {
            new Package("PowerShell 7", "Microsoft.PowerShell", "pwsh.exe", Features.Core),
            new Package("Windows Terminal", "Microsoft.WindowsTerminal", "wt.exe", Features.Terminal),
            new Package("Oh My Posh", "JanDeDobbeleer.OhMyPosh", "oh-my-posh.exe", Features.Prompt),
            new Package("Fastfetch", "Fastfetch-cli.Fastfetch", "fastfetch.exe", Features.Fastfetch),
            new Package("JetBrainsMono Nerd Font", "DEVCOM.JetBrainsMonoNerdFont", null, Features.Font),
            new Package("zoxide", "ajeetdsouza.zoxide", "zoxide.exe", Features.Zoxide),
            new Package("uv", "astral-sh.uv", "uv.exe", Features.Uv),
            new Package("Python 3", "Python.Python.3.13", "python.exe", Features.Python)
        };

        private static readonly string Apps = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps");
        private static readonly string WinGet = Path.Combine(Apps, "winget.exe");
        public virtual bool Available { get { return File.Exists(WinGet); } }

        public virtual bool Installed(Package package)
        {
            if (package.Feature == Features.Font)
            {
                const string key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts";
                foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
                using (var fonts = hive.OpenSubKey(key))
                    if (fonts != null && fonts.GetValueNames().Any(name =>
                        name.StartsWith("JetBrainsMono Nerd Font ", StringComparison.OrdinalIgnoreCase))) return true;
                return false;
            }

            if (package.Feature == Features.Python)
            {
                var uv = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"uv\python");
                if (Directory.Exists(uv) && Directory.EnumerateDirectories(uv, "cpython-*")
                    .Any(dir => File.Exists(Path.Combine(dir, "python.exe")))) return true;
            }

            // Check the persisted PATH as well. A WinGet install does not refresh this process.
            var entries = new[] {
                Environment.GetEnvironmentVariable("PATH"),
                Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine),
                Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User),
                Apps,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"PowerShell\7")
            };
            foreach (var raw in string.Join(";", entries).Split(';'))
            {
                var dir = Environment.ExpandEnvironmentVariables(raw.Trim().Trim('"'));
                if (dir.Length < 3 || dir[1] != ':' || dir[2] != '\\') continue;
                // Windows ships a Microsoft Store stub even without Python installed.
                if (package.Feature == Features.Python && dir.TrimEnd('\\').Equals(Apps, StringComparison.OrdinalIgnoreCase)) continue;
                if (File.Exists(Path.Combine(dir, package.Command))) return true;
            }
            return false;
        }

        public IEnumerable<Package> Required(Features selected)
        {
            return Catalog.Where(p => selected.HasFlag(p.Feature) && !Installed(p));
        }

        public virtual void Install(Package package)
        {
            if (Installed(package)) return;
            if (!Available) throw new InvalidOperationException("Install App Installer from the Microsoft Store to enable WinGet, then try again.");
            // Both the executable and the argument list are fixed. Do not search the download folder.
            var start = new ProcessStartInfo(WinGet, "install --exact --id " + package.Id +
                " --source winget --no-upgrade --silent --disable-interactivity" +
                " --accept-package-agreements --accept-source-agreements") {
                UseShellExecute = false, CreateNoWindow = true,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System)
            };
            using (var job = Process.Start(start))
            {
                job.WaitForExit();
                // WinGet can report an installed package without an active app alias.
                // https://github.com/microsoft/winget-cli/blob/master/doc/windows/package-manager/winget/returnCodes.md
                uint code = unchecked((uint)job.ExitCode);
                if (code == 0 || code == 0x8A150061 || code == 0x8A150089 || code == 0x8A15010D) return;
                // The package may be registered already with its command alias disabled.
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    if (Installed(package)) return;
                    Thread.Sleep(500);
                }
                throw new InvalidOperationException("WinGet could not set up " + package.Name +
                    " (0x" + job.ExitCode.ToString("X8") + "). Try this in a terminal, then reopen setup:\n\nwinget install --id " +
                    package.Id + " --exact --source winget");
            }
        }
    }
}
