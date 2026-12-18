using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartHome.Dialogs;
using Smart_Home;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class UsersPage : Page
    {
        private sealed class FilterItem
        {
            public object Value { get; set; }
            public string Text { get; set; }
        }

        private bool _ready;
        private List<User> _allUsers = new List<User>();

        public UsersPage()
        {
            InitializeComponent();
            _ready = true;
            UpdateActionButtons();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (!AppSession.IsAdmin)
            {
                Ui.Warn(this, "Раздел «Пользователи» доступен только администратору.");
                return;
            }
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    _allUsers = db.Users
                        .Include(u => u.Home)
                        .Include(u => u.Scenario)
                        .Include(u => u.Payment)
                        .AsNoTracking()
                        .OrderBy(u => u.FIO)
                        .ToList();
                }

                object currentRole = GetSelectedValue(RoleFilter);
                _ready = false;
                var roleItems = new List<FilterItem>
                {
                    new FilterItem { Value = null, Text = "Все роли" },
                    new FilterItem { Value = "Admin", Text = "Администраторы" },
                    new FilterItem { Value = "User", Text = "Владельцы" }
                };
                RoleFilter.ItemsSource = roleItems;
                RoleFilter.SelectedItem = roleItems.FirstOrDefault(i => Equals(i.Value, currentRole)) ?? roleItems.First();
                _ready = true;

                int admins = _allUsers.Count(u => u.Role == "Admin");
                int owners = _allUsers.Count(u => u.Role != "Admin");
                SummaryText.Text = _allUsers.Count + " " +
                    TextUtil.Plural(_allUsers.Count, "учётная запись", "учётные записи", "учётных записей") +
                    " · " + admins + " " + TextUtil.Plural(admins, "администратор", "администратора", "администраторов") +
                    " · " + owners + " " + TextUtil.Plural(owners, "владелец", "владельца", "владельцев");

                ApplyFilters();
            }
            catch (Exception ex)
            {
                _ready = true;
                Ui.ShowError(this, ex);
            }
        }

        private void ApplyFilters()
        {
            if (!_ready) return;

            IEnumerable<User> filtered = _allUsers;

            string search = (SearchBox.Text ?? string.Empty).Trim();
            if (search.Length > 0)
            {
                filtered = filtered.Where(u =>
                    Contains(u.FIO, search) ||
                    Contains(u.Login, search) ||
                    Contains(u.RoleDisplay, search));
            }

            string role = GetSelectedValue(RoleFilter) as string;
            if (!string.IsNullOrEmpty(role))
            {
                filtered = filtered.Where(u => string.Equals(u.Role, role, StringComparison.OrdinalIgnoreCase));
            }

            var list = filtered.ToList();
            UsersGrid.ItemsSource = list;
            CountText.Text = "Показано " + list.Count + " из " + _allUsers.Count;
            EmptyUsersText.Text = _allUsers.Count == 0
                ? "Пользователей пока нет."
                : "По выбранным условиям пользователи не найдены.";
            EmptyUsersText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateActionButtons();
        }

        private static bool Contains(string source, string search)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static object GetSelectedValue(ComboBox combo)
        {
            var item = combo.SelectedItem as FilterItem;
            return item == null ? null : item.Value;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void RoleFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void UpdateActionButtons()
        {
            bool hasSelected = UsersGrid != null && UsersGrid.SelectedItem is User;
            if (EditButton != null) EditButton.IsEnabled = hasSelected;
            if (DeleteButton != null)
            {
                var selected = UsersGrid == null ? null : UsersGrid.SelectedItem as User;
                DeleteButton.IsEnabled = hasSelected && (AppSession.CurrentUser == null || selected.ID != AppSession.CurrentUser.ID);
            }
        }

        private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateActionButtons();
        }

        private void UsersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(UsersGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            UsersGrid.SelectedItem = row.Item;
            EditSelectedUser();
        }

        private List<FormField> BuildUserFields(User existing)
        {
            bool isNew = existing == null;
            bool isSelf = !isNew && AppSession.CurrentUser != null && existing.ID == AppSession.CurrentUser.ID;

            var fields = new List<FormField>
            {
                FormField.Text("Login", "Логин", existing == null ? null : existing.Login, true, 100,
                    "Например, ivanov"),
                FormField.Text("FIO", "ФИО", existing == null ? null : existing.FIO, true, 150,
                    "Например, Иванов Иван Иванович")
            };

            if (!isSelf)
            {
                var roleOptions = new List<FormOption>
                {
                    new FormOption("User", "Владелец"),
                    new FormOption("Admin", "Администратор")
                };
                fields.Add(FormField.Combo("Role", "Роль", roleOptions,
                    isNew ? "User" : (object)existing.Role, true));
            }

            fields.Add(FormField.Password("Password", "Пароль", isNew, 128,
                isNew ? "Не менее 5 символов." : "Оставьте пустым, чтобы не менять пароль."));

            return fields;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var values = FormDialog.Show(Ui.Owner(this), "Новый пользователь",
                "Создайте учётную запись и задайте её роль", BuildUserFields(null));
            if (values == null) return;

            SaveUser(null, values);
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedUser();
        }

        private void EditSelectedUser()
        {
            var user = UsersGrid.SelectedItem as User;
            if (user == null)
            {
                Ui.Warn(this, "Выберите пользователя в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить пользователя",
                user.FIO, BuildUserFields(user));
            if (values == null) return;

            SaveUser(user.ID, values);
        }

        private void SaveUser(int? userId, Dictionary<string, object> values)
        {
            bool isNew = !userId.HasValue;
            string login = ValueHelper.Str(values["Login"]);
            string fio = ValueHelper.Str(values["FIO"]);
            string password = values.ContainsKey("Password") ? ValueHelper.Str(values["Password"]) : null;
            string role = values.ContainsKey("Role") ? ValueHelper.Str(values["Role"]) : null;

            if (login.Length < 3)
            {
                Ui.Warn(this, "Логин должен содержать не менее 3 символов.");
                return;
            }
            if (fio.Length < 5)
            {
                Ui.Warn(this, "Укажите ФИО полностью.");
                return;
            }
            if (isNew && (string.IsNullOrEmpty(password) || password.Length < 5))
            {
                Ui.Warn(this, "Пароль должен содержать не менее 5 символов.");
                return;
            }
            if (!isNew && !string.IsNullOrEmpty(password) && password.Length < 5)
            {
                Ui.Warn(this, "Новый пароль должен содержать не менее 5 символов.");
                return;
            }

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    if (db.Users.Any(u => u.Login == login && u.ID != (userId ?? 0)))
                    {
                        Ui.Warn(this, "Пользователь с логином «" + login + "» уже существует.");
                        return;
                    }

                    User user;
                    if (isNew)
                    {
                        user = new User { Photo = null };
                        db.Users.Add(user);
                    }
                    else
                    {
                        user = db.Users.Find(userId.Value);
                        if (user == null)
                        {
                            Ui.Warn(this, "Пользователь не найден. Возможно, он уже был удалён.");
                            LoadUsers();
                            return;
                        }
                    }

                    user.Login = login;
                    user.FIO = fio;
                    if (!string.IsNullOrEmpty(role)) user.Role = role;
                    if (!string.IsNullOrEmpty(password)) user.Password = PasswordHasher.Hash(password);

                    db.SaveChanges();

                    // Если администратор изменил собственную карточку, обновляем сессию.
                    if (!isNew && AppSession.CurrentUser != null && AppSession.CurrentUser.ID == user.ID)
                    {
                        AppSession.CurrentUser.Login = user.Login;
                        AppSession.CurrentUser.FIO = user.FIO;
                        AppSession.CurrentUser.Password = user.Password;
                        AppSession.NotifyUserUpdated();
                    }
                }

                LoadUsers();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var user = UsersGrid.SelectedItem as User;
            if (user == null)
            {
                Ui.Warn(this, "Выберите пользователя в таблице.");
                return;
            }
            if (AppSession.CurrentUser != null && user.ID == AppSession.CurrentUser.ID)
            {
                Ui.Warn(this, "Нельзя удалить собственную учётную запись.");
                return;
            }

            string message = "Удалить пользователя «" + user.FIO + "» (" + user.Login + ")?";
            if (user.Homes.Count > 0 || user.Scenarios.Count > 0 || user.Payments.Count > 0)
            {
                message += "\n\nБудут удалены его дома (" + user.Homes.Count + "), сценарии (" + user.Scenarios.Count +
                           ") и платежи (" + user.Payments.Count + "), а также связанные устройства, показания и события.";
            }

            if (!Ui.Confirm(this, message, "Удаление пользователя")) return;

            try
            {
                SmartHomeService.DeleteUser(user.ID);
                LoadUsers();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            var main = Window.GetWindow(this) as MainWindow;
            if (main != null)
            {
                main.ShowShell();
            }
        }
    }
}


