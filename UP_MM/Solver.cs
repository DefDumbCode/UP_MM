using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UP_MM
{
    public sealed record IterationSnapshot(int Number, double[,] Table, string[] Basis);
    public sealed record SimplexResult(double[] Solution, double Objective, List<IterationSnapshot> Iterations);

    public static class SimplexSolver
    {
        private const double Eps = 1e-9;

        // Максимизация c*x при A*x <= b, x >= 0 и b >= 0.
        public static SimplexResult Solve(double[] c, double[,] a, double[] b)
        {
            int m = b.Length, n = c.Length, total = n + m;
            if (a.GetLength(0) != m || a.GetLength(1) != n) throw new ArgumentException("Размеры матрицы коэффициентов не совпадают.");
            if (m == 0 || n == 0) throw new ArgumentException("Задача должна содержать переменные и ограничения.");
            var t = new double[m + 1, total + 1];
            var basis = new string[m];
            for (int i = 0; i < m; i++)
            {
                if (b[i] < -Eps) throw new InvalidOperationException("Правая часть ограничения должна быть неотрицательной.");
                for (int j = 0; j < n; j++) t[i, j] = a[i, j];
                t[i, n + i] = 1;
                t[i, total] = Math.Max(0, b[i]);
                basis[i] = $"s{i + 1}";
            }
            for (int j = 0; j < n; j++) t[m, j] = -c[j];

            var snapshots = new List<IterationSnapshot>();
            SaveSnapshot();
            int maxIterations = 10000;
            for (int iteration = 1; iteration <= maxIterations; iteration++)
            {
                int entering = -1;
                for (int j = 0; j < total; j++)
                    if (t[m, j] < -Eps) { entering = j; break; }
                if (entering < 0)
                {
                    var x = new double[n];
                    for (int i = 0; i < m; i++)
                        if (basis[i].StartsWith("x") && int.TryParse(basis[i].Substring(1), out int idx) && idx >= 1 && idx <= n)
                            x[idx - 1] = Clean(t[i, total]);
                    return new SimplexResult(x, Clean(t[m, total]), snapshots);
                }

                int leaving = -1;
                double minRatio = double.PositiveInfinity;
                for (int i = 0; i < m; i++)
                {
                    if (t[i, entering] <= Eps) continue;
                    double ratio = t[i, total] / t[i, entering];
                    if (ratio < minRatio - Eps) { minRatio = ratio; leaving = i; }
                }
                if (leaving < 0) throw new InvalidOperationException("Целевая функция не ограничена сверху: оптимального конечного решения нет.");

                double pivot = t[leaving, entering];
                for (int j = 0; j <= total; j++) t[leaving, j] /= pivot;
                for (int i = 0; i <= m; i++)
                {
                    if (i == leaving) continue;
                    double factor = t[i, entering];
                    if (Math.Abs(factor) < Eps) continue;
                    for (int j = 0; j <= total; j++) t[i, j] -= factor * t[leaving, j];
                }
                basis[leaving] = entering < n ? $"x{entering + 1}" : $"s{entering - n + 1}";
                SaveSnapshot();
            }
            throw new InvalidOperationException("Превышено допустимое число итераций. Возможно, задача вырождена.");

            void SaveSnapshot()
            {
                var copy = (double[,])t.Clone();
                for (int i = 0; i < copy.GetLength(0); i++)
                    for (int j = 0; j < copy.GetLength(1); j++) if (Math.Abs(copy[i, j]) < Eps) copy[i, j] = 0;
                snapshots.Add(new IterationSnapshot(snapshots.Count + 1, copy, (string[])basis.Clone()));
            }
        }

        private static double Clean(double x) => Math.Abs(x) < 1e-8 ? 0 : x;
    }
}
