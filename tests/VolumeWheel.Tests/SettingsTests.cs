using System;
using Xunit;

namespace VolumeWheel.Tests
{
    public class SettingsTests
    {
        [Theory]
        [InlineData("Right", "RightButton")]
        [InlineData("Left", "LeftButton")]
        [InlineData("Middle", "MiddleButton")]
        [InlineData("Alt", "Alt")]
        [InlineData("Shift", "Shift")]
        [InlineData("shift", "Shift")]
        public void Trigger_values_stored_by_the_powershell_versions_are_still_understood(string stored, string expectedName)
        {
            var expected = (Trigger)Enum.Parse(typeof(Trigger), expectedName);
            Assert.True(TriggerExtensions.TryParseSetting(stored, out Trigger actual));
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Every_trigger_round_trips_through_its_setting_value()
        {
            foreach (Trigger trigger in TriggerExtensions.All)
            {
                Assert.True(TriggerExtensions.TryParseSetting(trigger.ToSettingValue(), out Trigger parsed));
                Assert.Equal(trigger, parsed);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Ctrl")]
        public void Unknown_trigger_values_are_rejected(string stored)
        {
            Assert.False(TriggerExtensions.TryParseSetting(stored, out _));
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        [InlineData(2, 2)]
        [InlineData(10, 10)]
        [InlineData(42, 10)]
        public void Step_is_kept_between_1_and_10(int requested, int expected)
        {
            Assert.Equal(expected, new Settings { Step = requested }.Step);
        }

        [Fact]
        public void Defaults_match_the_original_script()
        {
            var settings = new Settings();
            Assert.Equal(2, settings.Step);
            Assert.Equal(Trigger.RightButton, settings.Trigger);
            Assert.Equal(LanguageSetting.System, settings.Language);
        }

        [Theory]
        [InlineData("System")]
        [InlineData("English")]
        [InlineData("French")]
        public void Language_round_trips_through_its_setting_value(string languageName)
        {
            var language = (LanguageSetting)Enum.Parse(typeof(LanguageSetting), languageName);
            Assert.Equal(language, Settings.ParseLanguage(Settings.LanguageToString(language)));
        }
    }
}
