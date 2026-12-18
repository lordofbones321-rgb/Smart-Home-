using System;
using System.Windows;
using System.Windows.Controls;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class AuthPage : Page
    {
        public AuthPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoginBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            string login = (LoginBox.Text ?? string.Empty).Trim();
            string password = PasswordBox.Password ?? string.Empty;

            if (login.Length == 0 || password.Length == 0)
            {
                ShowFormError("Введите логин и пароль.");
                return;
            }

            LoginButton.IsEnabled = false;
            try
            {
                var user = SmartHomeService.Authenticate(login, password);
                if (user == null)
                {
                    ShowFormError("Неверный логин или пароль. Проверьте раскладку клавиатуры.");
                    PasswordBox.SelectAll();
                    PasswordBox.Focus();
                    return;
                }

                AppSession.SignIn(user);
                var main = Window.GetWindow(this) as MainWindow;
                if (main != null)
                {
                    main.ShowShell();
                }
                else if (NavigationService != null)
                {
                    NavigationService.Navigate(new ShellPage());
                }
            }
            catch (Exception ex)
            {
                if (SmartHomeService.IsConnectionError(ex))
                {
                    var owner = Ui.Owner(this);
                    if (owner != null)
                        MessageBox.Show(owner, SmartHomeService.ConnectionErrorText, "Нет подключения к базе данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    else
                        MessageBox.Show(SmartHomeService.ConnectionErrorText, "Нет подключения к базе данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    Ui.ShowError(this, ex);
                }
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private void DemoAdminButton_Click(object sender, RoutedEventArgs e)
        {
            FillDemo("admin", "admin123");
        }

        private void DemoUserButton_Click(object sender, RoutedEventArgs e)
        {
            FillDemo("user", "user123");
        }

        private void FillDemo(string login, string password)
        {
            LoginBox.Text = login;
            PasswordBox.Password = password;
            ErrorText.Visibility = Visibility.Collapsed;
            PasswordBox.Focus();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null)
            {
                NavigationService.Navigate(new RegisterPage());
            }
        }

        private void ShowFormError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
