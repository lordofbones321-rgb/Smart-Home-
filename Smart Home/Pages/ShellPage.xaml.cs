using System.Windows;
using System.Windows.Controls;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class ShellPage : Page
    {
        private bool _ready;
        private bool _subscribed;

        public ShellPage()
        {
            InitializeComponent();

            ApplyRoleVisibility();
            RefreshUser();

            _ready = true;
            DashboardNav.IsChecked = true;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_subscribed)
            {
                AppSession.UserChanged += OnUserChanged;
                _subscribed = true;
            }

            RefreshUser();
            ApplyRoleVisibility();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_subscribed)
            {
                AppSession.UserChanged -= OnUserChanged;
                _subscribed = false;
            }
        }

        private void OnUserChanged()
        {
            RefreshUser();
            ApplyRoleVisibility();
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
                AvatarText.Text = "?";
                UserNameText.Text = "Гость";
                UserRoleText.Text = string.Empty;
                return;
            }

            AvatarText.Text = user.Initials;
            UserNameText.Text = user.FIO;
            UserNameText.ToolTip = user.FIO;
            UserRoleText.Text = user.RoleDisplay;
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready || ContentFrame == null) return;

            var radio = sender as RadioButton;
            if (radio == null) return;

            Page page;
            if (radio == DashboardNav) page = new DashboardPage();
            else if (radio == HomesNav) page = new HomesPage();
            else if (radio == DevicesNav) page = new DevicesPage();
            else if (radio == ScenariosNav) page = new ScenariosPage();
            else if (radio == MonitoringNav) page = new MonitoringPage();
            else if (radio == PaymentsNav) page = new PaymentsPage();
            else if (radio == UsersNav) page = new UsersPage();
            else if (radio == ReferenceNav) page = new ReferencePage();
            else if (radio == ProfileNav) page = new ProfilePage();
            else page = new DashboardPage();

            ContentFrame.Navigate(page);
        }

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
