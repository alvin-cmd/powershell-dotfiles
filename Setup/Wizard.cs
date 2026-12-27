using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Dotfiles
{
    internal sealed class Wizard
    {
        public readonly Window Window;
        private readonly Locations paths;
        private readonly Packages packages;
        private Installer installer;
        private readonly StackPanel body;
        private readonly Button next, back, cancel;
        private readonly Brush sky, muted, line;
        private readonly Brush white = Brush("#F6F7FA");
        private readonly Brush good = Brush("#92DFBD");
        private readonly Brush warning = Brush("#F4BA91");
        private Features selection;
        private bool busy;
        private Action advance, previous;
        private string action;

        public Wizard(Locations locations, Packages tools)
        {
            paths = locations;
            packages = tools;
            installer = new Installer(paths);
            selection = installer.Current == null ? Features.Recommended : installer.Current.Selected;
            using (var stream = new MemoryStream(Program.Resource("Window.xaml")))
                Window = (Window)XamlReader.Load(stream);
            Element<Image>("Landscape").Source = ImageResource("Fjord");
            Window.Icon = ImageResource("Icon");
            var area = SystemParameters.WorkArea;
            var scale = Math.Min(1, Math.Min((area.Width - 16) / Window.Width, (area.Height - 16) / Window.Height));
            Window.Width *= scale;
            Window.Height *= scale;
            sky = (Brush)Window.Resources["Sky"];
            line = (Brush)Window.Resources["Line"];
            muted = (Brush)Window.Resources["Muted"];
            body = Element<StackPanel>("Body");
            next = Element<Button>("Next");
            back = Element<Button>("Back");
            cancel = Element<Button>("Cancel");
            next.Click += delegate { Navigate(advance); };
            back.Click += delegate { Navigate(previous); };
            cancel.Click += delegate { Window.Close(); };
            Element<Button>("Minimize").Click += delegate { Window.WindowState = WindowState.Minimized; };
            Element<Button>("Close").Click += delegate { Window.Close(); };
            Window.Closing += delegate(object sender, CancelEventArgs args) { args.Cancel = busy; };
            Window.PreviewKeyDown += delegate(object sender, KeyEventArgs key) {
                if (!busy && key.Key == Key.Escape)
                {
                    key.Handled = true;
                    if (previous != null) Navigate(previous);
                    else Window.Close();
                }
            };
            Element<TextBlock>("Build").Text = "Version " + Program.Version;
            Start();
        }

        private T Element<T>(string name) where T : FrameworkElement
        {
            return (T)Window.FindName(name);
        }

        private static BitmapImage ImageResource(string name)
        {
            var image = new BitmapImage();
            using (var stream = new MemoryStream(Program.Resource(name)))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
            }
            return image;
        }

        private static Brush Brush(string color)
        {
            return (Brush)new BrushConverter().ConvertFromString(color);
        }

        private void Navigate(Action navigate)
        {
            if (navigate == null || busy) return;
            try { navigate(); }
            catch (Exception ex) { MessageBox.Show(Window, ex.Message, Program.Title, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private TextBlock Text(string text, int size, Brush color, bool bold = false)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = color, TextWrapping = TextWrapping.Wrap,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
        }

        private void Steps(int page)
        {
            var steps = Element<StackPanel>("Steps");
            steps.Children.Clear();
            string[] labels = { installer.Current == null ? "Choose setup" : "Manage setup", "Review changes", action, "Finish" };
            for (int i = 0; i < labels.Length; i++)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                bool active = i == page, done = i < page;
                var circle = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), BorderThickness = new Thickness(1.3),
                    BorderBrush = i <= page ? sky : Brush("#8699AC"), Background = active ? sky : Brushes.Transparent };
                var digit = Text(done ? "\u2713" : (i + 1).ToString(), 14, active ? Brush("#0E2234") : done ? sky : white, true);
                digit.HorizontalAlignment = HorizontalAlignment.Center;
                circle.Child = digit;
                row.Children.Add(circle);
                var label = Text(labels[i], 15, active ? sky : done ? white : Brush("#CEDBE6"), active || done);
                label.Margin = new Thickness(14, 0, 0, 0);
                row.Children.Add(label);
                steps.Children.Add(row);
                if (i < 3) steps.Children.Add(new Border { Background = done ? sky : Brush("#658194"), Width = 1, Height = 26,
                    HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(15, 5, 0, 5) });
            }
        }

        private void Page(int step, string heading, string intro, string button, Action onNext, Action onBack)
        {
            Steps(step);
            Element<TextBlock>("Heading").Text = heading;
            Element<TextBlock>("Intro").Text = intro;
            body.Children.Clear();
            Element<ScrollViewer>("Scroller").ScrollToHome();
            previous = onBack;
            advance = onNext;
            back.Content = "Back";
            back.Visibility = onBack == null ? Visibility.Collapsed : Visibility.Visible;
            next.Visibility = onNext == null ? Visibility.Collapsed : Visibility.Visible;
            next.Content = button;
            next.IsEnabled = true;
            cancel.Visibility = step >= 2 ? Visibility.Collapsed : Visibility.Visible;
            Element<Button>("Close").IsEnabled = !busy;
        }

        private void Section(string title, int top)
        {
            var header = Text(title, 14, white, true);
            header.Margin = new Thickness(0, top, 0, 7);
            body.Children.Add(header);
        }

        private void Note(string message, int top, Brush color = null)
        {
            var note = Text(message, 14, color ?? muted);
            note.Margin = new Thickness(0, top, 0, 0);
            body.Children.Add(note);
        }

        private void Link(string title, string target)
        {
            var button = new Button { Content = title + "   \u2197", Foreground = sky, Style = (Style)Window.Resources["Quiet"],
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-10, 5, 0, 0) };
            button.Click += delegate { Navigate(delegate { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }); };
            body.Children.Add(button);
        }

        private void Choice(string label, string description, string symbol, bool check, Action select)
        {
            var content = new DockPanel();
            var icon = new System.Windows.Shapes.Path { Data = Geometry.Parse(symbol), Stroke = sky, StrokeThickness = 1.65,
                StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                Margin = new Thickness(2, 0, 19, 0), VerticalAlignment = VerticalAlignment.Center, Width = 26, Height = 26 };
            content.Children.Add(icon);
            var words = new StackPanel();
            words.Children.Add(Text(label, 17, white, true));
            var detail = Text(description, 14, muted);
            detail.Margin = new Thickness(0, 4, 0, 0);
            words.Children.Add(detail);
            content.Children.Add(words);
            var choice = new RadioButton { GroupName = "Mode", Content = content };
            AutomationProperties.SetName(choice, label + ". " + description);
            choice.Checked += delegate { select(); Steps(0); };
            body.Children.Add(choice);
            choice.IsChecked = check;
        }

        private DockPanel Row(string title, string status, Brush color)
        {
            var row = new DockPanel();
            var value = Text(status, 13, color, true);
            DockPanel.SetDock(value, Dock.Right);
            value.Margin = new Thickness(10, 0, 0, 0);
            row.Children.Add(value);
            row.Children.Add(Text(title, 14, white));
            return row;
        }

        private const string Sliders = "M2 7H6 M12 7H24 M2 19H14 M20 19H24 M6 7 A3 3 0 1 1 12 7 A3 3 0 1 1 6 7 M14 19 A3 3 0 1 1 20 19 A3 3 0 1 1 14 19";
        private const string TerminalIcon = "M4 3H22 Q24 3 24 5 V21 Q24 23 22 23 H4 Q2 23 2 21 V5 Q2 3 4 3 M7 9L11 13L7 17 M13 17H19";
        private const string RepairIcon = "M3 9A10 10 0 1 1 4 19 M3 3V10H10 M9 13L12 16L18 10";
        private const string TrashIcon = "M3 6H23 M6 6L7 23H19L20 6 M10 6V3H16V6 M11 10V19 M15 10V19";

        private void Start()
        {
            installer = new Installer(paths);
            var current = installer.Current;
            if (current == null)
            {
                action = "Install";
                Page(0, "Choose your setup", "Set up PowerShell 7 for your Windows account.", "Review changes", () => Review(Start), null);
                Choice("Recommended", "Install the Git prompt, Fastfetch globe and JetBrainsMono Nerd Font in Windows Terminal with acrylic blur.",
                    TerminalIcon, selection == Features.Recommended, delegate {
                        selection = Features.Recommended;
                        next.Content = "Review changes";
                        advance = () => Review(Start);
                    });
                Choice("Custom", "Pick your tools and appearance. Add Python, uv or zoxide, or switch the greeting to Larp mode.",
                    Sliders, selection != Features.Recommended, delegate {
                        next.Content = "Choose components";
                        advance = Customize;
                    });
                Section("System check", 14);
                var status = new StackPanel();
                var core = packages.Installed(Packages.Catalog[0]);
                status.Children.Add(Row("PowerShell 7", core ? "Already installed" : "Required", core ? good : sky));
                status.Children.Add(new Border { Background = line, Height = 1, Margin = new Thickness(0, 10, 0, 10) });
                status.Children.Add(Row("Windows Package Manager", packages.Available ? "Available" : "WinGet not found", packages.Available ? good : warning));
                body.Children.Add(new Border { Child = status, Padding = new Thickness(15, 12, 15, 12),
                    BorderBrush = line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7) });
                Note("Review downloads and file changes before installing.", 10);
            }
            else
            {
                selection = current.Selected;
                bool update = new Version(current.Version) < new Version(Program.Version);
                action = update ? "Update" : "Modify";
                Page(0, "Manage your setup", "PowerShell dotfiles " + current.Version + " is installed for your account.",
                    "Choose components", Customize, null);
                Choice(update ? "Update to " + Program.Version : "Modify", "Change tools, appearance or the Fastfetch greeting.", Sliders, true,
                    delegate { action = update ? "Update" : "Modify"; next.Content = "Choose components"; advance = Customize; });
                Choice("Repair", "Restore the bundled files and reinstall missing tools.", RepairIcon, false,
                    delegate { action = "Repair"; next.Content = "Review changes"; advance = () => { selection = current.Selected; Review(Start); }; });
                Choice("Uninstall", "Restore your previous files and keep installed apps.", TrashIcon, false,
                    delegate { action = "Uninstall"; next.Content = "Review changes"; advance = () => { selection = Features.None; Review(Start); }; });
                Link("Check for updates on GitHub", Program.Releases);
                if (Directory.Exists(paths.Backups)) Link("Open backups", paths.Backups);
            }
        }

        private void Customize()
        {
            Page(0, "Choose components", "Select the tools and settings to use with this profile.", "Review changes", () => Review(Customize), Start);
            var controls = new Dictionary<Features, CheckBox>();
            foreach (var package in Packages.Catalog)
            {
                if (package.Feature == Features.Zoxide) Section("Optional tools", 12);
                bool found = packages.Installed(package);
                var row = Row(package.Name, found ? "Installed" : "Not installed", found ? good : muted);
                var box = Option(package.Feature, row, package.Name);
                controls.Add(package.Feature, box);
                box.IsEnabled = package.Feature != Features.Core;
            }
            Section("Appearance", 12);
            const string acrylic = "Acrylic blur at 85% opacity";
            const string larp = "Larp mode  ·  Fictional specs with your real user and PC names";
            var blur = Option(Features.Acrylic, Text(acrylic, 14, white), acrylic);
            var fake = Option(Features.Larp, Text(larp, 14, white), larp);
            Action dependencies = delegate {
                blur.IsEnabled = controls[Features.Font].IsEnabled = selection.HasFlag(Features.Terminal);
                if (!blur.IsEnabled) blur.IsChecked = controls[Features.Font].IsChecked = false;
                fake.IsEnabled = selection.HasFlag(Features.Fastfetch);
                if (!fake.IsEnabled) fake.IsChecked = false;
            };
            controls[Features.Terminal].Click += delegate { dependencies(); };
            controls[Features.Fastfetch].Click += delegate { dependencies(); };
            dependencies();
        }

        private CheckBox Option(Features feature, UIElement content, string label)
        {
            var box = new CheckBox { Content = content, IsChecked = selection.HasFlag(feature) };
            AutomationProperties.SetName(box, label);
            box.Checked += delegate { selection |= feature; };
            box.Unchecked += delegate { selection &= ~feature; };
            body.Children.Add(box);
            return box;
        }

        private void Review(Action goBack)
        {
            var plan = installer.Plan(selection);
            var missing = packages.Required(selection).ToList();
            var remove = selection == Features.None;
            var files = plan.Where(x => x.Path != paths.State).ToList();
            var downloads = missing.Count == 0 ? "No downloads needed." :
                "WinGet will download " + string.Join(", ", missing.Select(p => p.Name)) + ".";
            Page(1, "Review changes", remove ? "Installed apps and fonts will stay on this PC." : downloads,
                action, () => Execute(missing, plan, () => Review(goBack)), goBack);

            if (!remove)
            {
                Section("Selected components", 0);
                var names = Packages.Catalog.Where(p => selection.HasFlag(p.Feature)).Select(p => p.Name).ToList();
                if (selection.HasFlag(Features.Acrylic)) names.Add("Acrylic at 85% opacity");
                if (selection.HasFlag(Features.Larp)) names.Add("Larp mode");
                Note(string.Join("  ·  ", names.Select(n => n.Replace(' ', '\u00A0'))), 0);
            }
            Section("Files for this account", remove ? 0 : 17);
            foreach (var change in files)
            {
                var row = Row(change.Name, change.Action, change.Action == "Keep" ? muted : sky);
                row.ToolTip = change.Path;
                row.Margin = new Thickness(0, 3, 0, 3);
                body.Children.Add(row);
            }
            if (files.Any(c => c.Name == "settings.json" && c.Action != "Keep"))
                Note("Settings apply to Terminal defaults. Rewriting JSON can remove comments.", 10);
            if (files.Any(c => c.Before != null && c.Action != "Keep"))
                Note("Backups go to %LOCALAPPDATA%\\PowerShellDotfiles\\Backups.", 10);
            if (missing.Count > 0 && !packages.Available)
            {
                Note("WinGet is missing. Install App Installer or go back and select only tools you already have.", 12, warning);
                Link("Get App Installer", "https://apps.microsoft.com/detail/9nblggh4nns1");
                next.IsEnabled = false;
                return;
            }
            var agreement = remove ? "Restore my original files and remove files added by setup." :
                missing.Count == 0 ? "Apply these changes to my account." :
                "Apply these changes and accept the WinGet source and package agreements for the downloads above.";
            var confirm = new CheckBox { Content = Text(agreement, 14, white), Margin = new Thickness(-8, 11, 0, 0) };
            AutomationProperties.SetName(confirm, agreement);
            next.IsEnabled = false;
            confirm.Checked += delegate { next.IsEnabled = true; };
            confirm.Unchecked += delegate { next.IsEnabled = false; };
            body.Children.Add(confirm);
        }

        private async void Execute(List<Package> missing, List<Change> plan, Action retry)
        {
            busy = true;
            bool removing = selection == Features.None;
            Page(2, removing ? "Restoring your files" : "Setting up PowerShell",
                "Keep this window open until setup finishes.", null, null, null);
            var status = Text("Preparing setup", 17, white, true);
            body.Children.Add(status);
            var progress = new Border { Background = sky, CornerRadius = new CornerRadius(3),
                Width = 0, HorizontalAlignment = HorizontalAlignment.Left };
            var track = new Border { Background = line, Child = progress, Height = 6, CornerRadius = new CornerRadius(3),
                Margin = new Thickness(0, 16, 0, 15) };
            body.Children.Add(track);
            var count = Text("", 14, muted);
            body.Children.Add(count);
            try
            {
                int total = missing.Count + 1;
                for (int i = 0; i < missing.Count; i++)
                {
                    var item = missing[i];
                    status.Text = "Installing " + item.Name;
                    count.Text = "Step " + (i + 1) + " of " + total + "   ·   Windows may ask for permission.";
                    await Task.Run(() => packages.Install(item));
                    progress.Width = track.ActualWidth * (i + 1) / total;
                    Note("\u2713   " + item.Name, 10, good);
                }
                status.Text = removing ? "Restoring settings" : "Applying your profile";
                count.Text = "Step " + total + " of " + total;
                var snapshot = await Task.Run(() => installer.Apply(plan));
                busy = false;
                Page(3, removing ? "Dotfiles removed" : "PowerShell is ready",
                    removing ? "Open a fresh PowerShell tab to use your restored profile." :
                    "Open a new PowerShell 7 tab to load your profile.", "Finish", Window.Close, null);
                Section(removing ? "Uninstall complete" : "Setup complete", 2);
                if (removing)
                    Note("Your previously installed tools, fonts and backups are still available.", 2);
                else
                {
                    Note("If Windows Terminal was open during setup, close it and reopen it so it can find new tools.", 2);
                    if (selection.HasFlag(Features.Fastfetch))
                        Note(selection.HasFlag(Features.Larp) ? "Larp mode is on. The greeting uses fictional hardware and your real user and PC names." :
                            "The Fastfetch globe will appear beside your system details.", 13);
                    Note("Run this setup again to change components, repair files or uninstall.", 13);
                }
                if (snapshot != null) Link("View saved backups", snapshot);
            }
            catch (Exception ex)
            {
                busy = false;
                Page(3, "Setup stopped", "Review the issue below before trying again.", "Close", Window.Close, retry);
                back.Content = "Review again";
                Note(ex.Message, 4, warning);
                if (missing.Count != 0) Note("Packages already installed by WinGet remain installed.", 16);
                if (Directory.Exists(paths.Backups)) Link("View backups", paths.Backups);
            }
        }
    }
}
