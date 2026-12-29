using System;
using System.Drawing;
using System.Windows.Forms;

namespace FreeDisplay
{
    // NotifyIcon owns positioning, dismissal and keyboard navigation. Both the
    // tray and panel use the same settings and brightness targets.
    internal sealed class TrayMenu : ContextMenuStrip
    {
        readonly Panel panel;
        readonly NotifyIcon tray;
        Bitmap logo;
        Icon current;
        readonly Font menuFont = new Font("Segoe UI", 10);

        internal TrayMenu(Panel panel, NotifyIcon tray)
        {
            this.panel = panel;
            this.tray = tray;
            Font = menuFont;
            if (!SystemInformation.HighContrast) Renderer = new MenuRenderer();
            Items.Add("Open FreeDisplay", null, delegate { panel.Open(); });
            UpdateIcon();
            panel.TrayIconChanged += UpdateIcon;
            Items.Add(new ToolStripSeparator());
            Items.Add(Choices("Control display", Panel.Targets, () => panel.TargetIndex, panel.ChooseTarget));
            Items.Add(Choices("Step per press", Panel.Steps, () => panel.StepIndex, panel.ChooseStep));
            Items.Add("Refresh displays", null, delegate { panel.Refresh(false); });
            Items.Add("Settings", null, delegate { panel.OpenSettings(); });
            Items.Add(new ToolStripSeparator());
            Items.Add("Quit FreeDisplay", null, delegate { System.Windows.Application.Current.Shutdown(); });
            PadItems(Items);
        }

        void UpdateIcon()
        {
            var oldIcon = current;
            var oldLogo = logo;
            current = TrayArtwork.CreateIcon(panel.IconStyle, SystemInformation.SmallIconSize.Width);
            logo = TrayArtwork.Render(panel.IconStyle, ImageScalingSize.Width);
            tray.Icon = current;
            Items[0].Image = logo;
            if (oldIcon != null) oldIcon.Dispose();
            if (oldLogo != null) oldLogo.Dispose();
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
                panel.TrayIconChanged -= UpdateIcon;
                if (current != null) { tray.Icon = null; current.Dispose(); }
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
                // WinForms computes the text bounds for its default menu padding.
                // Preserve the label column but center against the whole padded row.
                var column = e.TextRectangle;
                e.TextRectangle = new Rectangle(column.X, 0, column.Width, e.Item.Height);
                e.TextFormat = (e.TextFormat & ~TextFormatFlags.Bottom) |
                    TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Accent;
                e.ArrowRectangle = CenterInRow(e.ArrowRectangle, e.Item.Height);
                base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                var box = CenterInRow(e.ImageRectangle, e.Item.Height);
                TextRenderer.DrawText(e.Graphics, "✓", e.Item.Font, box, Accent,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            }

            static Rectangle CenterInRow(Rectangle bounds, int height)
            {
                bounds.Y = (height - bounds.Height) / 2;
                return bounds;
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using (var pen = new Pen(Edge))
                    e.Graphics.DrawLine(pen, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
            }
        }
    }
}
