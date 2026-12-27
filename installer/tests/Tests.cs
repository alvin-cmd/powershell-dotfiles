using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Path = System.IO.Path;

namespace Dotfiles
{
    // Test-only entry point. The shipping executable does not contain this class.
    internal static class Tests
    {
        private static readonly string Root = Path.GetFullPath("obj");
        private static readonly string Run = Path.Combine(Path.GetTempPath(), "ps-dotfiles-" + Guid.NewGuid().ToString("N"));
        private static int passed;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateHardLink(string newPath, string existingPath, IntPtr reserved);

        private static Locations Fixture(string name)
        {
            string dir = Path.Combine(Run, name);
            return new Locations(dir, Path.Combine(dir, "My Documents"), Path.Combine(dir, "Local"));
        }

        private sealed class MockPackages : Packages
        {
            public bool Fail;
            public bool WinGet = true;
            public override bool Available { get { return WinGet; } }
            public readonly List<Package> InstalledNow = new List<Package>();
            public override bool Installed(Package p)
            {
                return p.Feature == Features.Core || p.Feature == Features.Terminal || InstalledNow.Contains(p);
            }
            public override void Install(Package p)
            {
                if (Fail) throw new InvalidOperationException("Simulated package failure");
                InstalledNow.Add(p);
            }
        }

        [STAThread]
        public static int Main()
        {
            try
            {
                Program.LoadDependencies();
                new Application();
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                FileTests();
                InterfaceTests();
                Console.WriteLine("{0} tests passed. No system packages or user profiles were changed.", passed);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.ToString()); return 1; }
            finally { if (Directory.Exists(Run)) Directory.Delete(Run, true); }
        }

        private static void Check(bool success, string label)
        {
            if (!success) throw new Exception("Test failed: " + label);
            Console.WriteLine("OK  " + label);
            passed++;
        }

