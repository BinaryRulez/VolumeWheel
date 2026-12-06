using System;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using VolumeWheel.Setup;
using VolumeWheel.Tray;

namespace VolumeWheel
{
    internal static class Program
    {
        /// <summary>
        /// One exe does everything:
        /// <list type="bullet">
        /// <item>run from anywhere else than its install folder (download, update) → install itself and start;</item>
        /// <item><c>--uninstall</c> → uninstall;</item>
        /// <item>otherwise → run the tray app.</item>
        /// </list>
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            CommandLine command = CommandLine.Parse(args);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            Settings settings = Settings.Load();
            Texts.Current = Texts.For(settings.Language);

            if (command.Uninstall)
                return Installer.Uninstall(command.Silent);

            if (command.Install || !Installer.IsRunningInstalledCopy)
                return Installer.Install(command.Silent, launch: !command.NoLaunch);

            return RunTray(settings, command.Autostart);
        }

        static int RunTray(Settings settings, bool startedAtLogon)
        {
            using (var mutex = new Mutex(false, AppInfo.MutexName))
            {
                if (!SingleInstance.TryAcquire(mutex, 0))
                {
                    // Already running: ask it to show its balloon. No event means an old script version.
                    if (!SingleInstance.Signal(AppInfo.ShowEventName) && !startedAtLogon)
                        MessageBox.Show(Texts.Current.AlreadyRunningOldVersion, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return ExitCodes.Success;
                }

                try
                {
                    using (EventWaitHandle exitEvent = SingleInstance.CreateEvent(AppInfo.ExitEventName))
                    using (EventWaitHandle showEvent = SingleInstance.CreateEvent(AppInfo.ShowEventName))
                    using (var context = new TrayApplicationContext(settings, startedAtLogon, exitEvent, showEvent))
                    {
                        if (!context.Start()) return ExitCodes.Error;
                        Application.Run(context);
                        return ExitCodes.Success;
                    }
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }
    }
}
