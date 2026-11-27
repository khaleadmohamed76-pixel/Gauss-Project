using System;
using System.Collections.Generic;

namespace GaussProject
{
    /// <summary>Exact fraction (avoids floating point errors).</summary>
    public readonly struct Fraction
    {
        public long Num { get; }
        public long Den { get; }

        public Fraction(long num, long den = 1)
        {
            if (den == 0) throw new DivideByZeroException();
            if (den < 0) { num = -num; den = -den; }
            long g = Gcd(Math.Abs(num), den);
            if (g > 1) { num /= g; den /= g; }
            Num = num;
            Den = den;
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0) { long t = a % b; a = b; b = t; }
            return a == 0 ? 1 : a;
        }

        public bool IsZero => Num == 0;
        public bool IsOne => Num == 1 && Den == 1;

        public static Fraction operator +(Fraction a, Fraction b) => new Fraction(a.Num * b.Den + b.Num * a.Den, a.Den * b.Den);
        public static Fraction operator -(Fraction a, Fraction b) => new Fraction(a.Num * b.Den - b.Num * a.Den, a.Den * b.Den);
        public static Fraction operator *(Fraction a, Fraction b) => new Fraction(a.Num * b.Num, a.Den * b.Den);
        public static Fraction operator /(Fraction a, Fraction b) => new Fraction(a.Num * b.Den, a.Den * b.Num);

        /// <summary>Accepts: 3, -2, 1/2, -3/4, 0.5, 2,5</summary>
        public static bool TryParse(string s, out Fraction result)
        {
            result = new Fraction(0);
            s = (s ?? "").Trim().Replace(',', '.');
            if (s.Length == 0) return false;

            try
            {
                if (s.Contains('/'))
                {
                    var p = s.Split('/');
                    if (p.Length == 2 && long.TryParse(p[0].Trim(), out long n) && long.TryParse(p[1].Trim(), out long d) && d != 0)
                    {
                        result = new Fraction(n, d);
                        return true;
                    }
                    return false;
                }

                if (decimal.TryParse(s, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out decimal dec))
                {
                    long den = 1;
                    while (dec != Math.Truncate(dec) && den < 1_000_000_000L)
                    {
                        dec *= 10;
                        den *= 10;
                    }
                    result = new Fraction((long)dec, den);
                    return true;
                }
            }
            catch (OverflowException) { }
            return false;
        }

        public override string ToString() => Den == 1 ? Num.ToString() : Num + "/" + Den;
    }

    /// <summary>One step shown on screen.</summary>
    public class Step
    {
        public string Description { get; set; } = "";
        public Fraction[,] Matrix { get; set; } = new Fraction[0, 0];
        public int PivotRow { get; set; } = -1;   // highlighted row
        public int PivotCol { get; set; } = -1;   // highlighted column + arrow under it
        public List<int> AffectedRows { get; set; } = new List<int>();
    }

    public static class GaussEngine
    {
        /// <param name="reduced">true = RREF (Gauss-Jordan), false = REF (Gauss)</param>
        public static List<Step> Solve(Fraction[,] input, bool reduced)
        {
            int rows = input.GetLength(0), cols = input.GetLength(1);
            var a = (Fraction[,])input.Clone();
            var steps = new List<Step>();
            Add(steps, a, "Original matrix");

            int row = 0;
            for (int col = 0; col < cols && row < rows; col++)
            {
                // 1) find a non-zero pivot in this column
                int p = -1;
                for (int r = row; r < rows; r++)
                {
                    if (!a[r, col].IsZero) { p = r; break; }
                }
                if (p == -1) continue; // no pivot in this column

                // 2) swap rows if needed
                if (p != row)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        Fraction tmp = a[row, c];
                        a[row, c] = a[p, c];
                        a[p, c] = tmp;
                    }
                    Add(steps, a, $"R{row + 1} \u2194 R{p + 1}   (bring a non-zero pivot to row {row + 1})", row, col, row, p);
                }

                // 3) make the pivot equal 1
                Fraction pv = a[row, col];
                if (!pv.IsOne)
                {
                    for (int c = 0; c < cols; c++) a[row, c] = a[row, c] / pv;
                    Add(steps, a, $"R{row + 1} \u2190 R{row + 1} \u00F7 ({pv})   (make the pivot equal 1)", row, col, row);
                }

                // 4) eliminate below the pivot (and above it too if RREF)
                for (int r = 0; r < rows; r++)
                {
                    if (r == row) continue;
                    if (!reduced && r < row) continue;

                    Fraction f = a[r, col];
                    if (f.IsZero) continue;

                    for (int c = 0; c < cols; c++) a[r, c] = a[r, c] - f * a[row, c];
                    Add(steps, a, $"R{r + 1} \u2190 R{r + 1} \u2212 ({f})\u00B7R{row + 1}   (clear column {col + 1})", row, col, row, r);
                }
                row++;
            }

            Add(steps, a, reduced ? "Final result \u2014 RREF (Reduced Row Echelon Form)" : "Final result \u2014 REF (Row Echelon Form)");
            return steps;
        }

        private static void Add(List<Step> steps, Fraction[,] a, string desc, int pivotRow = -1, int pivotCol = -1, params int[] affected)
        {
            steps.Add(new Step
            {
                Description = desc,
                Matrix = (Fraction[,])a.Clone(),
                PivotRow = pivotRow,
                PivotCol = pivotCol,
                AffectedRows = new List<int>(affected)
            });
        }
    }
}
