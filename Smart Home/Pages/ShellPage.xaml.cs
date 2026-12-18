using System.Windows;
using System.Windows.Controls;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class ShellPage : Page
    {
        public ShellPage()
        {
            InitializeComponent();
            ApplyRoleVisibility();
            RefreshUser();
        }

        private void ApplyRoleVisibility()
        {
            var visibility = AppSession.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            if (UsersNav != null) UsersNav.Visibility = visibility;
            if (ReferenceNav != null) ReferenceNav.Visibility = visibility;
        }

        private void RefreshUser()
        {
            var user = AppSession.CurrentUser;
            if (user == null)
            {
                UserNameText.Text = "Гость";
                UserRoleText.Text = string.Empty;
                return;
            }

            UserNameText.Text = user.FIO;
            UserRoleText.Text = "(" + user.RoleDisplay + ")";
        }

        private void Open(Page page)
        {
            if (NavigationService != null)
            {
                NavigationService.Navigate(page);
            }
        }

        private void DashboardButton_Click(object sender, RoutedEventArgs e) { Open(new DashboardPage()); }
        private void HomesButton_Click(object sender, RoutedEventArgs e) { Open(new HomesPage()); }
        private void DevicesButton_Click(object sender, RoutedEventArgs e) { Open(new DevicesPage()); }
        private void ScenariosButton_Click(object sender, RoutedEventArgs e) { Open(new ScenariosPage()); }
        private void MonitoringButton_Click(object sender, RoutedEventArgs e) { Open(new MonitoringPage()); }
        private void PaymentsButton_Click(object sender, RoutedEventArgs e) { Open(new PaymentsPage()); }
        private void UsersButton_Click(object sender, RoutedEventArgs e) { Open(new UsersPage()); }
        private void ReferenceButton_Click(object sender, RoutedEventArgs e) { Open(new ReferencePage()); }
        private void ProfileButton_Click(object sender, RoutedEventArgs e) { Open(new ProfilePage()); }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                Window.GetWindow(this),
                "Выйти из учётной записи?",
                "Выход",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            var main = Window.GetWindow(this) as MainWindow;
            if (main != null)
            {
                main.Logout();
            }
        }
    }
}
