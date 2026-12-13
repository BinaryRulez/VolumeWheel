using System.Windows.Forms;
using VolumeWheel.Tray;
using Xunit;

namespace VolumeWheel.Tests
{
    public class TrayMenuTests
    {
        [Fact]
        public void Clearing_the_menu_disposes_every_item_without_throwing()
        {
            using (var menu = new ContextMenuStrip())
            {
                var title = new ToolStripMenuItem("VolumeWheel") { Enabled = false };
                var pause = new ToolStripMenuItem("Pause") { Checked = true };
                var sub = new ToolStripMenuItem("Step");
                sub.DropDownItems.Add(new ToolStripMenuItem("1"));
                menu.Items.Add(title);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(pause);
                menu.Items.Add(sub);

                int disposed = 0;
                foreach (ToolStripItem item in menu.Items) item.Disposed += (sender, e) => disposed++;

                TrayApplicationContext.ClearItems(menu.Items);

                Assert.Empty(menu.Items);
                Assert.Equal(4, disposed);

                // Rebuilding and clearing again (as each menu click does) keeps working.
                menu.Items.Add(new ToolStripMenuItem("Again"));
                TrayApplicationContext.ClearItems(menu.Items);
                Assert.Empty(menu.Items);
            }
        }
    }
}