        private static void Put(string file, string value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, value);
        }

        private static void FileTests()
        {
            var locations = Fixture("existing");
            var installer = new Installer(locations);
            var original = "// User preferences\n{\"profiles\":{\"defaults\":{\"font\":{\"size\":15},\"opacity\":68,},\"list\":[]},\"other\":2}";
            string terminal = locations.Settings(false);
            Put(terminal, original);
            var plan = installer.Plan(Features.Recommended);
            string profile = plan.Single(c => c.Name.EndsWith(".ps1")).Path;
            string fetch = plan.Single(c => c.Name == "config.jsonc").Path;
            string theme = plan.Single(c => c.Name == "star.omp.json").Path;
            Put(profile, "# Original profile");
            Put(fetch, "old config");
            var stale = false;
            try { installer.Apply(plan); } catch (IOException) { stale = true; }
            Check(stale && !File.Exists(locations.State), "Reject a changed destination after review");
            plan = installer.Plan(Features.Recommended);
            string snapshot = installer.Apply(plan);
            Check(File.ReadAllText(Path.Combine(snapshot, Path.GetFileName(profile))) == "# Original profile", "Back up old profile");
            Check(File.ReadAllBytes(fetch).SequenceEqual(Program.Resource("Fastfetch")), "Install the live greeting");
            Check(File.ReadAllText(profile).Contains("oh-my-posh") && !File.ReadAllText(profile).Contains("zoxide"), "Build selected profile");
            File.Copy(profile, Path.Combine(Root, "recommended.ps1"), true);
            var settings = JObject.Parse(File.ReadAllText(terminal));
            var defaults = settings["profiles"]["defaults"];
            Check((int)defaults["font"]["size"] == 15 && (int)defaults["opacity"] == 85 &&
                (bool)defaults["useAcrylic"] && (string)defaults["font"]["face"] == "JetBrainsMono Nerd Font", "Merge Terminal JSON with comments and trailing commas");
            installer = new Installer(locations);
            Check(installer.Apply(installer.Plan(Features.Recommended)) == null, "Keep matching files on repair");
            var full = Features.Recommended | Features.Zoxide | Features.Uv | Features.Python | Features.Larp;
            installer.Apply(installer.Plan(full));
            installer = new Installer(locations);
            Check(File.ReadAllBytes(fetch).SequenceEqual(Program.Resource("Larp")), "Switch to Larp mode");
            Check(File.ReadAllText(profile).Contains("uvx") && File.ReadAllText(profile).Contains("zoxide") &&
                File.ReadAllText(profile).Contains("function venv"), "Enable Python and shell tools");
            File.Delete(theme);
            Put(profile, "# My customizations");
            snapshot = installer.Apply(installer.Plan(full));
            Check(File.Exists(theme) && File.ReadAllText(Path.Combine(snapshot, Path.GetFileName(profile))) == "# My customizations", "Repair lost files and back up subsequent edits");
            installer = new Installer(locations);
            installer.Apply(installer.Plan(Features.Core));
            Check(File.ReadAllText(fetch) == "old config" && !File.Exists(theme) && File.ReadAllText(terminal) == original,
                "Restore deselected tools and byte-identical settings");
            File.Copy(profile, Path.Combine(Root, "minimal.ps1"), true);
            installer = new Installer(locations);
            installer.Apply(installer.Plan(Features.Recommended));
            settings["other"] = 17;
            defaults["opacity"] = 70;
            Put(terminal, settings.ToString());
            installer = new Installer(locations);
            installer.Apply(installer.Plan(Features.None));
            settings = JObject.Parse(File.ReadAllText(terminal));
            Check((int)settings["other"] == 17 && (int)settings["profiles"]["defaults"]["opacity"] == 70 &&
                settings["profiles"]["defaults"]["font"]["face"] == null, "Keep later Terminal changes on uninstall");
            Check(!File.Exists(locations.State) && File.ReadAllText(profile) == "# Original profile" && File.ReadAllText(fetch) == "old config",
                "Restore original files across upgrades and repairs");

            locations = Fixture("failure");
            installer = new Installer(locations);
            Put(locations.Settings(false), "{broken json");
            bool invalid = false;
            try { installer.Plan(Features.Recommended); } catch (InvalidDataException) { invalid = true; }
            Check(invalid && !File.Exists(locations.State), "Reject malformed Terminal settings before writing");
            plan = installer.Plan(Features.Core | Features.Prompt);
            var first = plan[0];
            var second = plan[1];
            Put(first.Path, "keep first");
            Put(second.Path, "keep second");
            plan = installer.Plan(Features.Core | Features.Prompt);
            bool failed = false;
            using (File.Open(second.Path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                try { installer.Apply(plan); } catch (IOException) { failed = true; }
            }
            Check(failed && File.ReadAllText(first.Path) == "keep first" && File.ReadAllText(second.Path) == "keep second" &&
                !File.Exists(locations.State), "Roll back previous writes when a file is locked");

            locations = Fixture("preview");
            Put(locations.Settings(true), "{}");
            installer = new Installer(locations);
            installer.Apply(installer.Plan(Features.Recommended));
            Check(!File.Exists(locations.Settings(false)) && File.ReadAllText(locations.Settings(true)).Contains("opacity"), "Support Terminal Preview");

            locations = Fixture("manual");
            installer = new Installer(locations);
            var linkedProfile = installer.Plan(Features.Core).Single(x => x.Name.EndsWith(".ps1")).Path;
            var checkout = Path.Combine(locations.Home, "my-repo", "profile.ps1");
            Put(checkout, "# Manual profile");
            Directory.CreateDirectory(Path.GetDirectoryName(linkedProfile));
            Check(CreateHardLink(linkedProfile, checkout, IntPtr.Zero), "Create a manual checkout fixture");
            installer.Apply(installer.Plan(Features.Core));
            Check(File.ReadAllText(checkout) == "# Manual profile" && File.ReadAllText(linkedProfile) != File.ReadAllText(checkout),
                "Replacing a hard link leaves the manual checkout untouched");
            var changed = new Installer(locations);
            changed.Apply(changed.Plan(Features.None));
            Check(File.ReadAllText(linkedProfile) == "# Manual profile", "Restore the old profile content");
        }

        private static T Get<T>(Wizard w, string name) where T : FrameworkElement
        {
            return (T)w.Window.FindName(name);
        }

        private static void Click(Wizard w, string name)
        {
            var button = Get<Button>(w, name);
            if (!button.IsEnabled) throw new Exception(name + " is disabled.");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        private static void Render(Wizard w, string name)
        {
            var root = (FrameworkElement)w.Window.Content;
            root.Measure(new Size(916, 644));
            root.Arrange(new Rect(0, 0, 916, 644));
            root.UpdateLayout();
            if (name == "welcome" || name == "custom")
                Check(Get<ScrollViewer>(w, "Scroller").ScrollableHeight == 0, name + " fits without scrolling");
            var pixels = new RenderTargetBitmap(1832, 1288, 192, 192, PixelFormats.Pbgra32);
            pixels.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(pixels));
            using (var file = File.Create(Path.Combine(Root, name + ".png"))) png.Save(file);
        }

        private static void Confirm(Wizard w)
        {
            Get<StackPanel>(w, "Body").Children.OfType<CheckBox>().Single().IsChecked = true;
            Click(w, "Next");
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
            var frame = new DispatcherFrame();
            var timeout = DateTime.UtcNow.AddSeconds(10);
            timer.Tick += delegate {
                if (Get<Button>(w, "Next").Visibility == Visibility.Visible || DateTime.UtcNow > timeout) frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
        }

        private static void InterfaceTests()
        {
            var locations = Fixture("ui");
            var mock = new MockPackages();
            var wizard = new Wizard(locations, mock);
            Render(wizard, "welcome");
            var body = Get<StackPanel>(wizard, "Body");
            body.Children.OfType<RadioButton>().Last().IsChecked = true;
            Click(wizard, "Next");
            Render(wizard, "custom");
            Check(body.Children.OfType<CheckBox>().Count() == 10, "Show all components");
            Click(wizard, "Next");
            Render(wizard, "review");
            Check(!Get<Button>(wizard, "Next").IsEnabled && !File.Exists(locations.State), "Require confirmation before install");
            mock.Fail = true;
            Confirm(wizard);
            Check(!File.Exists(locations.State) && Get<TextBlock>(wizard, "Heading").Text == "Setup stopped", "Failed download leaves profile untouched");
            mock.Fail = false;
            Click(wizard, "Back");
            Confirm(wizard);
            Render(wizard, "finish");
            Check(mock.InstalledNow.Count == 3 && new Installer(locations).Current.Selected == Features.Recommended, "Install missing packages only");
            var record = JObject.Parse(File.ReadAllText(locations.State));
            record["Version"] = "0.0.1";
            Put(locations.State, record.ToString());
            var update = new Wizard(locations, mock);
            Click(update, "Next");
            Click(update, "Next");
            Check((string)Get<Button>(update, "Next").Content == "Update", "Offer update for an older installation");
            Confirm(update);
            Check(new Installer(locations).Current.Version == Program.Version, "Update the user installation");
            var manage = new Wizard(locations, mock);
            Render(manage, "manage");
            Get<StackPanel>(manage, "Body").Children.OfType<RadioButton>().ElementAt(1).IsChecked = true;
            Click(manage, "Next");
            Check((string)Get<Button>(manage, "Next").Content == "Repair", "Review repair separately");
            Click(manage, "Back");
            Get<StackPanel>(manage, "Body").Children.OfType<RadioButton>().Last().IsChecked = true;
            Click(manage, "Next");
            Render(manage, "uninstall");
            Confirm(manage);
            Check(!File.Exists(locations.State) && !File.Exists(locations.Settings(false)) && mock.InstalledNow.Count == 3,
                "Uninstall without removing packages");
            mock.WinGet = false;
            mock.InstalledNow.Clear();
            var offline = new Wizard(locations, mock);
            Click(offline, "Next");
            Check(!Get<Button>(offline, "Next").IsEnabled, "Block downloads without WinGet");
        }
    }
}
