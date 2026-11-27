using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace GaussProject
{
    public class StepsForm : Form
    {
        private readonly List<Step> steps;
        private readonly string modeName;
        private int idx;

        private readonly Label lblDesc = new Label();
        private readonly Label lblCounter = new Label();
        private readonly MatrixPanel panel = new MatrixPanel { Dock = DockStyle.Fill };
        private readonly Button btnFirst, btnPrev, btnNext, btnLast;

        // PDF printing state
        private int printIdx;
        private bool firstPage;

        public StepsForm(List<Step> steps, string modeName)
        {
            this.steps = steps;
            this.modeName = modeName;

            Text = "Steps \u2014 " + modeName;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(980, 600);
            MinimumSize = new Size(640, 420);
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;

            // ---- top: description + counter + legend ----
            var top = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.FromArgb(245, 247, 250) };

            lblDesc.Dock = DockStyle.Fill;
            lblDesc.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblDesc.Padding = new Padding(14, 12, 0, 0);

            lblCounter.Dock = DockStyle.Right;
            lblCounter.Width = 170;
            lblCounter.TextAlign = ContentAlignment.TopRight;
            lblCounter.Padding = new Padding(0, 14, 14, 0);
            lblCounter.Font = new Font("Segoe UI", 11f);

            var legend = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(10, 4, 0, 0) };
            legend.Controls.Add(Legend("Pivot row", Color.FromArgb(255, 238, 150)));
            legend.Controls.Add(Legend("Affected row", Color.FromArgb(255, 212, 182)));
            legend.Controls.Add(Legend("Pivot column", Color.FromArgb(205, 224, 252)));

            top.Controls.Add(lblDesc);
            top.Controls.Add(lblCounter);
            top.Controls.Add(legend);

            // ---- bottom: buttons ----
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(10, 10, 0, 0) };
            btnFirst = Btn("|<  First", (s, e) => Go(0));
            btnPrev = Btn("<  Previous", (s, e) => Go(idx - 1));
            btnNext = Btn("Next  >", (s, e) => Go(idx + 1));
            btnLast = Btn("Last  >|", (s, e) => Go(steps.Count - 1));
            var btnPdf = Btn("Export PDF", (s, e) => ExportPdf());
            var btnClose = Btn("Back", (s, e) => Close());
            bar.Controls.AddRange(new Control[] { btnFirst, btnPrev, btnNext, btnLast, btnPdf, btnClose });

            Controls.Add(panel);
            Controls.Add(bar);
            Controls.Add(top);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Right) Go(idx + 1);
                else if (e.KeyCode == Keys.Left) Go(idx - 1);
            };

            Shown += (s, e) => Go(0);
        }

        private static Label Legend(string text, Color c) =>
            new Label { Text = text, BackColor = c, AutoSize = true, Padding = new Padding(8, 3, 8, 3), Margin = new Padding(0, 0, 12, 0) };

        private static Button Btn(string text, EventHandler onClick)
        {
            var b = new Button { Text = text, Width = 120, Height = 38, Margin = new Padding(0, 0, 10, 0) };
            b.Click += onClick;
            return b;
        }

        private void Go(int i)
        {
            if (i < 0 || i >= steps.Count) return;
            idx = i;
            lblDesc.Text = steps[idx].Description;
            lblCounter.Text = idx == 0 ? "Start" : $"Step {idx} / {steps.Count - 1}";
            panel.SetStep(steps[idx]);

            btnFirst.Enabled = btnPrev.Enabled = idx > 0;
            btnNext.Enabled = btnLast.Enabled = idx < steps.Count - 1;
        }

        // ---------- PDF export (uses Windows' built-in "Microsoft Print to PDF") ----------
        private void ExportPdf()
        {
            using (var dlg = new SaveFileDialog { Filter = "PDF file|*.pdf", FileName = "gauss-steps.pdf" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                var doc = new PrintDocument();
                doc.PrinterSettings.PrinterName = "Microsoft Print to PDF";
                if (!doc.PrinterSettings.IsValid)
                {
                    MessageBox.Show("The 'Microsoft Print to PDF' printer was not found on this PC.\n" +
                                    "Enable it from Windows Features, or install any PDF printer.",
                        "PDF export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                doc.PrinterSettings.PrintToFile = true;
                doc.PrinterSettings.PrintFileName = dlg.FileName;
                doc.PrintController = new StandardPrintController();
                doc.PrintPage += OnPrintPage;

                printIdx = 0;
                firstPage = true;

                try
                {
                    doc.Print();
                    MessageBox.Show("PDF saved:\n" + dlg.FileName, "PDF export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not create the PDF:\n" + ex.Message, "PDF export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnPrintPage(object sender, PrintPageEventArgs e)
        {
            var g = e.Graphics;
            float left = e.MarginBounds.Left;
            float y = e.MarginBounds.Top;

            using (var titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (var descFont = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var matFont = new Font("Segoe UI", 13f))
            {
                if (firstPage)
                {
                    g.DrawString("Gaussian Elimination \u2014 " + modeName, titleFont, Brushes.Black, left, y);
                    y += titleFont.GetHeight(g) + 20;
                    firstPage = false;
                }

                while (printIdx < steps.Count)
                {
                    Step st = steps[printIdx];
                    SizeF size = MatrixRenderer.Draw(g, st, 0, 0, matFont, true);
                    float need = descFont.GetHeight(g) + 10 + size.Height + 20;

                    // not enough room -> next page (unless this is the first item on the page)
                    if (y + need > e.MarginBounds.Bottom && y > e.MarginBounds.Top + 1)
                    {
                        e.HasMorePages = true;
                        return;
                    }

                    string header = printIdx == 0 ? st.Description : $"Step {printIdx}: {st.Description}";
                    g.DrawString(header, descFont, Brushes.Black, left, y);
                    y += descFont.GetHeight(g) + 10;
                    MatrixRenderer.Draw(g, st, left, y, matFont);
                    y += size.Height + 20;
                    printIdx++;
                }
            }
            e.HasMorePages = false;
        }
    }
}
