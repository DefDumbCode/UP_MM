using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UP_MM
{
    public static class ExcelService
    {
        public static void Export(string path, int[,] costs, int[] supply, int[] demand,
                                  TransportResult result, string methodName)
        {
            int m = supply.Length, n = demand.Length;

            using (var wb = new XLWorkbook())
            {
                // ----- лист с исходными данными -----
                var ws = wb.AddWorksheet("Данные");
                for (int j = 0; j < n; j++) ws.Cell(1, j + 2).Value = "B" + (j + 1);
                ws.Cell(1, n + 2).Value = "Запасы";

                for (int i = 0; i < m; i++)
                {
                    ws.Cell(i + 2, 1).Value = "A" + (i + 1);
                    for (int j = 0; j < n; j++) ws.Cell(i + 2, j + 2).Value = costs[i, j];
                    ws.Cell(i + 2, n + 2).Value = supply[i];
                }

                ws.Cell(m + 2, 1).Value = "Потребности";
                for (int j = 0; j < n; j++) ws.Cell(m + 2, j + 2).Value = demand[j];

                ws.Row(1).Style.Font.Bold = true;
                ws.Column(1).Style.Font.Bold = true;
                ws.Columns().AdjustToContents();

                // ----- лист с результатом (если уже считали) -----
                if (result != null)
                {
                    var wr = wb.AddWorksheet("Результат");
                    wr.Cell(1, 1).Value = methodName;
                    wr.Cell(1, 1).Style.Font.Bold = true;

                    int m2 = result.Plan.GetLength(0), n2 = result.Plan.GetLength(1);
                    for (int j = 0; j < n2; j++) wr.Cell(2, j + 2).Value = "B" + (j + 1);
                    for (int i = 0; i < m2; i++)
                    {
                        wr.Cell(i + 3, 1).Value = "A" + (i + 1);
                        for (int j = 0; j < n2; j++)
                            if (result.Plan[i, j] > 0) wr.Cell(i + 3, j + 2).Value = result.Plan[i, j];
                    }
                    wr.Cell(m2 + 4, 1).Value = "Затраты F =";
                    wr.Cell(m2 + 4, 2).Value = result.TotalCost;
                    wr.Cell(m2 + 4, 1).Style.Font.Bold = true;
                    wr.Columns().AdjustToContents();
                }

                wb.SaveAs(path);
            }
        }

        public static void Import(string path, out int[,] costs, out int[] supply, out int[] demand)
        {
            using (var wb = new XLWorkbook(path))
            {
                var ws = wb.Worksheet(1);                       // первый лист книги

                int lastRow = ws.LastRowUsed().RowNumber();
                int lastCol = ws.LastColumnUsed().ColumnNumber();

                int m = lastRow - 2;                            // минус шапка и строка потребностей
                int n = lastCol - 2;                            // минус подписи и столбец запасов
                if (m < 1 || n < 1)
                    throw new Exception("Не удалось определить размер таблицы. Проверьте формат листа.");

                costs = new int[m, n];
                supply = new int[m];
                demand = new int[n];

                for (int i = 0; i < m; i++)
                {
                    for (int j = 0; j < n; j++)
                        costs[i, j] = (int)ws.Cell(i + 2, j + 2).GetDouble();
                    supply[i] = (int)ws.Cell(i + 2, n + 2).GetDouble();
                }
                for (int j = 0; j < n; j++)
                    demand[j] = (int)ws.Cell(m + 2, j + 2).GetDouble();
            }
        }
    }
}
