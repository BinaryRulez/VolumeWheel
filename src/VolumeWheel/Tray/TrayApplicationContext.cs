using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using VolumeWheel.Audio;
using VolumeWheel.Input;
using VolumeWheel.Setup;

namespace VolumeWheel.Tray
{
    /// <summary>The running app: tray icon, menu, mouse hook, and the link with installers/updaters.</summary>
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        const int RefreshIntervalMilliseconds = 150;
        const int TooltipMaxLength = 63; // NotifyIcon.Text limit on .NET Framework

        readonly Settings settings;
        readonly bool startedAtLogon;
        readonly EventWaitHandle exitEvent;
        readonly EventWaitHandle showEvent;
        readonly NotifyIcon notifyIcon;
        readonly ContextMenuStrip menu;
        readonly System.Windows.Forms.Timer timer;
        readonly VolumeHook hook;
        readonly TrayIconRenderer renderer = new TrayIconRenderer();

        ToolStripMenuItem updateItem;
        string lastState;
        bool checkingForUpdates;
        bool shutDown;
        bool paused; // not saved: the shortcut is active again at the next start

        public TrayApplicationContext(Settings settings, bool startedAtLogon, EventWaitHandle exitEvent, EventWaitHandle showEvent)
        {
            this.settings = settings;
            this.startedAtLogon = startedAtLogon;
            this.exitEvent = exitEvent;
            this.showEvent = showEvent;

            hook = new VolumeHook(SystemVolume.Change) { Step = settings.Step, Trigger = settings.Trigger };
            menu = new ContextMenuStrip();
            notifyIcon = new NotifyIcon { ContextMenuStrip = menu };
            timer = new System.Windows.Forms.Timer { Interval = RefreshIntervalMilliseconds };
            timer.Tick += (s, e) => OnTick();
        }

        static Texts T => Texts.Current;

        /// <summary>Shows the icon and starts watching the mouse. Returns false if the hook could not be installed.</summary>
        public bool Start()
        {
            BuildMenu();
            RefreshTray(force: true);
            notifyIcon.Visible = true;

            if (!hook.Install())
            {
                MessageBox.Show(T.HookFailed, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                Shutdown();
                return false;
            }

            Installer.EnableAutostart(); // launching the app (again) turns the automatic start back on
            timer.Start();
            if (!startedAtLogon) ShowWelcome();

            // An update leaves its installer in the temp folder; remove it once that installer has exited.
            Task.Delay(TimeSpan.FromSeconds(20)).ContinueWith(_ => Updater.CleanupDownloads());
            return true;
        }

        // ---------------------------------------------------------------- menu

        void BuildMenu()
        {
            ClearItems(menu.Items);

            menu.Items.Add(new ToolStripMenuItem(AppInfo.Name + " " + AppInfo.VersionText) { Enabled = false });
            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(new ToolStripMenuItem(T.MenuPause, null, (s, e) => TogglePause()) { Checked = paused });
            menu.Items.Add(new ToolStripSeparator());

            var triggerMenu = new ToolStripMenuItem(string.Format(T.MenuTrigger, settings.Trigger.Label(T)));
            foreach (Trigger trigger in TriggerExtensions.All)
            {
                Trigger value = trigger;
                triggerMenu.DropDownItems.Add(new ToolStripMenuItem(value.Label(T), null, (s, e) => SetTrigger(value))
                {
                    Checked = value == settings.Trigger,
                });
            }
            menu.Items.Add(triggerMenu);

            var stepMenu = new ToolStripMenuItem(string.Format(T.MenuStep, settings.Step));
            for (int step = Settings.MinStep; step <= Settings.MaxStep; step++)
            {
                int value = step;
                stepMenu.DropDownItems.Add(new ToolStripMenuItem(value.ToString(), null, (s, e) => SetStep(value))
                {
                    Checked = value == settings.Step,
                });
            }
            menu.Items.Add(stepMenu);

            var languageMenu = new ToolStripMenuItem(T.MenuLanguage);
            AddLanguage(languageMenu, LanguageSetting.System, T.LanguageSystem);
            AddLanguage(languageMenu, LanguageSetting.English, "English");
            AddLanguage(languageMenu, LanguageSetting.French, "Français");
            menu.Items.Add(languageMenu);

            menu.Items.Add(new ToolStripSeparator());
            updateItem = new ToolStripMenuItem(checkingForUpdates ? T.MenuCheckingForUpdates : T.MenuCheckForUpdates, null, (s, e) => CheckForUpdates())
            {
                Enabled = !checkingForUpdates,
            };
            menu.Items.Add(updateItem);
            menu.Items.Add(new ToolStripMenuItem(T.MenuProjectPage, null, (s, e) => OpenProjectPage()));

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(T.MenuUninstall, null, (s, e) => Uninstall()));
            menu.Items.Add(new ToolStripMenuItem(T.MenuQuit, null, (s, e) => Quit()));
        }

        /// <summary>
        /// Removes and disposes every item. Disposing an item also removes it from its menu, so the
        /// items are copied first: disposing them while enumerating the collection would throw.
        /// </summary>
        internal static void ClearItems(ToolStripItemCollection items)
        {
            var old = new ToolStripItem[items.Count];
            items.CopyTo(old, 0);
            items.Clear();
            foreach (ToolStripItem item in old) item.Dispose();
        }

        void AddLanguage(ToolStripMenuItem parent, LanguageSetting language, string label)
        {
            parent.DropDownItems.Add(new ToolStripMenuItem(label, null, (s, e) => SetLanguage(language))
            {
                Checked = settings.Language == language,
            });
        }

