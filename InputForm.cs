using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GaussProject
{
    public class InputForm : Form
    {
        private readonly NumericUpDown nudN = new NumericUpDown { Minimum = 1, Maximum = 15, Value = 3, Width = 60 };
        private readonly NumericUpDown nudM = new NumericUpDown { Minimum = 1, Maximum = 15, Value = 4, Width = 60 };
        private readonly ComboBox cmbMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
        private readonly DataGridView grid = new DataGridView();

        public InputForm()
        {
            Text = "Gaussian Elimination \u2014 REF / RREF";
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(980, 560);
            MinimumSize = new Size(700, 420);
            StartPosition = FormStartPosition.CenterScreen;

            cmbMode.Items.AddRange(new object[] { "RREF (Gauss-Jordan)", "REF (Gauss)" });
            cmbMode.SelectedIndex = 0;

            // ---- top bar ----
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(8, 8, 8, 8),
                WrapContents = true
            };
            top.Controls.Add(MakeLabel("Rows (n):"));
            top.Controls.Add(nudN);
            top.Controls.Add(MakeLabel("Columns (m):"));
            top.Controls.Add(nudM);
            top.Controls.Add(MakeButton("Create matrix", (s, e) => BuildGrid()));
            top.Controls.Add(MakeLabel("Mode:"));
            top.Controls.Add(cmbMode);
            top.Controls.Add(MakeButton("Solve step by step", (s, e) => SolveClicked()));
            top.Controls.Add(MakeButton("Example", (s, e) => LoadExample()));
            top.Controls.Add(MakeButton("Clear", (s, e) => ClearGrid()));

            // ---- info bar ----
            var info = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(10, 6, 10, 0),
                ForeColor = Color.DimGray,
                Text = "n = number of equations (rows), m = number of columns (unknowns, +1 if the last column is the constants). " +
                       "Numbers can be integers, decimals or fractions like 1/2. Red cells are invalid \u2014 fix them and press Solve again."
            };

            // ---- grid ----
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersWidth = 90;
            grid.RowTemplate.Height = 36;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 13f);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.BackgroundColor = Color.White;
            grid.CellEndEdit += (s, e) => ValidateCell(e.RowIndex, e.ColumnIndex);

            Controls.Add(grid);
            Controls.Add(info);
            Controls.Add(top);

            BuildGrid();
        }

        // ---------- helpers ----------
        private static Label MakeLabel(string text) =>
            new Label { Text = text, AutoSize = true, Margin = new Padding(10, 8, 2, 0) };

        private static Button MakeButton(string text, EventHandler onClick)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Height = 32,
                Margin = new Padding(10, 3, 2, 3),
                Padding = new Padding(8, 0, 8, 0)
            };
            b.Click += onClick;
            return b;
        }

        // ---------- grid ----------
        private void BuildGrid()
        {
            int n = (int)nudN.Value, m = (int)nudM.Value;

            // keep old values when the size changes
            var old = new Dictionary<(int, int), string>();
            for (int r = 0; r < grid.RowCount; r++)
                for (int c = 0; c < grid.ColumnCount; c++)
                    old[(r, c)] = Convert.ToString(grid[c, r].Value);

            grid.Columns.Clear();
            grid.Rows.Clear();

            for (int c = 0; c < m; c++)
            {
                var col = new DataGridViewTextBoxColumn { HeaderText = "Col " + (c + 1), SortMode = DataGridViewColumnSortMode.NotSortable };
                grid.Columns.Add(col);
            }
            grid.Rows.Add(n);

            for (int r = 0; r < n; r++)
            {
                grid.Rows[r].HeaderCell.Value = "Eq " + (r + 1);
                for (int c = 0; c < m; c++)
                {
                    grid[c, r].Value = old.TryGetValue((r, c), out string v) && !string.IsNullOrWhiteSpace(v) ? v : "0";
                    ValidateCell(r, c);
                }
            }
        }

        private bool ValidateCell(int r, int c)
        {
            if (r < 0 || c < 0 || r >= grid.RowCount || c >= grid.ColumnCount) return true;
            var cell = grid[c, r];
            bool ok = Fraction.TryParse(Convert.ToString(cell.Value), out _);
            cell.Style.BackColor = ok ? Color.Empty : Color.MistyRose;
            cell.ErrorText = ok ? "" : "Enter a number like 3, -2, 1/2 or 0.5";
            return ok;
        }

        private void ClearGrid()
        {
            for (int r = 0; r < grid.RowCount; r++)
                for (int c = 0; c < grid.ColumnCount; c++)
                {
                    grid[c, r].Value = "0";
                    ValidateCell(r, c);
                }
        }

        private void LoadExample()
        {
            nudN.Value = 3;
            nudM.Value = 4;
            BuildGrid();
            string[,] ex =
            {
                { "2", "1", "-1", "8" },
                { "-3", "-1", "2", "-11" },
                { "-2", "1", "2", "-3" }
            };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    grid[c, r].Value = ex[r, c];
                    ValidateCell(r, c);
                }
        }

        // ---------- solve ----------
        private void SolveClicked()
        {
            grid.EndEdit();

            int n = grid.RowCount, m = grid.ColumnCount;
            if (n == 0 || m == 0)
            {
                MessageBox.Show("Create the matrix first.", "No matrix", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var mat = new Fraction[n, m];
            DataGridViewCell firstBad = null;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < m; c++)
                {
                    if (!ValidateCell(r, c))
                    {
                        if (firstBad == null) firstBad = grid[c, r];
                        continue;
                    }
                    Fraction.TryParse(Convert.ToString(grid[c, r].Value), out mat[r, c]);
                }
            }

            if (firstBad != null)
            {
                grid.CurrentCell = firstBad;
                grid.BeginEdit(true);
                MessageBox.Show(
                    $"Equation {firstBad.RowIndex + 1}, column {firstBad.ColumnIndex + 1} has an invalid value.\n" +
                    "Fix the red cell(s), then press Solve again.",
                    "Invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool reduced = cmbMode.SelectedIndex == 0;
            List<Step> steps;
            try
            {
                steps = GaussEngine.Solve(mat, reduced);
            }
            catch (OverflowException)
            {
                MessageBox.Show("The numbers became too large during the calculation. Try smaller values.",
                    "Overflow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var f = new StepsForm(steps, reduced ? "RREF" : "REF"))
                f.ShowDialog(this);
        }
    }
}
