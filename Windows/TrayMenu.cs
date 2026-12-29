using System;
using System.Drawing;
using System.Windows.Forms;

namespace FreeDisplay
{
    // NotifyIcon owns positioning, dismissal and keyboard navigation. Both the
    // tray and panel use the same settings and brightness targets.
    internal sealed class TrayMenu : ContextMenuStrip
    {
        readonly Bitmap logo;
        readonly Font menuFont = new Font("Segoe UI", 10);

        internal TrayMenu(Panel panel, Icon icon)
        {
            Font = menuFont;
            if (!SystemInformation.HighContrast) Renderer = new MenuRenderer();
            using (var small = new Icon(icon, ImageScalingSize)) logo = small.ToBitmap();
            Items.Add("Open FreeDisplay", logo, delegate { panel.Open(); });
            Items.Add(new ToolStripSeparator());
            Items.Add(Choices("Control display", Panel.Targets, () => panel.TargetIndex, panel.ChooseTarget));
            Items.Add(Choices("Step per press", Panel.Steps, () => panel.StepIndex, panel.ChooseStep));
            Items.Add("Refresh displays", null, delegate { panel.Refresh(false); });
            Items.Add("Settings", null, delegate { panel.OpenSettings(); });
            Items.Add(new ToolStripSeparator());
            Items.Add("Quit FreeDisplay", null, delegate { System.Windows.Application.Current.Shutdown(); });
            PadItems(Items);
        }

        static void PadItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
                if (item is ToolStripMenuItem) item.Padding = new Padding(4, 6, 6, 6);
        }

        ToolStripMenuItem Choices(string label, string[] options, Func<int> current, Action<int> choose)
        {
            var parent = new ToolStripMenuItem(label);
            parent.DropDown.Renderer = Renderer;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                parent.DropDownItems.Add(options[i], null, delegate { choose(index); });
            }
            PadItems(parent.DropDownItems);
            parent.DropDownOpening += delegate
            {
                int selected = current();
                for (int i = 0; i < options.Length; i++)
                    ((ToolStripMenuItem)parent.DropDownItems[i]).Checked = i == selected;
            };
            return parent;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                if (logo != null) logo.Dispose();
                menuFont.Dispose();
            }
        }

        sealed class MenuRenderer : ToolStripProfessionalRenderer
        {
            static readonly Color Accent = Color.FromArgb(125, 213, 247);
            static readonly Color Edge = Color.FromArgb(70, 87, 115);
            public MenuRenderer() { RoundedEdges = false; }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                e.Graphics.Clear(Color.FromArgb(22, 35, 55));
            }

            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (e.Item.Selected || e.Item.Pressed)
                    using (var brush = new SolidBrush(Color.FromArgb(44, 78, 106)))
                        e.Graphics.FillRectangle(brush, 0, 0, e.Item.Width, e.Item.Height);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (var pen = new Pen(Edge))
                    e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Color.WhiteSmoke;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Accent;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                TextRenderer.DrawText(e.Graphics, "✓", e.Item.Font, e.ImageRectangle, Accent,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using (var pen = new Pen(Edge))
                    e.Graphics.DrawLine(pen, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
            }
        }
    }
}