        /// <summary>
        /// Pause removes the mouse hook entirely, so clicks, drags and the wheel reach applications
        /// exactly as if VolumeWheel were not running (useful in games). Resume installs it again.
        /// </summary>
        void TogglePause()
        {
            if (paused)
            {
                if (!hook.Install())
                {
                    ShowMessage(T.ResumeFailed, MessageBoxIcon.Warning);
                    return;
                }
                paused = false;
            }
            else
            {
                hook.Dispose();
                paused = true;
            }
            menu.BeginInvoke((Action)(() =>
            {
                BuildMenu();
                RefreshTray(force: true);
            }));
        }

        void SetTrigger(Trigger trigger)
        {
            settings.Trigger = trigger;
            hook.Trigger = trigger;
            SettingsChanged();
        }

        void SetStep(int step)
        {
            settings.Step = step;
            hook.Step = settings.Step;
            SettingsChanged();
        }

        void SetLanguage(LanguageSetting language)
        {
            settings.Language = language;
            Texts.Current = Texts.For(language);
            SettingsChanged();
        }

        void SettingsChanged()
        {
            settings.Save();
            // Rebuild after the click has been fully processed by the menu.
            menu.BeginInvoke((Action)(() =>
            {
                BuildMenu();
                RefreshTray(force: true);
            }));
        }

        // ---------------------------------------------------------------- tray icon

        void OnTick()
        {
            if (exitEvent.WaitOne(0))
            {
                // An installer, updater or uninstaller asked us to close. Keep the automatic start.
                Shutdown();
                return;
            }
            if (showEvent.WaitOne(0)) ShowWelcome();
            RefreshTray(force: false);
        }

        void RefreshTray(bool force)
        {
            int percent;
            bool muted;
            bool hasDevice = SystemVolume.TryGetState(out percent, out muted);
            if (!hasDevice) percent = -1;

            string state = percent + "|" + muted + "|" + paused;
            if (!force && state == lastState) return;
            lastState = state;

            renderer.Apply(notifyIcon, percent, muted, paused);

            string volume = !hasDevice
                ? T.NoAudioDevice
                : string.Format(T.Percent, percent) + (muted ? " (" + T.Muted + ")" : "");
            string tooltip = string.Format(T.TooltipVolume, volume) + "\n" +
                             (paused ? T.TooltipPaused : string.Format(T.TooltipUsage, settings.Trigger.Label(T), settings.Step));
            notifyIcon.Text = tooltip.Length > TooltipMaxLength ? tooltip.Substring(0, TooltipMaxLength) : tooltip;
        }

        void ShowWelcome()
        {
            notifyIcon.ShowBalloonTip(4000, AppInfo.Name + " " + AppInfo.VersionText,
                string.Format(T.Welcome, settings.Trigger.Label(T)), ToolTipIcon.Info);
        }

        // ---------------------------------------------------------------- actions

        async void CheckForUpdates()
        {
            if (checkingForUpdates) return;
            checkingForUpdates = true;
            updateItem.Text = T.MenuCheckingForUpdates;
            updateItem.Enabled = false;
            try
            {
                GitHubRelease release;
                try
                {
                    release = await Task.Run(() => Updater.GetLatestRelease());
                }
                catch (Exception ex)
                {
                    ShowMessage(string.Format(T.UpdateCheckFailed, ex.Message), MessageBoxIcon.Warning);
                    return;
                }

                if (!Updater.IsNewer(release.Version, AppInfo.Version))
                {
                    ShowMessage(string.Format(T.UpToDate, AppInfo.VersionText), MessageBoxIcon.Information);
                    return;
                }

                string question = string.Format(T.UpdateAvailable, release.Version.ToString(3), AppInfo.VersionText);
                if (MessageBox.Show(question, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    string installer = await Task.Run(() => Updater.Download(release));
                    // The new version closes this one through the exit event, installs itself and starts.
                    Installer.Launch(installer, "--install");
                }
                catch (Exception ex)
                {
                    ShowMessage(string.Format(T.UpdateDownloadFailed, ex.Message), MessageBoxIcon.Warning);
                }
            }
            finally
            {
                checkingForUpdates = false;
                if (!shutDown && !updateItem.IsDisposed)
                {
                    updateItem.Text = T.MenuCheckForUpdates;
                    updateItem.Enabled = true;
                }
            }
        }

        static void OpenProjectPage()
        {
            try { Process.Start(new ProcessStartInfo(AppInfo.RepositoryUrl) { UseShellExecute = true }); } catch { }
        }

        void Uninstall()
        {
            if (MessageBox.Show(T.UninstallConfirm, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            // Stop the hook and hide the icon first, but leave the message loop running for the message box.
            timer.Stop();
            hook.Dispose();
            notifyIcon.Visible = false;

            string done = T.UninstallDone;
            Installer.RemoveInstallation(); // the folder itself is deleted shortly after this process exits
            MessageBox.Show(done, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Shutdown();
        }

        /// <summary>"Quit": close and do not start with the next session.</summary>
        void Quit()
        {
            Installer.DisableAutostart();
            Shutdown();
        }

        void Shutdown()
        {
            if (shutDown) return;
            shutDown = true;
            timer.Stop();
            hook.Dispose();
            notifyIcon.Visible = false;
            ExitThread();
        }

        static void ShowMessage(string text, MessageBoxIcon icon) =>
            MessageBox.Show(text, AppInfo.Name, MessageBoxButtons.OK, icon);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Shutdown();
                timer.Dispose();
                notifyIcon.Dispose();
                menu.Dispose();
                renderer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
