using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TwitchBorderless
{
    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        private static readonly Color Background = Color.FromArgb(24, 24, 27);
        private static readonly Color Hover = Color.FromArgb(48, 44, 60);
        private static readonly Color Border = Color.FromArgb(58, 58, 66);

        public override Color ToolStripDropDownBackground { get { return Background; } }
        public override Color ImageMarginGradientBegin { get { return Background; } }
        public override Color ImageMarginGradientMiddle { get { return Background; } }
        public override Color ImageMarginGradientEnd { get { return Background; } }
        public override Color MenuBorder { get { return Border; } }
        public override Color MenuItemBorder { get { return Hover; } }
        public override Color MenuItemSelected { get { return Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
        public override Color MenuItemPressedGradientBegin { get { return Hover; } }
        public override Color MenuItemPressedGradientEnd { get { return Hover; } }
        public override Color SeparatorDark { get { return Color.FromArgb(46, 46, 53); } }
        public override Color SeparatorLight { get { return Color.FromArgb(46, 46, 53); } }
        public override Color CheckBackground { get { return Background; } }
        public override Color CheckPressedBackground { get { return Background; } }
        public override Color CheckSelectedBackground { get { return Hover; } }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Color.FromArgb(239, 239, 241) : Color.FromArgb(132, 132, 142);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(Color.FromArgb(191, 148, 255), 2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                float x = r.X + r.Width * 0.10f;
                float y = r.Y + r.Height * 0.52f;
                float w = r.Width * 0.80f;
                float h = r.Height * 0.74f;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(x, y),
                    new PointF(x + w * 0.34f, y + h * 0.34f),
                    new PointF(x + w, y - h * 0.36f)
                });
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Rectangle r = new Rectangle(8, e.Item.Height / 2, e.Item.Width - 16, 1);
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(48, 48, 56)))
            {
                e.Graphics.FillRectangle(brush, r);
            }
        }
    }
}
