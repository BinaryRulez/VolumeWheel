using System;
using System.Diagnostics;
using System.Management;
using System.Text.RegularExpressions;

namespace VolumeWheel.Setup
{
    /// <summary>
    /// Finds and stops the PowerShell versions of VolumeWheel (VolumeWheel.ps1, VolumeWheel-1.1.ps1…),
    /// which hold the same single-instance mutex but do not listen to the exit event.
    /// </summary>
    internal static class LegacyScripts
    {
        static readonly Regex ScriptPattern = new Regex(@"VolumeWheel[^\\/""]*\.ps1", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static bool IsLegacyScriptCommandLine(string commandLine) =>
            !string.IsNullOrEmpty(commandLine) && ScriptPattern.IsMatch(commandLine);

        /// <summary>Stops every PowerShell process of the current user running a VolumeWheel script. Returns how many were stopped.</summary>
        public static int StopAll()
        {
            int stopped = 0;
            try
            {
                const string query = "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'powershell.exe' OR Name = 'pwsh.exe'";
                using (var searcher = new ManagementObjectSearcher(query))
                using (ManagementObjectCollection processes = searcher.Get())
                {
                    foreach (ManagementBaseObject process in processes)
                    {
                        using (process)
                        {
                            // CommandLine is null for other users' processes: only ours can match.
                            if (!IsLegacyScriptCommandLine(process["CommandLine"] as string)) continue;
                            try
                            {
                                using (Process running = Process.GetProcessById(Convert.ToInt32(process["ProcessId"])))
                                {
                                    running.Kill();
                                    running.WaitForExit(5000);
                                    stopped++;
                                }
                            }
                            catch
                            {
                                // Already gone, or not ours.
                            }
                        }
                    }
                }
            }
            catch
            {
                // WMI unavailable: the caller reports that an instance is still running.
            }
            return stopped;
        }
    }
}
