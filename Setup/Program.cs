using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("PowerShell dotfiles setup")]
[assembly: AssemblyProduct("PowerShell dotfiles")]
[assembly: AssemblyCompany("alvin-cmd")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Dotfiles
{
    internal static class Program
    {
        public static readonly string Version = typeof(Program).Assembly.GetName().Version.ToString(3);
        public const string Releases = "https://github.com/alvin-cmd/powershell-dotfiles/releases/latest";
        public const string Title = "PowerShell dotfiles";

        public static byte[] Resource(string name)
        {
            using (var stream = typeof(Program).Assembly.GetManifestResourceStream(name))
            using (var buffer = new MemoryStream())
            {
                if (stream == null) throw new InvalidDataException("Missing setup resource: " + name);
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        public static string Text(string name)
        {
            return Encoding.UTF8.GetString(Resource(name)).TrimStart('\uFEFF');
        }

        public static void LoadDependencies()
        {
            var json = Assembly.Load(Resource("Newtonsoft.Json.dll"));
            AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs args) {
                return args.Name == json.FullName ? json : null;
            };
        }

        [STAThread]
        public static void Main()
        {
            bool first;
            using (var mutex = new Mutex(true, @"Local\AlvinCmd.PowerShellDotfiles.Setup", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Setup is already open.", Title);
                    return;
                }
                try
                {
                    LoadDependencies();
                    Run();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.GetBaseException().Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private static void Run()
        {
            var app = new Application();
            var wizard = new Wizard(Locations.Current(), new Packages());
            app.Run(wizard.Window);
        }
    }
}
