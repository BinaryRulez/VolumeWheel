using System.Globalization;

namespace VolumeWheel
{
    /// <summary>
    /// All user-visible strings, in English and French.
    /// To add a language: add an instance below, a <see cref="LanguageSetting"/> value and a menu entry.
    /// A unit test checks that every string is filled in for every language.
    /// </summary>
    internal sealed class Texts
    {
        // ----- Menu -----
        public string MenuPause { get; private set; }
        public string MenuTrigger { get; private set; }          // {0} = trigger label
        public string MenuStep { get; private set; }             // {0} = step
        public string MenuLanguage { get; private set; }
        public string LanguageSystem { get; private set; }
        public string MenuCheckForUpdates { get; private set; }
        public string MenuCheckingForUpdates { get; private set; }
        public string MenuProjectPage { get; private set; }
        public string MenuUninstall { get; private set; }
        public string MenuQuit { get; private set; }

        // ----- Triggers -----
        public string TriggerRightButton { get; private set; }
        public string TriggerLeftButton { get; private set; }
        public string TriggerMiddleButton { get; private set; }
        public string TriggerAlt { get; private set; }
        public string TriggerShift { get; private set; }

        // ----- Tray tooltip and balloon -----
        public string TooltipVolume { get; private set; }        // {0} = "42 %" or "42 % (muted)"
        public string Percent { get; private set; }              // {0} = number
        public string Muted { get; private set; }
        public string NoAudioDevice { get; private set; }
        public string TooltipUsage { get; private set; }         // {0} = trigger, {1} = step
        public string TooltipPaused { get; private set; }
        public string Welcome { get; private set; }              // {0} = trigger

        // ----- Messages -----
        public string AlreadyRunningOldVersion { get; private set; }
        public string HookFailed { get; private set; }
        public string ResumeFailed { get; private set; }
        public string InstallFailed { get; private set; }        // {0} = error
        public string UninstallConfirm { get; private set; }
        public string UninstallDone { get; private set; }
        public string UpToDate { get; private set; }             // {0} = version
        public string UpdateAvailable { get; private set; }      // {0} = new version, {1} = current version
        public string UpdateCheckFailed { get; private set; }    // {0} = error
        public string UpdateDownloadFailed { get; private set; } // {0} = error

        public static readonly Texts English = new Texts
        {
            MenuPause = "Pause shortcut",
            MenuTrigger = "Hold: {0}",
            MenuStep = "Volume step: {0}",
            MenuLanguage = "Language",
            LanguageSystem = "System default",
            MenuCheckForUpdates = "Check for updates…",
            MenuCheckingForUpdates = "Checking for updates…",
            MenuProjectPage = "Project page",
            MenuUninstall = "Uninstall…",
            MenuQuit = "Quit",

            TriggerRightButton = "Right click",
            TriggerLeftButton = "Left click",
            TriggerMiddleButton = "Middle click",
            TriggerAlt = "Alt",
            TriggerShift = "Shift",

            TooltipVolume = "Volume: {0}",
            Percent = "{0}%",
            Muted = "muted",
            NoAudioDevice = "no audio device",
            TooltipUsage = "{0} + wheel, step {1}",
            TooltipPaused = "Shortcut paused",
            Welcome = "Hold “{0}” and turn the mouse wheel to change the volume.\nRight-click this icon for options.",

            AlreadyRunningOldVersion = "Another VolumeWheel instance (probably an older script version) is already running.\n\nQuit it from its tray icon (right-click > Quit), then try again.",
            HookFailed = "VolumeWheel could not watch the mouse and will close.",
            ResumeFailed = "VolumeWheel could not watch the mouse again. The shortcut stays paused.",
            InstallFailed = "VolumeWheel could not be installed.\n\n{0}",
            UninstallConfirm = "Uninstall VolumeWheel?\n\nThe program, its shortcut, its settings and its automatic start will be removed.",
            UninstallDone = "VolumeWheel has been uninstalled.",
            UpToDate = "You already have the latest version ({0}).",
            UpdateAvailable = "VolumeWheel {0} is available (you have {1}).\n\nInstall it now?",
            UpdateCheckFailed = "Could not check for updates.\n\n{0}",
            UpdateDownloadFailed = "Could not download the update.\n\n{0}",
        };

        public static readonly Texts French = new Texts
        {
            MenuPause = "Mettre le raccourci en pause",
            MenuTrigger = "Touche à maintenir : {0}",
            MenuStep = "Pas du volume : {0}",
            MenuLanguage = "Langue",
            LanguageSystem = "Langue du système",
            MenuCheckForUpdates = "Rechercher des mises à jour…",
            MenuCheckingForUpdates = "Recherche de mises à jour…",
            MenuProjectPage = "Page du projet",
            MenuUninstall = "Désinstaller…",
            MenuQuit = "Quitter",

            TriggerRightButton = "Clic droit",
            TriggerLeftButton = "Clic gauche",
            TriggerMiddleButton = "Clic molette",
            TriggerAlt = "Alt",
            TriggerShift = "Maj (Shift)",

            TooltipVolume = "Volume : {0}",
            Percent = "{0} %",
            Muted = "muet",
            NoAudioDevice = "aucun périphérique audio",
            TooltipUsage = "{0} + molette, pas {1}",
            TooltipPaused = "Raccourci en pause",
            Welcome = "Maintenez « {0} » et tournez la molette pour régler le volume.\nClic droit sur cette icône pour les options.",

            AlreadyRunningOldVersion = "Une autre instance de VolumeWheel (sans doute une ancienne version script) est déjà lancée.\n\nQuittez-la depuis son icône (clic droit > Quitter), puis réessayez.",
            HookFailed = "VolumeWheel n'a pas pu surveiller la souris et va se fermer.",
            ResumeFailed = "VolumeWheel n'a pas pu surveiller la souris à nouveau. Le raccourci reste en pause.",
            InstallFailed = "VolumeWheel n'a pas pu être installé.\n\n{0}",
            UninstallConfirm = "Désinstaller VolumeWheel ?\n\nLe programme, son raccourci, ses réglages et son démarrage automatique seront supprimés.",
            UninstallDone = "VolumeWheel a été désinstallé.",
            UpToDate = "Vous avez déjà la dernière version ({0}).",
            UpdateAvailable = "VolumeWheel {0} est disponible (vous avez la {1}).\n\nL'installer maintenant ?",
            UpdateCheckFailed = "Impossible de rechercher les mises à jour.\n\n{0}",
            UpdateDownloadFailed = "Impossible de télécharger la mise à jour.\n\n{0}",
        };

        /// <summary>Texts currently used by the whole app.</summary>
        public static Texts Current { get; set; } = English;

        public static Texts For(LanguageSetting setting) => For(setting, CultureInfo.CurrentUICulture);

        public static Texts For(LanguageSetting setting, CultureInfo systemCulture)
        {
            switch (setting)
            {
                case LanguageSetting.English: return English;
                case LanguageSetting.French: return French;
                default:
                    return systemCulture != null && systemCulture.TwoLetterISOLanguageName == "fr" ? French : English;
            }
        }
    }
}
