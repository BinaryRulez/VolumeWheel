using System;
using Microsoft.Win32;

namespace VolumeWheel
{
    internal enum LanguageSetting
    {
        /// <summary>Follow the Windows display language.</summary>
        System,
        English,
        French,
    }

    /// <summary>User settings, stored in HKCU\Software\VolumeWheel (compatible with the PowerShell versions).</summary>
    internal sealed class Settings
    {
        public const string RegistryPath = @"Software\VolumeWheel";
        public const int MinStep = 1;
        public const int MaxStep = 10;
        public const int DefaultStep = 2;

        int step = DefaultStep;

        /// <summary>Volume change, in percent, for each wheel notch.</summary>
        public int Step
        {
            get => step;
            set => step = Math.Max(MinStep, Math.Min(MaxStep, value));
        }

        public Trigger Trigger { get; set; } = Trigger.RightButton;

        public LanguageSetting Language { get; set; } = LanguageSetting.System;

        public static Settings Load()
        {
            var settings = new Settings();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath))
                {
                    if (key == null) return settings;

                    if (key.GetValue("Step") is int s && s >= MinStep && s <= MaxStep) settings.Step = s;

                    if (TriggerExtensions.TryParseSetting(key.GetValue("Trigger") as string, out Trigger t)) settings.Trigger = t;

                    settings.Language = ParseLanguage(key.GetValue("Language") as string);
                }
            }
            catch
            {
                // Unreadable settings: keep the defaults.
            }
            return settings;
        }

        public void Save()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                {
                    key.SetValue("Step", Step, RegistryValueKind.DWord);
                    key.SetValue("Trigger", Trigger.ToSettingValue(), RegistryValueKind.String);
                    key.SetValue("Language", LanguageToString(Language), RegistryValueKind.String);
                }
            }
            catch
            {
                // Not being able to save settings must never crash the app.
            }
        }

        public static void DeleteAll()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(RegistryPath, false); } catch { }
        }

        internal static LanguageSetting ParseLanguage(string value)
        {
            switch ((value ?? "").Trim().ToLowerInvariant())
            {
                case "en": return LanguageSetting.English;
                case "fr": return LanguageSetting.French;
                default: return LanguageSetting.System;
            }
        }

        internal static string LanguageToString(LanguageSetting language)
        {
            switch (language)
            {
                case LanguageSetting.English: return "en";
                case LanguageSetting.French: return "fr";
                default: return "auto";
            }
        }
    }
}
