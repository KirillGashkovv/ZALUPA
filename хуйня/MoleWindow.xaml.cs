using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace хуйня
{
    /// <summary>
    /// Логика взаимодействия для MoleWindow.xaml
    /// </summary>
    public partial class MoleWindow : Window
    {
        private List<Button> cells = new List<Button>();
        private Random rnd = new Random();
        private DispatcherTimer countdown;
        private CancellationTokenSource cts;

        private int secondsLeft = 60;
        private int score = 0;

        public MoleWindow()
        {
            InitializeComponent();
            BuildGrid();
            EnableCells(false);
        }

        // Создание 3x3 поля
        private void BuildGrid()
        {
            MoleGrid.Children.Clear();
            cells.Clear();
            for (int i = 0; i < 9; i++)
            {
                var btn = new Button
                {
                    Content = "",
                    FontSize = 22,
                    Margin = new Thickness(6),
                    Background = Brushes.LightGray,
                    Height = 100,
                    Width = 100,
                    Tag = false
                };
                btn.Click += Mole_Click;
                MoleGrid.Children.Add(btn);
                cells.Add(btn);
            }
        }

        // Запуск игры
        private void Start_Click(object sender, RoutedEventArgs e)
        {
            StartButton.IsEnabled = false;
            score = 0; ScoreText.Text = "0";
            secondsLeft = 60; TimeText.Text = "01:00";
            EnableCells(true);

            countdown = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            countdown.Tick += (s, ev) =>
            {
                secondsLeft--;
                TimeText.Text = TimeSpan.FromSeconds(secondsLeft).ToString(@"mm\:ss");
                if (secondsLeft <= 0)
                {
                    countdown.Stop();
                    if (cts != null) cts.Cancel();
                    EndGame();
                }
            };
            countdown.Start();

            cts = new CancellationTokenSource();
            _ = SpawnLoop(cts.Token);
        }

        // Логика появления кротов
        private async Task SpawnLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    int delay = rnd.Next(400, 900);
                    await Task.Delay(delay, token);

                    if (secondsLeft > 30)
                    {
                        // Первые 30 секунд — один крот
                        int idx = rnd.Next(cells.Count);
                        ShowMole(cells[idx]);

                        try { await Task.Delay(rnd.Next(500, 1000), token); }
                        finally { HideMole(cells[idx]); }
                    }
                    else
                    {
                        // Последние 30 секунд — два крота
                        int idx1 = rnd.Next(cells.Count);
                        int idx2;
                        do { idx2 = rnd.Next(cells.Count); } while (idx2 == idx1);

                        ShowMole(cells[idx1]);
                        ShowMole(cells[idx2]);

                        try { await Task.Delay(rnd.Next(500, 1000), token); }
                        finally
                        {
                            HideMole(cells[idx1]);
                            HideMole(cells[idx2]);
                        }
                    }
                }
            }
            catch (TaskCanceledException) { }
        }

        // Показать крота
        private void ShowMole(Button cell)
        {
            cell.Background = Brushes.SandyBrown;
            cell.Content = "КРОТ";
            cell.Tag = true;
        }

        // Спрятать крота
        private void HideMole(Button cell)
        {
            cell.Background = Brushes.LightGray;
            cell.Content = "";
            cell.Tag = false;
        }

        // Клик по кроту
        private void Mole_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;
            if ((bool)btn.Tag)
            {
                score++;
                ScoreText.Text = score.ToString();
                HideMole(btn);
            }
        }

        // Конец игры
        private void EndGame()
        {
            EnableCells(false);
            StartButton.IsEnabled = true;
            MessageBox.Show("Время вышло! Ваш счёт: " + score, "Игра окончена",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Включить/выключить кнопки
        private void EnableCells(bool enabled)
        {
            foreach (var b in cells) b.IsEnabled = enabled;
        }

        // Вернуться в меню
        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (cts != null) cts.Cancel();
            if (countdown != null) countdown.Stop();
            new MainWindow().Show();
            this.Close();
        }
    }
}
