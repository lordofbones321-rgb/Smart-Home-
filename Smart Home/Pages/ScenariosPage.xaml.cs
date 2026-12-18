using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartHome.Dialogs;
using Smart_Home;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class ScenariosPage : Page
    {
        public ScenariosPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadScenarios();
        }

        private void LoadScenarios()
        {
            try
            {
                List<Scenario> scenarios;
                using (var db = new SmartHomeDBEntities())
                {
                    scenarios = SmartHomeService.Scenarios(db)
                        .Include(s => s.User)
                        .AsNoTracking()
                        .OrderByDescending(s => s.IsActive)
                        .ThenBy(s => s.Name)
                        .ToList();
                }

                ScenariosItems.ItemsSource = scenarios;
                bool hasItems = scenarios.Count > 0;
                ScenariosItems.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
                EmptyPanel.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;

                if (!hasItems)
                {
                    SummaryText.Text = "Автоматизация действий устройств по расписанию, датчикам или команде пользователя";
                }
                else
                {
                    int active = scenarios.Count(s => s.IsActive);
                    SummaryText.Text = scenarios.Count + " " +
                        TextUtil.Plural(scenarios.Count, "сценарий", "сценария", "сценариев") +
                        " · " + active + " " + TextUtil.Plural(active, "активный", "активных", "активных") +
                        " · запуск создаёт события в журнале";
                }
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private List<FormField> BuildScenarioFields(Scenario existing)
        {
            var fields = new List<FormField>();

            if (AppSession.IsAdmin)
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var owners = db.Users.OrderBy(u => u.FIO)
                        .Select(u => new FormOption(u.ID, u.FIO + " (" + u.Login + ")"))
                        .ToList();
                    fields.Add(FormField.Combo("UserID", "Владелец", owners,
                        existing == null ? null : (object)existing.UserID, true));
                }
            }

            var triggerOptions = new List<FormOption>
            {
                new FormOption("Time", "По времени"),
                new FormOption("Sensor", "По датчику"),
                new FormOption("Manual", "Вручную")
            };

            fields.Add(FormField.Text("Name", "Название", existing == null ? null : existing.Name, true, 100,
                "Например, «Доброе утро»"));
            fields.Add(FormField.Multiline("Description", "Описание",
                existing == null ? null : existing.Description, false, 500,
                "Что делает сценарий", height: 74));
            fields.Add(FormField.Combo("TriggerType", "Тип запуска", triggerOptions,
                existing == null ? "Time" : (object)existing.TriggerType, true));
            fields.Add(FormField.Text("TriggerValue", "Условие / время", existing == null ? null : existing.TriggerValue,
                false, 100, "Например, 07:00 или «Протечка воды»"));
            fields.Add(FormField.Bool("IsActive", "Активность", existing == null || existing.IsActive,
                "Сценарий активен"));
            return fields;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var values = FormDialog.Show(Ui.Owner(this), "Новый сценарий",
                "Опишите, когда и как должен срабатывать сценарий", BuildScenarioFields(null));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    db.Scenarios.Add(new Scenario
                    {
                        UserID = AppSession.IsAdmin ? ValueHelper.Int(values["UserID"]) : SmartHomeService.RequireUserId(),
                        Name = ValueHelper.Str(values["Name"]),
                        Description = ValueHelper.Str(values["Description"]),
                        TriggerType = ValueHelper.Str(values["TriggerType"]),
                        TriggerValue = ValueHelper.Str(values["TriggerValue"]),
                        IsActive = ValueHelper.Bool(values["IsActive"]),
                        CreatedDate = DateTime.Now
                    });
                    db.SaveChanges();
                }
                LoadScenarios();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var scenario = (sender as FrameworkElement) == null
                ? null
                : (sender as FrameworkElement).DataContext as Scenario;
            if (scenario == null) return;

            var values = FormDialog.Show(Ui.Owner(this), "Изменить сценарий",
                scenario.Name, BuildScenarioFields(scenario));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Scenarios.Find(scenario.ID);
                    if (item == null)
                    {
                        Ui.Warn(this, "Сценарий не найден. Возможно, он уже был удалён.");
                    }
                    else
                    {
                        if (AppSession.IsAdmin) item.UserID = ValueHelper.Int(values["UserID"]);
                        item.Name = ValueHelper.Str(values["Name"]);
                        item.Description = ValueHelper.Str(values["Description"]);
                        item.TriggerType = ValueHelper.Str(values["TriggerType"]);
                        item.TriggerValue = ValueHelper.Str(values["TriggerValue"]);
                        item.IsActive = ValueHelper.Bool(values["IsActive"]);
                        db.SaveChanges();
                    }
                }
                LoadScenarios();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var scenario = (sender as FrameworkElement) == null
                ? null
                : (sender as FrameworkElement).DataContext as Scenario;
            if (scenario == null) return;

            if (!Ui.Confirm(this,
                    "Удалить сценарий «" + scenario.Name + "»?\n\nСвязанные события останутся в журнале, но потеряют привязку к сценарию.",
                    "Удаление сценария"))
                return;

            try
            {
                SmartHomeService.DeleteScenario(scenario.ID);
                LoadScenarios();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void RunButton_Click(object sender, RoutedEventArgs e)
        {
            var scenario = (sender as FrameworkElement) == null
                ? null
                : (sender as FrameworkElement).DataContext as Scenario;
            if (scenario == null) return;

            if (!scenario.IsActive)
            {
                Ui.Warn(this, "Сценарий выключен. Включите его переключателем и попробуйте снова.");
                return;
            }

            try
            {
                int count = SmartHomeService.ExecuteScenario(scenario.ID);
                Ui.Info(this,
                    "Сценарий «" + scenario.Name + "» выполнен.\nСоздано событий: " + count + ".",
                    "Сценарий запущен");
                LoadScenarios();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void ActiveToggle_Click(object sender, RoutedEventArgs e)
        {
            var checkBox = sender as CheckBox;
            var scenario = checkBox == null ? null : checkBox.DataContext as Scenario;
            if (scenario == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Scenarios.Find(scenario.ID);
                    if (item == null)
                    {
                        Ui.Warn(this, "Сценарий не найден. Возможно, он уже был удалён.");
                        LoadScenarios();
                        return;
                    }
                    item.IsActive = !item.IsActive;
                    db.SaveChanges();
                }
                LoadScenarios();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
                LoadScenarios();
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


