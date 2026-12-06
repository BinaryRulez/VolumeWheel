using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using VolumeWheel.Native;

namespace VolumeWheel.Setup
{
    /// <summary>
    /// Per-user installation, no admin rights needed:
    /// <list type="bullet">
    /// <item>exe in %LOCALAPPDATA%\Programs\VolumeWheel</item>
    /// <item>"Installed apps" entry in HKCU\…\Uninstall\VolumeWheel</item>
    /// <item>Start menu shortcut</item>
    /// <item>start with the session through HKCU\…\Run (removed by "Quit")</item>
    /// </list>
    /// </summary>
    internal static class Installer
    {
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppInfo.Name;
        static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

        public static string InstallDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppInfo.Name);

        public static string InstalledExePath => Path.Combine(InstallDirectory, AppInfo.ExeName);

        public static string ShortcutPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppInfo.Name + ".lnk");

        public static string CurrentExePath => Assembly.GetExecutingAssembly().Location;

        public static bool IsRunningInstalledCopy => SamePath(CurrentExePath, InstalledExePath);

        // ---------------------------------------------------------------- install

        /// <summary>Installs or updates this exe for the current user. Returns an <see cref="ExitCodes"/> value.</summary>
        public static int Install(bool silent, bool launch)
        {
            try
            {
                if (!SingleInstance.StopRunningInstance(StopTimeout))
                {
                    if (!silent) ShowError(Texts.Current.AlreadyRunningOldVersion);
                    return ExitCodes.InstanceStillRunning;
                }

                Directory.CreateDirectory(InstallDirectory);
                if (!IsRunningInstalledCopy) CopyWithRetry(CurrentExePath, InstalledExePath);
                RemoveDownloadMark(InstalledExePath);

                RegisterUninstallEntry();
                CreateShortcut();
                EnableAutostart();

                if (launch) Launch(InstalledExePath, null);
                return ExitCodes.Success;
            }
            catch (Exception ex)
            {
                if (!silent) ShowError(string.Format(Texts.Current.InstallFailed, ex.Message));
                return ExitCodes.Error;
            }
        }

        public static void EnableAutostart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                    key.SetValue(AppInfo.Name, Quote(InstalledExePath) + " --autostart", RegistryValueKind.String);
            }
            catch { }
        }

        public static void DisableAutostart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                    key?.DeleteValue(AppInfo.Name, false);
            }
            catch { }
        }

        static void RegisterUninstallEntry()
        {
            string exe = InstalledExePath;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                key.SetValue("DisplayName", AppInfo.Name);
                key.SetValue("DisplayVersion", AppInfo.VersionText);
                key.SetValue("Publisher", AppInfo.Publisher);
                key.SetValue("DisplayIcon", exe + ",0");
                key.SetValue("InstallLocation", InstallDirectory);
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                key.SetValue("UninstallString", Quote(exe) + " --uninstall");
                key.SetValue("QuietUninstallString", Quote(exe) + " --uninstall --silent");
                key.SetValue("URLInfoAbout", AppInfo.RepositoryUrl);
                key.SetValue("HelpLink", AppInfo.RepositoryUrl);
                key.SetValue("URLUpdateInfo", AppInfo.RepositoryUrl + "/releases");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(exe).Length / 1024), RegistryValueKind.DWord);
            }
        }

        static void CreateShortcut()
        {
            // WScript.Shell is available on every Windows; late binding avoids an interop assembly.
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ShortcutPath));
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { ShortcutPath });
                Type t = shortcut.GetType();
                t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { InstalledExePath });
                t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { InstallDirectory });
                t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { InstalledExePath + ",0" });
                t.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Mouse wheel volume control" });
                t.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            catch
            {
                // A missing shortcut is not worth failing the installation.
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
            }
        }

        // ---------------------------------------------------------------- uninstall

        /// <summary>Uninstalls from the command line ("Installed apps" or <c>--uninstall</c>).</summary>
        public static int Uninstall(bool silent)
        {
            if (!silent && !Confirm(Texts.Current.UninstallConfirm)) return ExitCodes.Success;

            if (!SingleInstance.StopRunningInstance(StopTimeout))
            {
                if (!silent) ShowError(Texts.Current.AlreadyRunningOldVersion);
                return ExitCodes.InstanceStillRunning;
            }

            RemoveInstallation();
            if (!silent) ShowInfo(Texts.Current.UninstallDone);
            return ExitCodes.Success;
        }

        /// <summary>Removes everything the installer created, and the settings.</summary>
        public static void RemoveInstallation()
        {
            DisableAutostart();
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false); } catch { }
            try { if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath); } catch { }
            Settings.DeleteAll();
            DeleteInstallDirectory();
        }

        static void DeleteInstallDirectory()
        {
            string dir = InstallDirectory;
            if (!Directory.Exists(dir)) return;

            if (!IsInside(CurrentExePath, dir))
            {
                try { Directory.Delete(dir, true); return; }
                catch { /* still in use: fall back to the delayed deletion below */ }
            }

            // Our own exe cannot be deleted while it runs: a hidden cmd retries for up to a minute after we exit.
            string command = "/d /c for /l %i in (1,1,60) do @(ping -n 2 127.0.0.1 >nul & rmdir /s /q " + Quote(dir) +
                             " 2>nul & if not exist " + Quote(dir) + " exit)";
            Process.Start(new ProcessStartInfo("cmd.exe", command)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetTempPath(),
            });
        }

        // ---------------------------------------------------------------- helpers

        public static void Launch(string exe, string arguments)
        {
            Process.Start(new ProcessStartInfo(exe, arguments ?? "")
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(exe),
            });
        }

        static void CopyWithRetry(string source, string destination)
        {
            // Right after the previous instance exits, Windows may still hold its exe for a moment.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Copy(source, destination, true);
                    return;
                }
                catch (IOException) when (attempt < 40) { Thread.Sleep(250); }
                catch (UnauthorizedAccessException) when (attempt < 40) { Thread.Sleep(250); }
            }
        }

        /// <summary>Removes the "downloaded from the Internet" mark so Windows does not warn again for the installed copy.</summary>
        static void RemoveDownloadMark(string path) => NativeMethods.DeleteFile(path + ":Zone.Identifier");

        static string Quote(string path) => "\"" + path + "\"";

        static bool SamePath(string a, string b) =>
            string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

        static bool IsInside(string file, string directory)
        {
            string dir = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return Path.GetFullPath(file).StartsWith(dir, StringComparison.OrdinalIgnoreCase);
        }

        static bool Confirm(string message) =>
            MessageBox.Show(message, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        static void ShowInfo(string message) =>
            MessageBox.Show(message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);

        static void ShowError(string message) =>
            MessageBox.Show(message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
