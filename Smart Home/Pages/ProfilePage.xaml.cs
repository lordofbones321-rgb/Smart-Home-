using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartHome.Dialogs;
using SmartHome.Models;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class ProfilePage : Page
    {
        public ProfilePage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProfile();
        }

        private void LoadProfile()
        {
            if (AppSession.CurrentUser == null) return;

            try
            {
                User user;
                int homesCount;
                int devicesCount;
                int scenariosCount;
                int paymentsCount;

                using (var db = new SmartHomeEntities())
                {
                    user = db.Users.AsNoTracking().FirstOrDefault(u => u.ID == AppSession.CurrentUser.ID);
                    if (user == null) return;

                    homesCount = SmartHomeService.Homes(db).Count();
                    devicesCount = SmartHomeService.Devices(db).Count();
                    scenariosCount = SmartHomeService.Scenarios(db).Count();
                    paymentsCount = SmartHomeService.Payments(db).Count();
                }

                ProfileInitials.Text = user.Initials;
                ProfileName.Text = user.FIO;
                ProfileLogin.Text = "@" + user.Login;
                RoleBadge.Tag = user.Role;
                RoleBadgeText.Tag = user.Role;
                RoleBadgeText.Text = user.RoleDisplay;

                FioValueText.Text = user.FIO;
                LoginValueText.Text = user.Login;
                RoleValueText.Text = user.RoleDisplay;

                HomesCountText.Text = homesCount.ToString("N0");
                DevicesCountText.Text = devicesCount.ToString("N0");
                ScenariosCountText.Text = scenariosCount.ToString("N0");
                PaymentsCountText.Text = paymentsCount.ToString("N0");

                AccessText.Text = user.IsAdmin
                    ? "Роль «Администратор» даёт полный доступ: все дома, устройства, сценарии, платежи, пользователи и справочники."
                    : "Вы видите и редактируете только собственные дома, помещения, устройства, сценарии, показания и платежи. Справочники и пользователи доступны только администратору.";
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.CurrentUser == null) return;

            var values = FormDialog.Show(Ui.Owner(this), "Редактировать профиль",
                "Измените ФИО или логин для входа",
                new List<FormField>
                {
                    FormField.Text("FIO", "ФИО", AppSession.CurrentUser.FIO, true, 150,
                        "Например, Иванова Мария Сергеевна"),
                    FormField.Text("Login", "Логин", AppSession.CurrentUser.Login, true, 100,
                        "Например, ivanova")
                });
            if (values == null) return;

            string fio = ValueHelper.Str(values["FIO"]);
            string login = ValueHelper.Str(values["Login"]);

            if (fio.Length < 5)
            {
                Ui.Warn(this, "Укажите ФИО полностью.");
                return;
            }
            if (login.Length < 3)
            {
                Ui.Warn(this, "Логин должен содержать не менее 3 символов.");
                return;
            }

            try
            {
                int currentId = AppSession.CurrentUser.ID;
                using (var db = new SmartHomeEntities())
                {
                    if (db.Users.Any(u => u.Login == login && u.ID != currentId))
                    {
                        Ui.Warn(this, "Пользователь с логином «" + login + "» уже существует.");
                        return;
                    }

                    var user = db.Users.Find(currentId);
                    if (user == null)
                    {
                        Ui.Warn(this, "Учётная запись не найдена.");
                        return;
                    }

                    user.FIO = fio;
                    user.Login = login;
                    db.SaveChanges();
                }

                AppSession.CurrentUser.FIO = fio;
                AppSession.CurrentUser.Login = login;
                AppSession.NotifyUserUpdated();

                LoadProfile();
                Ui.Info(this, "Данные профиля сохранены.", "Профиль");
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.CurrentUser == null) return;

            var values = FormDialog.Show(Ui.Owner(this), "Смена пароля",
                "Введите текущий пароль и придумайте новый",
                new List<FormField>
                {
                    FormField.Password("CurrentPassword", "Текущий пароль", true),
                    FormField.Password("NewPassword", "Новый пароль", true, 128, "Не менее 5 символов."),
                    FormField.Password("ConfirmPassword", "Повторите новый пароль", true)
                });
            if (values == null) return;

            string currentPassword = ValueHelper.Str(values["CurrentPassword"]);
            string newPassword = ValueHelper.Str(values["NewPassword"]);
            string confirmPassword = ValueHelper.Str(values["ConfirmPassword"]);

            if (newPassword.Length < 5)
            {
                Ui.Warn(this, "Новый пароль должен содержать не менее 5 символов.");
                return;
            }
            if (newPassword != confirmPassword)
            {
                Ui.Warn(this, "Новый пароль и его подтверждение не совпадают.");
                return;
            }
            if (newPassword == currentPassword)
            {
                Ui.Warn(this, "Новый пароль должен отличаться от текущего.");
                return;
            }

            try
            {
                int currentId = AppSession.CurrentUser.ID;
                using (var db = new SmartHomeEntities())
                {
                    var user = db.Users.Find(currentId);
                    if (user == null)
                    {
                        Ui.Warn(this, "Учётная запись не найдена.");
                        return;
                    }

                    if (!string.Equals(user.Password, PasswordHasher.Hash(currentPassword), StringComparison.OrdinalIgnoreCase))
                    {
                        Ui.Warn(this, "Текущий пароль введён неверно.");
                        return;
                    }

                    string hash = PasswordHasher.Hash(newPassword);
                    user.Password = hash;
                    db.SaveChanges();
                    AppSession.CurrentUser.Password = hash;
                }

                Ui.Info(this, "Пароль успешно изменён.", "Безопасность");
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }
    }
}
