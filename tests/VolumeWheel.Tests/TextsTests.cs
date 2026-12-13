using System.Globalization;
using System.Linq;
using System.Reflection;
using Xunit;

namespace VolumeWheel.Tests
{
    public class TextsTests
    {
        static readonly PropertyInfo[] StringProperties = typeof(Texts)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string))
            .ToArray();

        [Fact]
        public void Every_string_is_translated_in_every_language()
        {
            Assert.NotEmpty(StringProperties);
            foreach (Texts texts in new[] { Texts.English, Texts.French })
            foreach (PropertyInfo property in StringProperties)
                Assert.False(string.IsNullOrWhiteSpace((string)property.GetValue(texts)), property.Name + " is empty");
        }

        [Fact]
        public void Both_languages_use_the_same_format_placeholders()
        {
            foreach (PropertyInfo property in StringProperties)
            {
                string en = (string)property.GetValue(Texts.English);
                string fr = (string)property.GetValue(Texts.French);
                foreach (string placeholder in new[] { "{0}", "{1}" })
                    Assert.True(en.Contains(placeholder) == fr.Contains(placeholder), property.Name + " placeholders differ");
            }
        }

        [Fact]
        public void System_language_selects_french_for_french_cultures_and_english_otherwise()
        {
            Assert.Same(Texts.French, Texts.For(LanguageSetting.System, new CultureInfo("fr-FR")));
            Assert.Same(Texts.French, Texts.For(LanguageSetting.System, new CultureInfo("fr-CA")));
            Assert.Same(Texts.English, Texts.For(LanguageSetting.System, new CultureInfo("en-US")));
            Assert.Same(Texts.English, Texts.For(LanguageSetting.System, new CultureInfo("de-DE")));
        }

        [Fact]
        public void Explicit_language_overrides_the_system_language()
        {
            Assert.Same(Texts.English, Texts.For(LanguageSetting.English, new CultureInfo("fr-FR")));
            Assert.Same(Texts.French, Texts.For(LanguageSetting.French, new CultureInfo("en-US")));
        }

        [Fact]
        public void Tooltip_fits_the_notify_icon_limit_in_the_worst_case()
        {
            foreach (Texts t in new[] { Texts.English, Texts.French })
            foreach (Trigger trigger in TriggerExtensions.All)
            {
                string tooltip = string.Format(t.TooltipVolume, string.Format(t.Percent, 100) + " (" + t.Muted + ")") + "\n" +
                                 string.Format(t.TooltipUsage, trigger.Label(t), 10);
                Assert.True(tooltip.Length <= 63, "Tooltip too long: " + tooltip);
            }
        }

        [Fact]
        public void Paused_tooltip_fits_the_notify_icon_limit()
        {
            foreach (Texts t in new[] { Texts.English, Texts.French })
            {
                string tooltip = string.Format(t.TooltipVolume, string.Format(t.Percent, 100) + " (" + t.Muted + ")") + "\n" + t.TooltipPaused;
                Assert.True(tooltip.Length <= 63, "Tooltip too long: " + tooltip);
            }
        }
    }
}
