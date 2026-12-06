using Xunit;

namespace VolumeWheel.Tests
{
    public class CommandLineTests
    {
        [Fact]
        public void No_arguments_means_nothing_special()
        {
            CommandLine c = CommandLine.Parse(new string[0]);
            Assert.False(c.Install || c.Uninstall || c.Silent || c.NoLaunch || c.Autostart);
        }

        [Fact]
        public void Parses_all_switches_in_any_style()
        {
            CommandLine c = CommandLine.Parse(new[] { "--install", "/SILENT", "-no-launch", "--autostart", "--uninstall" });
            Assert.True(c.Install);
            Assert.True(c.Silent);
            Assert.True(c.NoLaunch);
            Assert.True(c.Autostart);
            Assert.True(c.Uninstall);
        }

        [Fact]
        public void Ignores_unknown_switches()
        {
            CommandLine c = CommandLine.Parse(new[] { "--whatever", "file.txt" });
            Assert.False(c.Install || c.Uninstall);
        }
    }
}
