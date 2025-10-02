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
using System.Windows.Shapes;

namespace хуйня
{
    /// <summary>
    /// Логика взаимодействия для SudokuWindow.xaml
    /// </summary>
    public partial class SudokuWindow : Window
    {
        private readonly TextBox[,] cells = new TextBox[9, 9];
        private int[,] solution = new int[9, 9];
        private readonly Random rnd = new Random();

        public SudokuWindow()
        {
            InitializeComponent();
            NewGame();
        }

        // Делаем поле строго квадратным (сторона = min(доступная ширина, высота))
        private void BoardHost_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var side = Math.Min(BoardHost.ActualWidth, BoardHost.ActualHeight);
            SudokuGrid.Width = side;
            SudokuGrid.Height = side;
        }

        // ===== Кнопки =====
        private void NewGame_Click(object sender, RoutedEventArgs e) { NewGame(); }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            Close();
        }

        private void Check_Click(object sender, RoutedEventArgs e)
        {
            bool allCorrect = true;

            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                {
                    var tb = cells[r, c];
                    if (tb.IsReadOnly) continue;

                    int val;
                    if (int.TryParse(tb.Text, out val) && val == solution[r, c])
                        tb.Background = Brushes.LightGreen;
                    else
                    {
                        tb.Background = Brushes.IndianRed;
                        allCorrect = false;
                    }
                }

            MessageBox.Show(allCorrect ? "Поздравляем! Всё верно."
                                       : "Есть ошибки. Проверьте выделенные клетки.",
                            "Проверка",
                            MessageBoxButton.OK,
                            allCorrect ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }

        // ===== Новая игра / построение сетки =====
        private void NewGame()
        {
            SudokuGrid.Children.Clear();

            solution = GenerateSolvedBoard();
            var puzzle = (int[,])solution.Clone();
            RemoveCells(puzzle, 81 * 70 / 100); // ~70% пустых

            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    TextBox tb;
                    if (puzzle[r, c] == 0)
                    {
                        tb = new TextBox
                        {
                            FontSize = 20,
                            FontWeight = FontWeights.Bold,
                            HorizontalContentAlignment = HorizontalAlignment.Center,
                            VerticalContentAlignment = VerticalAlignment.Center,
                            TextAlignment = TextAlignment.Center
                        };
                        tb.PreviewTextInput += OnlyDigits;

                        // Зафиксировать индексы для лямбд
                        int rr = r, cc = c;
                        tb.TextChanged += (s, e) => ValidateCell(rr, cc);
                        tb.GotFocus += (s, e) => HighlightSameNumbers(rr, cc);
                        tb.LostFocus += (s, e) => ClearHighlightsAndRestoreColors();
                    }
                    else
                    {
                        tb = new TextBox
                        {
                            Text = puzzle[r, c].ToString(),
                            FontSize = 20,
                            FontWeight = FontWeights.Bold,
                            IsReadOnly = true,
                            Background = Brushes.LightGray,
                            HorizontalContentAlignment = HorizontalAlignment.Center,
                            VerticalContentAlignment = VerticalAlignment.Center,
                            TextAlignment = TextAlignment.Center
                        };

                        int rr = r, cc = c;
                        tb.GotFocus += (s, e) => HighlightSameNumbers(rr, cc);
                        tb.LostFocus += (s, e) => ClearHighlightsAndRestoreColors();
                    }

                    cells[r, c] = tb;

                    // Рамки ячеек + толстые линии 3×3
                    var border = new Border
                    {
                        Child = tb,
                        BorderBrush = Brushes.Black,
                        BorderThickness = new Thickness(
                            c % 3 == 0 ? 2 : 0.5,  // left
                            r % 3 == 0 ? 2 : 0.5,  // top
                            c == 8 ? 2 : (c % 3 == 2 ? 2 : 0.5), // right (толстая на 3, 6, 9-й колонках)
                            r == 8 ? 2 : (r % 3 == 2 ? 2 : 0.5)  // bottom (толстая на 3, 6, 9-х строках)
                        )
                    };

                    Grid.SetRow(border, r);
                    Grid.SetColumn(border, c);
                    SudokuGrid.Children.Add(border);
                }
            }

            // Обновить квадратность сразу после отрисовки
            BoardHost_SizeChanged(BoardHost, null);
        }

        private void RemoveCells(int[,] puzzle, int removeCount)
        {
            int removed = 0;
            while (removed < removeCount)
            {
                int r = rnd.Next(9), c = rnd.Next(9);
                if (puzzle[r, c] != 0)
                {
                    puzzle[r, c] = 0;
                    removed++;
                }
            }
        }

        // ===== Проверка ввода / подсветка =====
        private void OnlyDigits(object sender, TextCompositionEventArgs e)
        {
            int v; e.Handled = !int.TryParse(e.Text, out v) || v < 1 || v > 9;
        }

        private void ValidateCell(int r, int c)
        {
            var tb = cells[r, c];
            if (tb.IsReadOnly) return;

            if (string.IsNullOrWhiteSpace(tb.Text))
            {
                tb.Background = Brushes.White; return;
            }

            int val;
            if (int.TryParse(tb.Text, out val))
                tb.Background = (val == solution[r, c]) ? Brushes.LightGreen : Brushes.IndianRed;
            else
                tb.Background = Brushes.IndianRed;
        }

        // Выбранная ячейка и все такие же цифры — одним цветом (жёлтым)
        private void HighlightSameNumbers(int r, int c)
        {
            ClearHighlightsAndRestoreColors();

            var current = cells[r, c];
            var txt = current.Text;

            // выделяем выбранную
            current.Background = Brushes.Yellow;

            if (string.IsNullOrWhiteSpace(txt)) return;

            for (int i = 0; i < 9; i++)
                for (int j = 0; j < 9; j++)
                {
                    if (i == r && j == c) continue;
                    var other = cells[i, j];
                    if (other.Text == txt)
                        other.Background = Brushes.Yellow;
                }
        }

        private void ClearHighlightsAndRestoreColors()
        {
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                    RestoreBaseColor(r, c);
        }

        private void RestoreBaseColor(int r, int c)
        {
            var tb = cells[r, c];
            if (tb.IsReadOnly) { tb.Background = Brushes.LightGray; return; }
            if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Background = Brushes.White; return; }

            int v;
            if (int.TryParse(tb.Text, out v))
                tb.Background = (v == solution[r, c]) ? Brushes.LightGreen : Brushes.IndianRed;
            else
                tb.Background = Brushes.White;
        }

        // ===== Генератор решённой доски =====
        private int[,] GenerateSolvedBoard()
        {
            var board = new int[9, 9];

            // случайная первая строка для разнообразия
            var row = Enumerable.Range(1, 9).OrderBy(_ => rnd.Next()).ToArray();
            for (int c = 0; c < 9; c++) board[0, c] = row[c];

            FillBoard(board, 0, 0, true);
            return board;
        }

        private bool FillBoard(int[,] board, int row, int col, bool skipFirstRow)
        {
            if (skipFirstRow && row == 0) { row = 0; col = 9; }

            if (col == 9)
            {
                row++; col = 0;
                if (row == 9) return true;
            }

            if (skipFirstRow && row == 0)
                return FillBoard(board, row, col + 1, true);

            if (board[row, col] != 0)
                return FillBoard(board, row, col + 1, skipFirstRow);

            var nums = Enumerable.Range(1, 9).OrderBy(_ => rnd.Next()).ToArray();
            foreach (var num in nums)
            {
                if (IsSafe(board, row, col, num))
                {
                    board[row, col] = num;
                    if (FillBoard(board, row, col + 1, skipFirstRow)) return true;
                    board[row, col] = 0;
                }
            }
            return false;
        }

        private bool IsSafe(int[,] board, int row, int col, int num)
        {
            for (int i = 0; i < 9; i++)
                if (board[row, i] == num || board[i, col] == num) return false;

            int sr = (row / 3) * 3, sc = (col / 3) * 3;
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    if (board[sr + r, sc + c] == num) return false;

            return true;
        }
    }
}