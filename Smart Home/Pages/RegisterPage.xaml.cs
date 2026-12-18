using System;
using System.Windows;
using System.Windows.Controls;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class RegisterPage : Page
    {
        public RegisterPage()
        {
            InitializeComponent();
            Loaded += (s, e) => LoginBox.Focus();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            string login = (LoginBox.Text ?? string.Empty).Trim();
            string fio = (FioBox.Text ?? string.Empty).Trim();
            string password = PasswordBox.Password ?? string.Empty;
            string confirm = ConfirmBox.Password ?? string.Empty;

            if (login.Length < 3)
            {
                ShowError("Логин должен содержать не менее 3 символов.");
                LoginBox.Focus();
                return;
            }
            if (fio.Length < 5)
            {
                ShowError("Укажите фамилию, имя и отчество полностью.");
                FioBox.Focus();
                return;
            }
            if (password.Length < 5)
            {
                ShowError("Пароль должен содержать не менее 5 символов.");
                PasswordBox.Focus();
                return;
            }
            if (password != confirm)
            {
                ShowError("Пароли не совпадают.");
                ConfirmBox.Focus();
                return;
            }

            RegisterButton.IsEnabled = false;
            try
            {
                var user = SmartHomeService.Register(login, fio, password);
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
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message);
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
                RegisterButton.IsEnabled = true;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            var main = Window.GetWindow(this) as MainWindow;
            if (main != null)
            {
                main.ShowLogin();
            }
            else if (NavigationService != null && NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
