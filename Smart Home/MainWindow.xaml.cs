using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SmartHome.Pages;
using SmartHome.Services;

namespace SmartHome
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _clockTimer;
        private bool _ready;

        public MainWindow()
        {
            InitializeComponent();

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (s, e) => UpdateClock();
            _clockTimer.Start();
            UpdateClock();

            ThemeComboBox.SelectedIndex = ThemeManager.IsDark ? 1 : 0;
            MainFrame.Navigate(new AuthPage());
            _ready = true;
        }

        public void ShowShell()
        {
            MainFrame.Navigate(new ShellPage());
        }

        public void ShowLogin()
        {
            MainFrame.Navigate(new AuthPage());
        }

        public void Logout()
        {
            AppSession.SignOut();
            ShowLogin();
        }

        private void UpdateClock()
        {
            DateTimeNow.Text = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _clockTimer.Start();
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!AppSession.IsAuthenticated) return;

            var result = MessageBox.Show(
                this,
                "Вы уверены, что хотите выйти из приложения?",
                "Выход",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.No)
            {
                e.Cancel = true;
            }
        }

        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            ThemeManager.Apply(ThemeComboBox.SelectedIndex == 1);
        }
    }
}
