using VolumeWheel.Setup;
using Xunit;

namespace VolumeWheel.Tests
{
    public class LegacyScriptsTests
    {
        [Theory]
        // Script 1.0 started by its .bat
        [InlineData(@"powershell.exe  -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -STA -File ""C:\Tools\VolumeWheel.ps1""")]
        // Script 1.1 autostart entry
        [InlineData(@"""C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"" -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -STA -File ""D:\VW\VolumeWheel-1.1.ps1"" -Autostart")]
        // Script 1.2
        [InlineData(@"powershell.exe -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -STA -File ""C:\Users\me\Desktop\VolumeWheel-1.2.ps1""")]
        public void Recognizes_the_powershell_versions(string commandLine)
        {
            Assert.True(LegacyScripts.IsLegacyScriptCommandLine(commandLine));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(@"powershell.exe -NoProfile -File ""C:\scripts\backup.ps1""")]
        [InlineData(@"powershell.exe -Command ""Get-Process VolumeWheel""")]
        [InlineData(@"powershell.exe -File ""C:\VolumeWheel\other.ps1""")]
        public void Ignores_other_powershell_processes(string commandLine)
        {
            Assert.False(LegacyScripts.IsLegacyScriptCommandLine(commandLine));
        }
    }
}
