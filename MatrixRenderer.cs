using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GaussProject
{
    /// <summary>Draws a matrix step with highlights. Used for both the screen and the PDF.</summary>
    public static class MatrixRenderer
    {
        public static readonly Color PivotRowColor = Color.FromArgb(150, 255, 225, 90);
        public static readonly Color AffectedRowColor = Color.FromArgb(140, 255, 170, 120);
        public static readonly Color PivotColColor = Color.FromArgb(80, 100, 160, 255);

        public static SizeF Draw(Graphics g, Step s, float x, float y, Font font, bool measureOnly = false)
        {
            int rows = s.Matrix.GetLength(0), cols = s.Matrix.GetLength(1);
            var text = new string[rows, cols];
            float cellW = 0;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    text[r, c] = s.Matrix[r, c].ToString();
                    cellW = Math.Max(cellW, g.MeasureString(text[r, c], font).Width);
                }
            }

            float cellH = font.GetHeight(g) + font.Size * 0.9f;
            cellW = Math.Max(cellW + font.Size * 2.4f, cellH * 1.6f);
            float bracket = font.Size * 1.2f;
            float w = cols * cellW, h = rows * cellH;
            float arrowSpace = cellH * 2.2f;

            var size = new SizeF(w + 2 * bracket, h + arrowSpace);
            if (measureOnly) return size;

            float left = x + bracket;

            // pivot column highlight
            if (s.PivotCol >= 0)
            {
                using (var b = new SolidBrush(PivotColColor))
                    g.FillRectangle(b, left + s.PivotCol * cellW, y, cellW, h);
            }

            // row highlights
            for (int r = 0; r < rows; r++)
            {
                Color? color = null;
                if (r == s.PivotRow) color = PivotRowColor;
                else if (s.AffectedRows.Contains(r)) color = AffectedRowColor;
                if (color == null) continue;

                using (var b = new SolidBrush(color.Value))
                    g.FillRectangle(b, left, y + r * cellH, w, cellH);
            }

            // pivot cell outline
            if (s.PivotRow >= 0 && s.PivotCol >= 0)
            {
                using (var pen = new Pen(Color.Firebrick, 2f))
                    g.DrawRectangle(pen, left + s.PivotCol * cellW, y + s.PivotRow * cellH, cellW, cellH);
            }

            // numbers
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                        g.DrawString(text[r, c], font, Brushes.Black,
                            new RectangleF(left + c * cellW, y + r * cellH, cellW, cellH), sf);
            }

            // brackets [ ]
            using (var pen = new Pen(Color.Black, 2f))
            {
                float bx = x + bracket * 0.5f;
                float rx = left + w + bracket * 0.5f;
                float t = bracket * 0.4f;
                g.DrawLines(pen, new[] { new PointF(bx + t, y), new PointF(bx, y), new PointF(bx, y + h), new PointF(bx + t, y + h) });
                g.DrawLines(pen, new[] { new PointF(rx - t, y), new PointF(rx, y), new PointF(rx, y + h), new PointF(rx - t, y + h) });
            }

            // arrow under the pivot column
            if (s.PivotCol >= 0)
            {
                float cx = left + s.PivotCol * cellW + cellW / 2;
                float top = y + h + 4;
                float bottom = y + h + cellH * 1.1f;
                using (var pen = new Pen(Color.Firebrick, 2.5f))
                {
                    pen.CustomEndCap = new AdjustableArrowCap(4, 5);
                    g.DrawLine(pen, cx, bottom, cx, top);
                }
                using (var small = new Font(font.FontFamily, Math.Max(8f, font.Size * 0.55f), FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
                    g.DrawString("pivot", small, Brushes.Firebrick, cx, bottom + 2, sf);
            }

            return size;
        }
    }

    /// <summary>Scrollable, double-buffered panel that paints the current step.</summary>
    public class MatrixPanel : Panel
    {
        private Step _current;
        private readonly Font _font = new Font("Segoe UI", 18f);

        public MatrixPanel()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = Color.White;
            ResizeRedraw = true;
        }

        public void SetStep(Step step)
        {
            _current = step;
            using (var g = CreateGraphics())
            {
                var size = MatrixRenderer.Draw(g, step, 0, 0, _font, true);
                AutoScrollMinSize = new Size((int)size.Width + 40, (int)size.Height + 40);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_current == null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var size = MatrixRenderer.Draw(g, _current, 0, 0, _font, true);
            float x = Math.Max(20, (ClientSize.Width - size.Width) / 2) + AutoScrollPosition.X;
            float y = Math.Max(20, (ClientSize.Height - size.Height) / 2) + AutoScrollPosition.Y;
            MatrixRenderer.Draw(g, _current, x, y, _font);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _font.Dispose();
            base.Dispose(disposing);
        }
    }
}
