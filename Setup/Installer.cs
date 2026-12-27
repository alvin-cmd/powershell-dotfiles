using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Newtonsoft.Json;

namespace Dotfiles
{
    [Flags]
    internal enum Features
    {
        None = 0, Core = 1, Terminal = 2, Prompt = 4, Fastfetch = 8, Font = 16,
        Acrylic = 32, Zoxide = 64, Uv = 128, Python = 256, Larp = 512,
        Recommended = Core | Terminal | Prompt | Fastfetch | Font | Acrylic
    }

    internal sealed class Locations
    {
        public readonly string Home, Documents, Local, Store, State, Backups;

        public Locations(string home, string documents, string local)
        {
            foreach (var dir in new[] { home, documents, local })
                if (!Path.IsPathRooted(dir)) throw new IOException("Windows could not locate your user folders.");
            Home = home;
            Documents = documents;
            Local = local;
            Store = Path.Combine(local, "PowerShellDotfiles");
            State = Path.Combine(Store, "state.json");
            Backups = Path.Combine(Store, "Backups");
        }

        public static Locations Current()
        {
            return new Locations(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        }

        public string Settings(bool preview)
        {
            return Path.Combine(Local, "Packages", preview ? "Microsoft.WindowsTerminalPreview_8wekyb3d8bbwe" :
                "Microsoft.WindowsTerminal_8wekyb3d8bbwe", "LocalState", "settings.json");
        }
    }

    // Only logical names are persisted. Never accept destination paths from a state file.
    internal sealed class InstallState
    {
        public int Schema = 1;
        public string Version = Program.Version;
        public Features Selected;
        public Dictionary<string, byte[]> Originals = new Dictionary<string, byte[]>();
        public bool Preview;
        public byte[] LastTerminal;
    }

    internal sealed class Change
    {
        public readonly string Name, Path;
        public readonly byte[] Before, After;
        public readonly bool Restore;

        public Change(string name, string path, byte[] before, byte[] after, bool restore)
        {
            Name = name;
            Path = path;
            Before = before;
            After = after;
            Restore = restore;
        }

        public string Action
        {
            get {
                if (Installer.Equal(Before, After)) return "Keep";
                if (After == null) return "Remove";
                if (Restore) return "Restore";
                return Before == null ? "Create" : "Back up and replace";
            }
        }
    }

    internal sealed class Installer
    {
        public readonly Locations Paths;
        public readonly InstallState Current;
        private readonly byte[] stateBytes;
        private readonly Dictionary<string, string> files;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private const string SettingsFile = "settings.json";

        public Installer(Locations paths)
        {
            Paths = paths;
            stateBytes = Read(paths.State);
            Current = stateBytes == null ? null : JsonConvert.DeserializeObject<InstallState>(Utf8.GetString(stateBytes));
            if (stateBytes != null && (Current == null || Current.Schema != 1 || Current.Originals == null ||
                !Current.Selected.HasFlag(Features.Core) || !Current.Originals.ContainsKey("Microsoft.PowerShell_profile.ps1")))
                throw new InvalidDataException("Setup cannot read the installation record. Your backups are in " + paths.Backups);

            var config = Path.Combine(paths.Home, ".config");
            files = new Dictionary<string, string> {
                { "Microsoft.PowerShell_profile.ps1", Path.Combine(paths.Documents, @"PowerShell\Microsoft.PowerShell_profile.ps1") },
                { "star.omp.json", Path.Combine(config, @"oh-my-posh\star.omp.json") },
                { "config.jsonc", Path.Combine(config, @"fastfetch\config.jsonc") },
                { "earth.txt", Path.Combine(config, @"fastfetch\earth.txt") }
            };
        }

        public static bool Equal(byte[] a, byte[] b)
        {
            return a == b || (a != null && b != null && a.SequenceEqual(b));
        }

        private static byte[] Read(string path)
        {
            if (Directory.Exists(path)) throw new IOException("Expected a file, but found a folder at " + path);
            if (!File.Exists(path)) return null;
            var info = new FileInfo(path);
            // Documents may be redirected into cloud storage with on-demand files.
            const FileAttributes cloud = FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && (info.Attributes & cloud) == 0)
                throw new IOException("Setup will not replace a linked file. Check " + path);
            if (info.Length > 32 * 1024 * 1024) throw new IOException("This file is too large to back up safely: " + path);
            return File.ReadAllBytes(path);
        }

        private static byte[] Profile(Features selected)
        {
            var script = Program.Text("Profile");
            foreach (var feature in new[] { Features.Prompt, Features.Fastfetch, Features.Zoxide, Features.Uv, Features.Python })
            {
                var section = new Regex(@"(?ms)^#region " + feature + @"\r?\n.*?^#endregion\r?\n?");
                if (section.Matches(script).Count != 1) throw new InvalidDataException("Missing profile section: " + feature);
                if (!selected.HasFlag(feature)) script = section.Replace(script, "");
            }
            return Utf8.GetBytes(Regex.Replace(script, @"(\r?\n){3,}", Environment.NewLine + Environment.NewLine));
        }

