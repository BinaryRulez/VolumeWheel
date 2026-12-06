using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using VolumeWheel.Native;

namespace VolumeWheel.Tray
{
    /// <summary>Draws the tray icon: the volume percentage in gold on black (grey when muted).</summary>
    internal sealed class TrayIconRenderer : IDisposable
    {
        public static readonly Color Background = Color.Black;
        public static readonly Color Gold = Color.FromArgb(255, 215, 0);
        public static readonly Color MutedGrey = Color.FromArgb(110, 110, 110);

        readonly int size;
        readonly FontFamily fontFamily;
        IntPtr currentHandle = IntPtr.Zero;
        Icon currentIcon;

        public TrayIconRenderer() : this(SystemInformation.SmallIconSize.Width)
        {
        }

        public TrayIconRenderer(int size)
        {
            this.size = Math.Max(16, size);
            try { fontFamily = new FontFamily("Segoe UI"); }
            catch (ArgumentException) { fontFamily = FontFamily.GenericSansSerif; }
        }

        public int Size => size;

        /// <param name="percent">Volume in percent, or a negative value when there is no audio device ("?").</param>
        public Bitmap RenderBitmap(int percent, bool muted)
        {
            var bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (var path = new GraphicsPath())
            using (var brush = new SolidBrush(muted ? MutedGrey : Gold))
            {
                g.Clear(Background);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                string text = percent < 0 ? "?" : percent.ToString();
                path.AddString(text, fontFamily, (int)FontStyle.Bold, 100, new PointF(0, 0), StringFormat.GenericTypographic);

                // Scale the glyphs to fill the icon: limited by the width for "100", by the height for "7".
                RectangleF bounds = path.GetBounds();
                if (bounds.Width > 0 && bounds.Height > 0)
                {
                    float scale = Math.Min(size / bounds.Width, size * 0.75f / bounds.Height);
                    using (var matrix = new Matrix())
                    {
                        matrix.Translate(size / 2f, size / 2f);
                        matrix.Scale(scale, scale);
                        matrix.Translate(-(bounds.X + bounds.Width / 2f), -(bounds.Y + bounds.Height / 2f));
                        path.Transform(matrix);
                    }
                }
                g.FillPath(brush, path);
            }
            return bitmap;
        }

        /// <summary>Renders the icon and assigns it to <paramref name="notifyIcon"/>, freeing the previous one.</summary>
        public void Apply(NotifyIcon notifyIcon, int percent, bool muted)
        {
            IntPtr handle;
            using (Bitmap bitmap = RenderBitmap(percent, muted))
                handle = bitmap.GetHicon();

            Icon icon = Icon.FromHandle(handle);
            notifyIcon.Icon = icon;
            ReleaseCurrent();
            currentHandle = handle;
            currentIcon = icon;
        }

        void ReleaseCurrent()
        {
            currentIcon?.Dispose();
            currentIcon = null;
            if (currentHandle != IntPtr.Zero)
            {
                NativeMethods.DestroyIcon(currentHandle);
                currentHandle = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            ReleaseCurrent();
            fontFamily.Dispose();
        }
    }
}
