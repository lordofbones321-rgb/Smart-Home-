using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Smart_Home;
using SmartHome.Services;

namespace SmartHome.Pages
{
    public partial class DashboardPage : Page
    {
        private sealed class ChartPoint
        {
            public string Label { get; set; }
            public string ValueText { get; set; }
            public double BarHeight { get; set; }
        }

        private sealed class EventRow
        {
            public string Title { get; set; }
            public string Subtitle { get; set; }
            public string TimeText { get; set; }
            public Brush DotBrush { get; set; }
        }

        private sealed class ReadingRow
        {
            public string DeviceName { get; set; }
            public string TimeText { get; set; }
            public string ValueText { get; set; }
        }

        public DashboardPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                List<Home> homes;
                List<Scenario> scenarios;
                List<DeviceEvent> events;
                List<SensorReading> readings;
                List<Payment> payments;
                DateTime now = DateTime.Now;

                using (var db = new SmartHomeDBEntities())
                {
                    homes = SmartHomeService.Homes(db)
                        .Include(h => h.Room.Select(r => r.Device.Select(d => d.DeviceType)))
                        .AsNoTracking()
                        .ToList();

                    scenarios = SmartHomeService.Scenarios(db).AsNoTracking().ToList();

                    events = SmartHomeService.Events(db)
                        .Include(e => e.Device.Room.Home)
                        .Include(e => e.Scenario)
                        .AsNoTracking()
                        .OrderByDescending(e => e.EventDate)
                        .Take(8)
                        .ToList();

                    readings = SmartHomeService.Readings(db)
                        .Include(r => r.Device.Room)
                        .AsNoTracking()
                        .OrderByDescending(r => r.ReadingDate)
                        .Take(6)
                        .ToList();

                    DateTime monthStart = new DateTime(now.Year, now.Month, 1);
                    payments = SmartHomeService.Payments(db)
                        .AsNoTracking()
                        .Where(p => p.Date >= monthStart)
                        .ToList();
                }

                var devices = homes.SelectMany(h => h.Rooms).SelectMany(r => r.Devices).ToList();
                int onlineCount = devices.Count(d => d.IsOnline);
                int activeScenarios = scenarios.Count(s => s.IsActive);
                decimal monthExpense = payments.Sum(p => p.Price);

                // Приветствие и время обновления
                string greeting;
                if (now.Hour < 6) greeting = "Доброй ночи";
                else if (now.Hour < 12) greeting = "Доброе утро";
                else if (now.Hour < 18) greeting = "Добрый день";
                else greeting = "Добрый вечер";

                string firstName = AppSession.CurrentUser == null ? "пользователь" : AppSession.CurrentUser.FirstName;
                GreetingText.Text = greeting + ", " + firstName + "!";
                UpdatedAtText.Text = "Обновлено в " + now.ToString("HH:mm");

                // Карточки
                HomeCountText.Text = homes.Count.ToString("N0");
                HomeHintText.Text = homes.Count == 1 ? "объект под управлением" : "объектов под управлением";

                DeviceCountText.Text = devices.Count.ToString("N0");
                DeviceHintText.Text = onlineCount + " в сети";

                ScenarioCountText.Text = activeScenarios.ToString("N0");
                ScenarioHintText.Text = scenarios.Count == 0
                    ? "сценариев пока нет"
                    : "активных из " + scenarios.Count;

                ExpenseText.Text = monthExpense.ToString("N0") + " ₽";
                ExpenseHintText.Text = "оплачено в этом месяце";

                // Диаграмма мощности
                var onlineDevices = devices.Where(d => d.IsOnline && d.PowerRating.HasValue).ToList();
                decimal totalPower = onlineDevices.Sum(d => d.PowerRating ?? 0m);
                TotalPowerText.Text = totalPower.ToString("N0") + " Вт";

                var groups = onlineDevices
                    .Where(d => d.PowerRating.HasValue && d.PowerRating.Value > 0)
                    .GroupBy(d => d.DeviceType == null ? "Прочее" : d.DeviceType.Name)
                    .Select(g => new { Name = g.Key, Power = g.Sum(x => x.PowerRating ?? 0m) })
                    .OrderByDescending(x => x.Power)
                    .Take(6)
                    .ToList();

                if (groups.Count == 0)
                {
                    ChartItems.ItemsSource = null;
                    ChartItems.Visibility = Visibility.Collapsed;
                    EmptyChartText.Visibility = Visibility.Visible;
                }
                else
                {
                    decimal max = groups.Max(g => g.Power);
                    var points = groups.Select(g => new ChartPoint
                    {
                        Label = g.Name,
                        ValueText = g.Power.ToString("N0"),
                        BarHeight = 6 + (double)(g.Power / max) * 150
                    }).ToList();

                    ChartItems.ItemsSource = points;
                    ChartItems.Visibility = Visibility.Visible;
                    EmptyChartText.Visibility = Visibility.Collapsed;
                }

                // Последние события
                var eventRows = events.Select(e => new EventRow
                {
                    Title = e.EventTypeDisplay,
                    Subtitle = BuildEventSubtitle(e),
                    TimeText = e.EventDate.ToString("dd.MM, HH:mm"),
                    DotBrush = GetEventBrush(e.EventType)
                }).ToList();

                EventsItems.ItemsSource = eventRows;
                EmptyEventsText.Visibility = eventRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                // Последние показания
                var readingRows = readings.Select(r => new ReadingRow
                {
                    DeviceName = r.Device == null ? "Датчик" : r.Device.Name,
                    TimeText = r.ReadingDate.ToString("dd.MM, HH:mm"),
                    ValueText = r.Value.ToString("0.####") + " " + r.Unit
                }).ToList();

                ReadingsItems.ItemsSource = readingRows;
                EmptyReadingsText.Visibility = readingRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private static string BuildEventSubtitle(DeviceEvent item)
        {
            string deviceName = item.Device == null ? "Устройство" : item.Device.Name;
            if (!string.IsNullOrWhiteSpace(item.ScenarioName) && item.ScenarioName != "—")
                deviceName += " · " + item.ScenarioName;
            if (!string.IsNullOrWhiteSpace(item.Description))
                deviceName += " — " + item.Description;
            return deviceName;
        }

        private Brush GetEventBrush(string eventType)
        {
            string key = "AccentBrush";
            switch (eventType)
            {
                case "Alarm": key = "DangerBrush"; break;
                case "ScenarioExecuted": key = "SuccessBrush"; break;
                case "StatusChanged": key = "WarningBrush"; break;
                case "Maintenance": key = "WarningBrush"; break;
                case "Access": key = "InfoBrush"; break;
                case "SensorAlert": key = "AccentBrush"; break;
            }

            var brush = TryFindResource(key) as Brush;
            return brush ?? Brushes.Gray;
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


