using ClosedXML.Excel;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace UP_MM
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly List<TextBox> _objectiveBoxes = new List<TextBox>();
        private readonly List<List<TextBox>> _coefficientBoxes = new List<List<TextBox>>();
        private readonly List<TextBox> _rhsBoxes = new List<TextBox>();
        private int _variableCount = 2;
        private int _constraintCount = 3;
        private List<IterationSnapshot> _lastIterations = new List<IterationSnapshot>();
        private double[]? _lastSolution;
        private double? _lastObjective;

        public MainWindow()
        {
            InitializeComponent();
            GenerateInputControls();
            LoadVar22();
        }

        private void Generate_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(VariablesCountBox.Text, out int n) || n < 1 || n > 20 ||
                !int.TryParse(ConstraintsCountBox.Text, out int m) || m < 1 || m > 50)
            {
                MessageBox.Show("Количество переменных должно быть от 1 до 20, ограничений — от 1 до 50.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _variableCount = n;
            _constraintCount = m;
            GenerateInputControls();
            ClearResult();
        }

        private void GenerateInputControls()
        {
            ObjectivePanel.Children.Clear();
            ConstraintsPanel.Children.Clear();
            _objectiveBoxes.Clear();
            _coefficientBoxes.Clear();
            _rhsBoxes.Clear();

            for (int j = 0; j < _variableCount; j++)
            {
                var stack = new StackPanel { Margin = new Thickness(2) };
                stack.Children.Add(new TextBlock { Text = $"x{j + 1}", FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
                var box = new TextBox { Text = "0", Width = 85 };
                _objectiveBoxes.Add(box);
                stack.Children.Add(box);
                ObjectivePanel.Children.Add(stack);
            }

            var header = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
            header.Children.Add(HeaderCell("Ограничение", 110));
            for (int j = 0; j < _variableCount; j++) header.Children.Add(HeaderCell($"x{j + 1}", 85));
            header.Children.Add(HeaderCell("Правая часть (b)", 130));
            ConstraintsPanel.Children.Add(header);

            for (int i = 0; i < _constraintCount; i++)
            {
                var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
                row.Children.Add(HeaderCell($"№ {i + 1}", 110));
                var coefficients = new List<TextBox>();
                for (int j = 0; j < _variableCount; j++)
                {
                    var box = new TextBox { Text = "0", Width = 85 };
                    coefficients.Add(box);
                    row.Children.Add(box);
                }
                var rhs = new TextBox { Text = "0", Width = 130 };
                _rhsBoxes.Add(rhs);
                row.Children.Add(rhs);
                _coefficientBoxes.Add(coefficients);
                ConstraintsPanel.Children.Add(row);
            }
        }

        private static Border HeaderCell(string text, double width) => new()
        {
            Width = width,
            Margin = new Thickness(3),
            Padding = new Thickness(7, 6, 7, 6),
            Background = new SolidColorBrush(Color.FromRgb(239, 246, 255)),
            Child = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }
        };

        private void LoadVar22()
        {
            double[] c = [5, 13];
            double[,] a = { { 14, 40 }, { 15, 27 }, { 20, 4 } };
            double[] b = [1200, 993, 1097];
            SetData(c, a, b);
        }

        private void SetData(double[] c, double[,] a, double[] b)
        {
            _variableCount = c.Length;
            _constraintCount = b.Length;
            VariablesCountBox.Text = _variableCount.ToString();
            ConstraintsCountBox.Text = _constraintCount.ToString();
            GenerateInputControls();
            for (int j = 0; j < c.Length; j++) _objectiveBoxes[j].Text = F(c[j]);
            for (int i = 0; i < b.Length; i++)
            {
                for (int j = 0; j < c.Length; j++) _coefficientBoxes[i][j].Text = F(a[i, j]);
                _rhsBoxes[i].Text = F(b[i]);
            }
            ClearResult();
        }

        private static string F(double value) => value.ToString("0.########", CultureInfo.InvariantCulture);

        private static double ParseNumber(string text, string field)
        {
            string normalized = text.Trim().Replace(',', '.');
            if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                throw new InvalidOperationException($"Проверьте поле «{field}»: требуется числовое значение.");
            return value;
        }

        private (double[] c, double[,] a, double[] b) ReadInput()
        {
            var c = _objectiveBoxes.Select((x, i) => ParseNumber(x.Text, $"c{i + 1}")).ToArray();
            var a = new double[_constraintCount, _variableCount];
            var b = new double[_constraintCount];
            for (int i = 0; i < _constraintCount; i++)
            {
                for (int j = 0; j < _variableCount; j++) a[i, j] = ParseNumber(_coefficientBoxes[i][j].Text, $"a{i + 1},{j + 1}");
                b[i] = ParseNumber(_rhsBoxes[i].Text, $"b{i + 1}");
                if (b[i] < -1e-9) throw new InvalidOperationException("Для этой реализации симплекс-метода правые части ограничений должны быть неотрицательными.");
            }
            return (c, a, b);
        }

        private void Solve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var (c, a, b) = ReadInput();
                var result = SimplexSolver.Solve(c, a, b);
                _lastIterations = result.Iterations;
                _lastSolution = result.Solution;
                _lastObjective = result.Objective;
                var sb = new StringBuilder();
                sb.AppendLine("Оптимальное решение найдено.");
                for (int j = 0; j < result.Solution.Length; j++) sb.AppendLine($"x{j + 1} = {F(result.Solution[j])}");
                sb.Append($"Максимальное значение целевой функции: Fmax = {F(result.Objective)}");
                ResultText.Text = sb.ToString();
                RenderIterations(result.Iterations, _variableCount, _constraintCount);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Не удалось решить задачу", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RenderIterations(List<IterationSnapshot> iterations, int n, int m)
        {
            IterationsPanel.Children.Clear();
            int total = n + m;
            foreach (var item in iterations)
            {
                var group = new Expander { Header = $"Итерация {item.Number}", IsExpanded = item.Number == iterations.Count, Margin = new Thickness(0, 3, 0, 3) };
                var grid = new DataGrid { IsReadOnly = true, AutoGenerateColumns = false, CanUserAddRows = false, HeadersVisibility = DataGridHeadersVisibility.Column, MaxHeight = 260, Margin = new Thickness(0, 5, 0, 5) };
                grid.Columns.Add(new DataGridTextColumn { Header = "Базис", Binding = new System.Windows.Data.Binding(nameof(TableRow.Basis)), Width = 75 });
                for (int j = 0; j < total; j++) grid.Columns.Add(new DataGridTextColumn { Header = j < n ? $"x{j + 1}" : $"s{j - n + 1}", Binding = new System.Windows.Data.Binding($"V{j}"), Width = 85 });
                grid.Columns.Add(new DataGridTextColumn { Header = "Свободный член", Binding = new System.Windows.Data.Binding(nameof(TableRow.Rhs)), Width = 115 });
                var rows = new List<TableRow>();
                for (int i = 0; i < item.Table.GetLength(0); i++)
                {
                    var row = new TableRow { Basis = i < m ? item.Basis[i] : "F", Rhs = F(item.Table[i, total]) };
                    for (int j = 0; j < total; j++) row.Set(j, F(item.Table[i, j]));
                    rows.Add(row);
                }
                grid.ItemsSource = rows;
                group.Content = grid;
                IterationsPanel.Children.Add(group);
            }
        }

        private void LoadExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Книга Excel (*.xlsx)|*.xlsx", Title = "Загрузить исходные данные" };
            if (dialog.ShowDialog() != true) return;
            try
            {
                var workbook = new XLWorkbook(dialog.FileName);
                var ws = workbook.Worksheet("Данные");
                int n = ws.Cell(1, 2).GetValue<int>();
                int m = ws.Cell(2, 2).GetValue<int>();
                if (n < 1 || n > 20 || m < 1 || m > 50) throw new InvalidOperationException("В файле указано недопустимое количество переменных или ограничений.");
                var c = new double[n];
                var a = new double[m, n];
                var b = new double[m];
                for (int j = 0; j < n; j++) c[j] = ws.Cell(4 + m + 1, j + 2).GetValue<double>();
                for (int i = 0; i < m; i++)
                {
                    for (int j = 0; j < n; j++) a[i, j] = ws.Cell(5 + i, 2 + j).GetValue<double>();
                    b[i] = ws.Cell(5 + i, n + 2).GetValue<double>();
                }
                SetData(c, a, b);
                MessageBox.Show("Данные успешно загружены из Excel.", "Импорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("Не удалось прочитать файл. Используйте формат листа «Данные», созданный этой программой.\n\n" + ex.Message, "Ошибка импорта", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ExportExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var (c, a, b) = ReadInput();
                var dialog = new SaveFileDialog { Filter = "Книга Excel (*.xlsx)|*.xlsx", FileName = "Решение_симплекс_метод.xlsx", Title = "Выгрузить в Excel" };
                if (dialog.ShowDialog() != true) return;
                var workbook = new XLWorkbook();
                var ws = workbook.Worksheets.Add("Данные");
                ws.Cell(1, 1).Value = "Количество переменных"; ws.Cell(1, 2).Value = c.Length;
                ws.Cell(2, 1).Value = "Количество ограничений"; ws.Cell(2, 2).Value = b.Length;
                ws.Cell(4, 1).Value = "Ограничение";
                for (int j = 0; j < c.Length; j++) ws.Cell(4, j + 2).Value = $"x{j + 1}";
                ws.Cell(4, c.Length + 2).Value = "b";
                for (int i = 0; i < b.Length; i++)
                {
                    ws.Cell(5 + i, 1).Value = $"Ограничение {i + 1}";
                    for (int j = 0; j < c.Length; j++) ws.Cell(5 + i, j + 2).Value = a[i, j];
                    ws.Cell(5 + i, c.Length + 2).Value = b[i];
                }
                int objectiveRow = 5 + b.Length;
                ws.Cell(objectiveRow, 1).Value = "Целевая функция (c)";
                for (int j = 0; j < c.Length; j++) ws.Cell(objectiveRow, j + 2).Value = c[j];
                ws.Columns().AdjustToContents();
                ws.Range(4, 1, objectiveRow, c.Length + 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                ws.Range(4, 1, objectiveRow, c.Length + 2).Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                if (_lastSolution != null && _lastObjective.HasValue)
                {
                    var result = workbook.Worksheets.Add("Результат");
                    result.Cell(1, 1).Value = "Оптимальное решение";
                    for (int j = 0; j < _lastSolution.Length; j++) { result.Cell(j + 2, 1).Value = $"x{j + 1}"; result.Cell(j + 2, 2).Value = _lastSolution[j]; }
                    result.Cell(_lastSolution.Length + 2, 1).Value = "Максимальная прибыль";
                    result.Cell(_lastSolution.Length + 2, 2).Value = _lastObjective.Value;
                    result.Columns().AdjustToContents();
                    var tables = workbook.Worksheets.Add("Симплексные таблицы");
                    int r = 1;
                    foreach (var snapshot in _lastIterations)
                    {
                        tables.Cell(r++, 1).Value = $"Итерация {snapshot.Number}";
                        for (int i = 0; i < snapshot.Table.GetLength(0); i++)
                        {
                            tables.Cell(r, 1).Value = i < snapshot.Basis.Length ? snapshot.Basis[i] : "F";
                            for (int j = 0; j < snapshot.Table.GetLength(1); j++) tables.Cell(r, j + 2).Value = snapshot.Table[i, j];
                            r++;
                        }
                        r++;
                    }
                    tables.Columns().AdjustToContents();
                }
                workbook.SaveAs(dialog.FileName);
                MessageBox.Show("Файл Excel успешно сохранён.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            foreach (var box in _objectiveBoxes) box.Text = "0";
            foreach (var row in _coefficientBoxes) foreach (var box in row) box.Text = "0";
            foreach (var box in _rhsBoxes) box.Text = "0";
            ClearResult();
        }

        private void ClearResult()
        {
            ResultText.Text = "Данные очищены. Введите параметры задачи и нажмите «Решить симплекс-методом».";
            IterationsPanel.Children.Clear();
            _lastIterations.Clear(); _lastSolution = null; _lastObjective = null;
        }

        private sealed class TableRow
        {
            public string Basis { get; set; } = "";
            public string Rhs { get; set; } = "";

            private readonly Dictionary<int, string> _values =
                new Dictionary<int, string>();

            public string this[int index]
            {
                get
                {
                    return _values.TryGetValue(index, out string value)
                        ? value
                        : "";
                }
                set
                {
                    _values[index] = value;
                }
            }

            public void Set(int index, string value)
            {
                this[index] = value;
            }
        }
    }
}
