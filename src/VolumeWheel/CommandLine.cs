using System;

namespace VolumeWheel
{
    /// <summary>
    /// Command-line switches.
    /// <list type="bullet">
    /// <item><c>--install</c>: install (or update) for the current user. Implied when the exe runs from anywhere else than its install folder.</item>
    /// <item><c>--uninstall</c>: remove the app, its settings, shortcut, autostart and "Installed apps" entry.</item>
    /// <item><c>--silent</c>: no message boxes (scripts, CI). Errors are reported through the exit code.</item>
    /// <item><c>--no-launch</c>: with <c>--install</c>, do not start the app afterwards.</item>
    /// <item><c>--autostart</c>: used by the logon entry; starts quietly (no welcome balloon).</item>
    /// </list>
    /// </summary>
    internal sealed class CommandLine
    {
        public bool Install { get; private set; }
        public bool Uninstall { get; private set; }
        public bool Silent { get; private set; }
        public bool NoLaunch { get; private set; }
        public bool Autostart { get; private set; }

        public static CommandLine Parse(string[] args)
        {
            var result = new CommandLine();
            foreach (string raw in args ?? new string[0])
            {
                switch (raw.Trim().TrimStart('-', '/').ToLowerInvariant())
                {
                    case "install": result.Install = true; break;
                    case "uninstall": result.Uninstall = true; break;
                    case "silent":
                    case "quiet": result.Silent = true; break;
                    case "no-launch":
                    case "nolaunch": result.NoLaunch = true; break;
                    case "autostart": result.Autostart = true; break;
                }
            }
            return result;
        }
    }

    internal static class ExitCodes
    {
        public const int Success = 0;
        public const int Error = 1;
        /// <summary>Another instance (for example an old PowerShell version) could not be closed.</summary>
        public const int InstanceStillRunning = 2;
    }
}
