using System.Drawing;
using VolumeWheel.Tray;
using Xunit;

namespace VolumeWheel.Tests
{
    public class TrayIconRendererTests
    {
        [Theory]
        [InlineData(16)]
        [InlineData(24)]
        [InlineData(32)]
        public void Renders_a_square_icon_of_the_requested_size(int size)
        {
            using (var renderer = new TrayIconRenderer(size))
            using (Bitmap bitmap = renderer.RenderBitmap(42, false))
            {
                Assert.Equal(size, bitmap.Width);
                Assert.Equal(size, bitmap.Height);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        [InlineData(42)]
        [InlineData(100)]
        [InlineData(-1)]
        public void Draws_gold_text_on_black(int percent)
        {
            using (var renderer = new TrayIconRenderer(32))
            using (Bitmap bitmap = renderer.RenderBitmap(percent, false))
            {
                Assert.Equal(TrayIconRenderer.Background.ToArgb(), bitmap.GetPixel(0, 0).ToArgb());
                Assert.True(CountPixels(bitmap, TrayIconRenderer.Gold) > 10, "no gold text");
            }
        }

        [Fact]
        public void Draws_grey_text_when_muted()
        {
            using (var renderer = new TrayIconRenderer(32))
            using (Bitmap bitmap = renderer.RenderBitmap(42, true))
            {
                Assert.Equal(0, CountPixels(bitmap, TrayIconRenderer.Gold));
                Assert.True(CountPixels(bitmap, TrayIconRenderer.MutedGrey) > 10, "no grey text");
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Draws_dimmed_text_and_a_red_bar_when_paused(bool muted)
        {
            using (var renderer = new TrayIconRenderer(32))
            using (Bitmap bitmap = renderer.RenderBitmap(42, muted, paused: true))
            {
                Assert.Equal(0, CountPixels(bitmap, TrayIconRenderer.Gold));
                Assert.Equal(0, CountPixels(bitmap, TrayIconRenderer.MutedGrey));
                Assert.True(CountPixels(bitmap, TrayIconRenderer.TextColor(muted, true)) > 10, "no dimmed text");
                Assert.Equal(TrayIconRenderer.PausedBar.ToArgb(), bitmap.GetPixel(0, 31).ToArgb());
                Assert.Equal(TrayIconRenderer.Background.ToArgb(), bitmap.GetPixel(0, 0).ToArgb());
            }
        }

        static int CountPixels(Bitmap bitmap, Color color)
        {
            int count = 0;
            for (int x = 0; x < bitmap.Width; x++)
            for (int y = 0; y < bitmap.Height; y++)
                if (bitmap.GetPixel(x, y).ToArgb() == color.ToArgb()) count++;
            return count;
        }
    }
}