        // Build the entire transaction for review before invoking WinGet or touching any user file.
        public List<Change> Plan(Features selected)
        {
            if (selected == Features.None && Current == null) throw new InvalidOperationException("Nothing to uninstall.");
            if (selected != Features.None && !selected.HasFlag(Features.Core)) throw new InvalidOperationException("PowerShell 7 is required.");
            if (selected.HasFlag(Features.Larp) && !selected.HasFlag(Features.Fastfetch))
                throw new InvalidOperationException("Larp mode requires Fastfetch.");
            if ((selected & (Features.Font | Features.Acrylic)) != 0 && !selected.HasFlag(Features.Terminal))
                throw new InvalidOperationException("The font and acrylic settings require Windows Terminal.");
            if (Current != null && selected != Features.None && new Version(Current.Version) > new Version(Program.Version))
                throw new InvalidOperationException("A newer version is installed. Download the latest setup to manage it.");

            var changes = new List<Change>();
            var next = new InstallState { Selected = selected };
            var desired = new Dictionary<string, byte[]>();
            if (selected != Features.None) desired.Add("Microsoft.PowerShell_profile.ps1", Profile(selected));
            if (selected.HasFlag(Features.Prompt)) desired.Add("star.omp.json", Program.Resource("Theme"));
            if (selected.HasFlag(Features.Fastfetch))
            {
                desired.Add("config.jsonc", Program.Resource(selected.HasFlag(Features.Larp) ? "Larp" : "Fastfetch"));
                desired.Add("earth.txt", Program.Resource("Globe"));
            }
            foreach (var pair in files)
            {
                bool managed = Current != null && Current.Originals.ContainsKey(pair.Key);
                bool keep = desired.ContainsKey(pair.Key);
                if (!managed && !keep) continue;
                var before = Read(pair.Value);
                var original = managed ? Current.Originals[pair.Key] : before;
                if (keep) next.Originals.Add(pair.Key, original);
                changes.Add(new Change(pair.Key, pair.Value, before, keep ? desired[pair.Key] : original, !keep));
            }

            var previous = Current == null ? Features.None : Current.Selected;
            var style = Features.Font | Features.Acrylic;
            if (((previous | selected) & style) != 0)
            {
                bool managed = (previous & style) != 0;
                bool keep = (selected & style) != 0;
                next.Preview = managed ? Current.Preview : !File.Exists(Paths.Settings(false)) && File.Exists(Paths.Settings(true));
                var path = Paths.Settings(next.Preview);
                var before = Read(path);
                var original = managed ? Current.Originals[SettingsFile] : before;
                var after = managed && !keep && Equal(Current.LastTerminal, before) ? original :
                    Terminal.Edit(before, original, previous, selected);
                if (keep)
                {
                    next.Originals.Add(SettingsFile, original);
                    next.LastTerminal = after;
                }
                changes.Add(new Change(SettingsFile, path, before, after, !keep));
            }
            var record = selected == Features.None ? null : Utf8.GetBytes(JsonConvert.SerializeObject(next));
            if (record != null && record.Length > 32 * 1024 * 1024) throw new IOException("These files are too large to back up safely.");
            changes.Add(new Change("state.json", Paths.State, stateBytes, record, false));
            return changes;
        }

        // Stage beside the destination, then replace the directory entry atomically.
        // In-place writes would also modify a linked manual checkout.
        private static void Write(string path, byte[] content)
        {
            if (content == null) { File.Delete(path); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, content);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private static void ReplaceChecked(string path, byte[] expected, byte[] content)
        {
            for (int attempt = 0; ; attempt++)
            {
                if (!Equal(Read(path), expected))
                    throw new IOException(Path.GetFileName(path) + " changed. Review the files again.");
                try
                {
                    Write(path, content);
                    return;
                }
                catch (IOException ex)
                {
                    // Retry short sharing/lock violations and ERROR_UNABLE_TO_REMOVE_REPLACED.
                    int error = ex.HResult & 0xFFFF;
                    if (attempt >= 4 || (error != 32 && error != 33 && error != 1175))
                        throw new IOException("Could not update " + path + ". " + ex.Message, ex);
                    Thread.Sleep(65 << attempt);
                }
            }
        }

        public string Apply(List<Change> plan)
        {
            string backup = Path.Combine(Paths.Backups, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 8));
            var changed = plan.Where(c => !Equal(c.Before, c.After)).ToList();
            foreach (var item in plan)
            {
                Verify(item);
                if (item.Before == null || !changed.Contains(item)) continue;
                Directory.CreateDirectory(backup);
                File.WriteAllBytes(Path.Combine(backup, item.Name), item.Before);
            }

            var completed = new Stack<Change>();
            try
            {
                foreach (var item in changed)
                {
                    ReplaceChecked(item.Path, item.Before, item.After);
                    completed.Push(item);
                }
            }
            catch (Exception failure)
            {
                var errors = new List<string>();
                foreach (var item in completed)
                {
                    try { ReplaceChecked(item.Path, item.After, item.Before); }
                    catch (Exception ex) { errors.Add(ex.Message); }
                }
                if (errors.Count != 0)
                    throw new IOException(failure.Message + "\nCheck the backups at " + backup + "\n" + string.Join("\n", errors));
                throw;
            }
            return Directory.Exists(backup) ? backup : null;
        }

        private static void Verify(Change change)
        {
            if (!Equal(Read(change.Path), change.Before))
                throw new IOException(change.Name + " changed since review. Close any editors and review the files again.");
        }
    }
}
