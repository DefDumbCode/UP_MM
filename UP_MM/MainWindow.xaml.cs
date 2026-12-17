using Microsoft.Win32;
using System;
using System.Collections.Generic;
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
        // Поля ввода храним в массивах, чтобы потом прочитать числа
        private TextBox[,] _cost;
        private TextBox[] _supply;
        private TextBox[] _demand;

        // Какой метод считали последним ("NW" или "MIN") - нужно для выгрузки
        private string _lastMethod;

        public MainWindow()
        {
            InitializeComponent();
            BuildInputGrid(3, 5);
        }

        //построение таблицы ввода
        private void BuildInputGrid(int m, int n)
        {
            InputGrid.Children.Clear();
            InputGrid.Rows = m + 2;          // шапка + m строк + строка потребностей
            InputGrid.Columns = n + 2;       // подписи + n столбцов + столбец запасов

            _cost = new TextBox[m, n];
            _supply = new TextBox[m];
            _demand = new TextBox[n];

            // верхняя строка: пусто, B1..Bn, "Запасы"
            InputGrid.Children.Add(Label(""));
            for (int j = 0; j < n; j++) InputGrid.Children.Add(Label("B" + (j + 1)));
            InputGrid.Children.Add(Label("Запасы"));

            // строки поставщиков: A_i, тарифы, запас
            for (int i = 0; i < m; i++)
            {
                InputGrid.Children.Add(Label("A" + (i + 1)));
                for (int j = 0; j < n; j++)
                {
                    _cost[i, j] = Box();
                    InputGrid.Children.Add(_cost[i, j]);
                }
                _supply[i] = Box();
                InputGrid.Children.Add(_supply[i]);
            }

            // нижняя строка: "Потребности", b1..bn, пусто
            InputGrid.Children.Add(Label("Потребности"));
            for (int j = 0; j < n; j++)
            {
                _demand[j] = Box();
                InputGrid.Children.Add(_demand[j]);
            }
            InputGrid.Children.Add(Label(""));

            TbM.Text = m.ToString();
            TbN.Text = n.ToString();
        }

        private static TextBlock Label(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.Bold,
                Width = 90,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2)
            };
        }

        private static TextBox Box()
        {
            return new TextBox
            {
                Width = 80,
                Height = 26,
                Margin = new Thickness(2),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }

        // чтение данных из полей 
        private bool ReadInput(out int[,] costs, out int[] supply, out int[] demand)
        {
            int m = _supply.Length, n = _demand.Length;
            costs = new int[m, n];
            supply = new int[m];
            demand = new int[n];

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    if (!TryInt(_cost[i, j], out costs[i, j])) return false;
                if (!TryInt(_supply[i], out supply[i])) return false;
            }
            for (int j = 0; j < n; j++)
                if (!TryInt(_demand[j], out demand[j])) return false;

            return true;
        }

        // Проверка: целое неотрицательное число
        private bool TryInt(TextBox tb, out int value)
        {
            if (int.TryParse(tb.Text.Trim(), out value) && value >= 0) return true;

            MessageBox.Show("Во все ячейки нужно ввести целые неотрицательные числа.",
                            "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            tb.Focus();
            return false;
        }

        // кнопки решения 
        private void NorthWest_Click(object sender, RoutedEventArgs e) { Solve("NW"); }
        private void MinCost_Click(object sender, RoutedEventArgs e) { Solve("MIN"); }

        private TransportResult Calculate(string method)
        {
            if (!ReadInput(out int[,] costs, out int[] supply, out int[] demand)) return null;
            return method == "NW"
                ? TransportSolver.NorthWest(costs, supply, demand)
                : TransportSolver.MinCost(costs, supply, demand);
        }

        private static string MethodName(string method)
        {
            return method == "NW" ? "Метод северо-западного угла" : "Метод минимальных элементов";
        }

        private void Solve(string method)
        {
            var r = Calculate(method);
            if (r == null) return;

            _lastMethod = method;
            ShowResult(r, method);
        }

        // вывод результата 
        private void ShowResult(TransportResult r, string method)
        {
            int m = r.Plan.GetLength(0), n = r.Plan.GetLength(1);
            ResultGrid.Children.Clear();
            ResultGrid.Rows = m + 1;
            ResultGrid.Columns = n + 1;

            ResultGrid.Children.Add(Label(""));
            for (int j = 0; j < n; j++)
                ResultGrid.Children.Add(Label(r.AddedDummyCol && j == n - 1 ? "B фикт." : "B" + (j + 1)));

            var parts = new List<string>();
            for (int i = 0; i < m; i++)
            {
                ResultGrid.Children.Add(Label(r.AddedDummyRow && i == m - 1 ? "A фикт." : "A" + (i + 1)));
                for (int j = 0; j < n; j++)
                {
                    int x = r.Plan[i, j];
                    var cell = new Border
                    {
                        BorderBrush = Brushes.Gray,
                        BorderThickness = new Thickness(1),
                        Margin = new Thickness(2),
                        Height = 26,
                        Background = x > 0 ? Brushes.LightGreen : Brushes.Transparent,
                        Child = new TextBlock
                        {
                            Text = x > 0 ? x.ToString() : "",
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    };
                    ResultGrid.Children.Add(cell);

                    if (x > 0) parts.Add(r.Costs[i, j] + "·" + x);
                }
            }

            TotalText.Text = MethodName(method) + "\nF = " + string.Join(" + ", parts)
                             + " = " + r.TotalCost;
        }

        // ================== Excel ==================
        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (!ReadInput(out int[,] costs, out int[] supply, out int[] demand)) return;

            var dlg = new SaveFileDialog
            {
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                FileName = "transport_task.xlsx"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                // если метод уже запускали - пересчитываем по текущим данным и кладём на лист "Результат"
                TransportResult result = _lastMethod == null ? null : Calculate(_lastMethod);
                ExcelService.Export(dlg.FileName, costs, supply, demand, result,
                                    _lastMethod == null ? "" : MethodName(_lastMethod));
                MessageBox.Show("Данные выгружены в Excel.", "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить файл:\n" + ex.Message, "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Книга Excel (*.xlsx)|*.xlsx" };
            if (dlg.ShowDialog() != true) return;

            try
            {
                ExcelService.Import(dlg.FileName, out int[,] costs, out int[] supply, out int[] demand);
                FillBoxes(costs, supply, demand);
                ClearResult();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось прочитать файл. Проверьте формат таблицы:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Пересоздаём таблицу нужного размера и записываем числа в поля
        private void FillBoxes(int[,] costs, int[] supply, int[] demand)
        {
            int m = supply.Length, n = demand.Length;
            BuildInputGrid(m, n);
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++) _cost[i, j].Text = costs[i, j].ToString();
                _supply[i].Text = supply[i].ToString();
            }
            for (int j = 0; j < n; j++) _demand[j].Text = demand[j].ToString();
        }

        // прочие команды 
        private void CreateTable_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TbM.Text, out int m) || !int.TryParse(TbN.Text, out int n)
                || m < 1 || n < 1 || m > 10 || n > 10)
            {
                MessageBox.Show("Размер таблицы: целые числа от 1 до 10.", "Ошибка ввода");
                return;
            }
            BuildInputGrid(m, n);
            ClearResult();
        }

        private void Sample_Click(object sender, RoutedEventArgs e)
        {
            int[,] costs =
            {
                { 22, 14, 16, 28, 30 },
                { 19, 17, 26, 36, 36 },
                { 37, 30, 31, 39, 41 }
            };
            FillBoxes(costs, new[] { 350, 200, 300 }, new[] { 170, 140, 200, 195, 145 });
            ClearResult();
        }

        // Очистка: стираем все введённые числа и результат
        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            for (int i = 0; i < _supply.Length; i++)
            {
                for (int j = 0; j < _demand.Length; j++) _cost[i, j].Clear();
                _supply[i].Clear();
            }
            foreach (var tb in _demand) tb.Clear();
            ClearResult();
        }

        private void ClearResult()
        {
            ResultGrid.Children.Clear();
            TotalText.Text = "";
            _lastMethod = null;
        }
    }
}
