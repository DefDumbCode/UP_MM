using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UP_MM
{
    public class TransportResult
    {
        public int[,] Plan;          // план перевозок x[i,j]
        public int[,] Costs;         // тарифы (с учётом фиктивной строки/столбца)
        public int[] Supply;         // запасы
        public int[] Demand;         // потребности
        public int TotalCost;        // суммарные затраты
        public bool AddedFictionRow;   // добавили фиктивного поставщика
        public bool AddedFictionCol;   // добавили фиктивного потребителя
    }

    public static class TransportSolver
    {
        // 1. Приведение задачи к закрытому виду 
        // Если сумма запасов != сумме потребностей, добавляем фиктивную
        // строку или столбец с нулевыми тарифами.
        private static TransportResult Balance(int[,] costs, int[] supply, int[] demand)
        {
            int m = supply.Length, n = demand.Length;
            int sumA = 0, sumB = 0;
            foreach (int a in supply) sumA += a;
            foreach (int b in demand) sumB += b;

            var r = new TransportResult();
            int m2 = m + (sumB > sumA ? 1 : 0);   // нужна фиктивная строка
            int n2 = n + (sumA > sumB ? 1 : 0);   // нужен фиктивный столбец
            r.AddedFictionRow = m2 > m;
            r.AddedFictionCol = n2 > n;

            r.Costs = new int[m2, n2];            // новые клетки по умолчанию = 0
            r.Supply = new int[m2];
            r.Demand = new int[n2];
            for (int i = 0; i < m; i++)
            {
                r.Supply[i] = supply[i];
                for (int j = 0; j < n; j++) r.Costs[i, j] = costs[i, j];
            }
            for (int j = 0; j < n; j++) r.Demand[j] = demand[j];

            if (r.AddedFictionRow) r.Supply[m2 - 1] = sumB - sumA;
            if (r.AddedFictionCol) r.Demand[n2 - 1] = sumA - sumB;

            r.Plan = new int[m2, n2];
            return r;
        }

        private static void CountTotal(TransportResult r)
        {
            r.TotalCost = 0;
            for (int i = 0; i < r.Plan.GetLength(0); i++)
                for (int j = 0; j < r.Plan.GetLength(1); j++)
                    r.TotalCost += r.Plan[i, j] * r.Costs[i, j];
        }

        // 2. Метод северо-западного угла 
        public static TransportResult NorthWest(int[,] costs, int[] supply, int[] demand)
        {
            var r = Balance(costs, supply, demand);
            int m = r.Supply.Length, n = r.Demand.Length;

            // рабочие копии: остатки запасов и потребностей
            int[] a = (int[])r.Supply.Clone();
            int[] b = (int[])r.Demand.Clone();

            int i = 0, j = 0;                      // начинаем с клетки (A1;B1)
            while (i < m && j < n)
            {
                int q = Math.Min(a[i], b[j]);      // сколько можно перевезти
                r.Plan[i, j] = q;
                a[i] -= q;
                b[j] -= q;

                if (a[i] == 0) i++;                // поставщик исчерпан -> вниз
                else j++;                          // потребитель удовлетворён -> вправо
            }

            CountTotal(r);
            return r;
        }

        // 3. Метод минимальных элементов (наименьшей стоимости) 
        public static TransportResult MinCost(int[,] costs, int[] supply, int[] demand)
        {
            var r = Balance(costs, supply, demand);
            int m = r.Supply.Length, n = r.Demand.Length;

            int[] a = (int[])r.Supply.Clone();
            int[] b = (int[])r.Demand.Clone();

            while (true)
            {
                // ищем клетку с минимальным тарифом среди "живых" строк и столбцов
                int bi = -1, bj = -1;
                for (int i = 0; i < m; i++)
                {
                    if (a[i] == 0) continue;       // строка закрыта
                    for (int j = 0; j < n; j++)
                    {
                        if (b[j] == 0) continue;   // столбец закрыт
                        if (bi == -1 || r.Costs[i, j] < r.Costs[bi, bj])
                        {
                            bi = i;
                            bj = j;
                        }
                    }
                }
                if (bi == -1) break;               // нечего распределять -> конец

                int q = Math.Min(a[bi], b[bj]);
                r.Plan[bi, bj] = q;
                a[bi] -= q;
                b[bj] -= q;
            }

            CountTotal(r);
            return r;
        }
    }
}
