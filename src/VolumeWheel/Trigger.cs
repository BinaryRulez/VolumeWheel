using System;

namespace VolumeWheel
{
    /// <summary>What must be held down for the mouse wheel to change the volume.</summary>
    internal enum Trigger
    {
        RightButton,
        LeftButton,
        MiddleButton,
        Alt,
        Shift,
    }

    internal static class TriggerExtensions
    {
        public static readonly Trigger[] All =
        {
            Trigger.RightButton, Trigger.LeftButton, Trigger.MiddleButton, Trigger.Alt, Trigger.Shift,
        };

        public static bool IsMouseButton(this Trigger trigger) =>
            trigger == Trigger.RightButton || trigger == Trigger.LeftButton || trigger == Trigger.MiddleButton;

        /// <summary>Value stored in the registry (same values as the PowerShell versions).</summary>
        public static string ToSettingValue(this Trigger trigger)
        {
            switch (trigger)
            {
                case Trigger.LeftButton: return "Left";
                case Trigger.MiddleButton: return "Middle";
                case Trigger.Alt: return "Alt";
                case Trigger.Shift: return "Shift";
                default: return "Right";
            }
        }

        public static bool TryParseSetting(string value, out Trigger trigger)
        {
            foreach (Trigger t in All)
            {
                if (string.Equals(t.ToSettingValue(), value, StringComparison.OrdinalIgnoreCase))
                {
                    trigger = t;
                    return true;
                }
            }
            trigger = Trigger.RightButton;
            return false;
        }

        public static string Label(this Trigger trigger, Texts texts)
        {
            switch (trigger)
            {
                case Trigger.LeftButton: return texts.TriggerLeftButton;
                case Trigger.MiddleButton: return texts.TriggerMiddleButton;
                case Trigger.Alt: return texts.TriggerAlt;
                case Trigger.Shift: return texts.TriggerShift;
                default: return texts.TriggerRightButton;
            }
        }
    }
}
