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
    public partial class MonitoringPage : Page
    {
        private sealed class FilterItem
        {
            public object Value { get; set; }
            public string Text { get; set; }
        }

        private bool _ready;
        private bool _loadingFilters;
        private List<SensorReading> _allReadings = new List<SensorReading>();
        private List<DeviceEvent> _allEvents = new List<DeviceEvent>();
        private List<Device> _allDevices = new List<Device>();
        private List<Scenario> _allScenarios = new List<Scenario>();

        public MonitoringPage()
        {
            InitializeComponent();
            _ready = true;
            UpdateHeaderActions();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            if (!_ready) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    _allDevices = SmartHomeService.Devices(db)
                        .Include(d => d.Room.Home)
                        .Include(d => d.DeviceType)
                        .AsNoTracking()
                        .OrderBy(d => d.Room.Home.Name)
                        .ThenBy(d => d.Room.Name)
                        .ThenBy(d => d.Name)
                        .ToList();

                    _allReadings = SmartHomeService.Readings(db)
                        .Include(r => r.Device.Room.Home)
                        .Include(r => r.Device.DeviceType)
                        .AsNoTracking()
                        .OrderByDescending(r => r.ReadingDate)
                        .ToList();

                    _allEvents = SmartHomeService.Events(db)
                        .Include(e => e.Device.Room.Home)
                        .Include(e => e.Scenario)
                        .AsNoTracking()
                        .OrderByDescending(e => e.EventDate)
                        .ToList();

                    _allScenarios = SmartHomeService.Scenarios(db)
                        .AsNoTracking()
                        .OrderBy(s => s.Name)
                        .ToList();
                }

                BuildFilters();
                ReadingsTabHeader.Text = "Показания датчиков (" + _allReadings.Count + ")";
                EventsTabHeader.Text = "Журнал событий (" + _allEvents.Count + ")";
            }
            catch (Exception ex)
            {
                _loadingFilters = false;
                Ui.ShowError(this, ex);
            }
        }

        private void BuildFilters()
        {
            object currentReadDevice = GetSelectedValue(ReadingsDeviceFilter);
            object currentEventDevice = GetSelectedValue(EventsDeviceFilter);
            object currentPeriod = GetSelectedValue(PeriodFilter);
            object currentEventType = GetSelectedValue(EventTypeFilter);

            _loadingFilters = true;

            var deviceItems = new List<FilterItem>
            {
                new FilterItem { Value = null, Text = "Все устройства" }
            };
            deviceItems.AddRange(_allDevices.Select(d => new FilterItem
            {
                Value = d.ID,
                Text = d.Room.Home.Name + " · " + d.Room.Name + " · " + d.Name
            }));

            ReadingsDeviceFilter.ItemsSource = deviceItems;
            ReadingsDeviceFilter.SelectedItem =
                deviceItems.FirstOrDefault(i => Equals(i.Value, currentReadDevice)) ?? deviceItems.First();

            EventsDeviceFilter.ItemsSource = deviceItems.ToList();
            EventsDeviceFilter.SelectedItem =
                EventsDeviceFilter.Items.Cast<FilterItem>().FirstOrDefault(i => Equals(i.Value, currentEventDevice))
                ?? EventsDeviceFilter.Items.Cast<FilterItem>().First();

            var periodItems = new List<FilterItem>
            {
                new FilterItem { Value = "all", Text = "За всё время" },
                new FilterItem { Value = "24h", Text = "За 24 часа" },
                new FilterItem { Value = "7d", Text = "За 7 дней" },
                new FilterItem { Value = "30d", Text = "За 30 дней" }
            };
            PeriodFilter.ItemsSource = periodItems;
            PeriodFilter.SelectedItem =
                periodItems.FirstOrDefault(i => Equals(i.Value, currentPeriod)) ?? periodItems.First();

            var typeItems = new List<FilterItem>
            {
                new FilterItem { Value = null, Text = "Все события" },
                new FilterItem { Value = "StatusChanged", Text = "Статус изменён" },
                new FilterItem { Value = "ScenarioExecuted", Text = "Сценарий выполнен" },
                new FilterItem { Value = "SensorAlert", Text = "Показание датчика" },
                new FilterItem { Value = "Alarm", Text = "Тревога" },
                new FilterItem { Value = "Access", Text = "Доступ" },
                new FilterItem { Value = "Manual", Text = "Ручное событие" },
                new FilterItem { Value = "Maintenance", Text = "Обслуживание" }
            };
            foreach (string eventType in _allEvents.Select(e => e.EventType).Distinct())
            {
                if (string.IsNullOrEmpty(eventType)) continue;
                if (typeItems.Any(i => Equals(i.Value, eventType))) continue;
                typeItems.Add(new FilterItem { Value = eventType, Text = eventType });
            }
            EventTypeFilter.ItemsSource = typeItems;
            EventTypeFilter.SelectedItem =
                typeItems.FirstOrDefault(i => Equals(i.Value, currentEventType)) ?? typeItems.First();

            _loadingFilters = false;
            ApplyReadingFilters();
            ApplyEventFilters();
            UpdateHeaderActions();
        }

        private static object GetSelectedValue(ComboBox combo)
        {
            var item = combo.SelectedItem as FilterItem;
            return item == null ? null : item.Value;
        }

        private void ApplyReadingFilters()
        {
            if (!_ready || _loadingFilters) return;

            IEnumerable<SensorReading> filtered = _allReadings;

            object deviceValue = GetSelectedValue(ReadingsDeviceFilter);
            if (deviceValue != null)
            {
                int deviceId = Convert.ToInt32(deviceValue);
                filtered = filtered.Where(r => r.DeviceID == deviceId);
            }

            string period = GetSelectedValue(PeriodFilter) as string;
            DateTime now = DateTime.Now;
            if (period == "24h") filtered = filtered.Where(r => r.ReadingDate >= now.AddHours(-24));
            else if (period == "7d") filtered = filtered.Where(r => r.ReadingDate >= now.AddDays(-7));
            else if (period == "30d") filtered = filtered.Where(r => r.ReadingDate >= now.AddDays(-30));

            var list = filtered.ToList();
            ReadingsGrid.ItemsSource = list;
            ReadingsCountText.Text = "Показано " + list.Count + " из " + _allReadings.Count;

            if (list.Count == 0)
            {
                EmptyReadingsText.Text = _allReadings.Count == 0
                    ? "Показаний пока нет. Нажмите «Добавить показание», чтобы внести первое измерение."
                    : "По выбранным условиям показаний не найдено.";
                EmptyReadingsText.Visibility = Visibility.Visible;
            }
            else
            {
                EmptyReadingsText.Visibility = Visibility.Collapsed;
            }

            UpdateHeaderActions();
        }

        private void ApplyEventFilters()
        {
            if (!_ready || _loadingFilters) return;

            IEnumerable<DeviceEvent> filtered = _allEvents;

            object deviceValue = GetSelectedValue(EventsDeviceFilter);
            if (deviceValue != null)
            {
                int deviceId = Convert.ToInt32(deviceValue);
                filtered = filtered.Where(e => e.DeviceID == deviceId);
            }

            string eventType = GetSelectedValue(EventTypeFilter) as string;
            if (!string.IsNullOrEmpty(eventType))
            {
                filtered = filtered.Where(e => string.Equals(e.EventType, eventType, StringComparison.OrdinalIgnoreCase));
            }

            var list = filtered.ToList();
            EventsGrid.ItemsSource = list;
            EventsCountText.Text = "Показано " + list.Count + " из " + _allEvents.Count;

            if (list.Count == 0)
            {
                EmptyEventsText.Text = _allEvents.Count == 0
                    ? "Событий пока нет. Нажмите «Добавить событие», чтобы сделать первую запись в журнале."
                    : "По выбранным условиям событий не найдено.";
                EmptyEventsText.Visibility = Visibility.Visible;
            }
            else
            {
                EmptyEventsText.Visibility = Visibility.Collapsed;
            }

            UpdateHeaderActions();
        }

        private void ReadingsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateHeaderActions();
        }

        private void EventsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateHeaderActions();
        }

        private void ReadingFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyReadingFilters();
        }

        private void EventFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyEventFilters();
        }

        private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            UpdateHeaderActions();
        }

        private void UpdateHeaderActions()
        {
            if (!_ready || AddButton == null) return;

            bool readingsTab = MonitoringTabs.SelectedIndex == 0;
            AddButton.Content = readingsTab ? "Добавить показание" : "Добавить событие";

            bool hasSelected = readingsTab
                ? ReadingsGrid.SelectedItem is SensorReading
                : EventsGrid.SelectedItem is DeviceEvent;

            EditButton.IsEnabled = hasSelected;
            DeleteButton.IsEnabled = hasSelected;
        }

        private List<FormField> BuildReadingFields(SensorReading existing)
        {
            var deviceOptions = _allDevices
                .Select(d => new FormOption(d.ID, d.Room.Home.Name + " · " + d.Room.Name + " · " + d.Name))
                .ToList();

            var units = new List<FormOption>
            {
                new FormOption("°C", "°C"),
                new FormOption("%", "%"),
                new FormOption("Вт", "Вт"),
                new FormOption("кВт·ч", "кВт·ч"),
                new FormOption("л/мин", "л/мин"),
                new FormOption("ppm", "ppm"),
                new FormOption("В", "В"),
                new FormOption("Лк", "Лк")
            };
            if (existing != null && !units.Any(u => Equals(u.Value, existing.Unit)))
                units.Add(new FormOption(existing.Unit, existing.Unit));

            return new List<FormField>
            {
                FormField.Combo("DeviceID", "Устройство", deviceOptions,
                    existing == null ? null : (object)existing.DeviceID, true),
                FormField.DateTime("ReadingDate", "Дата и время измерения",
                    existing == null ? (DateTime?)DateTime.Now : existing.ReadingDate, true),
                FormField.Decimal("Value", "Значение",
                    existing == null ? null : (object)existing.Value, true,
                    -1000000, 1000000, "Например, 22,4"),
                FormField.Combo("Unit", "Единица измерения", units,
                    existing == null ? "°C" : (object)existing.Unit, true)
            };
        }

        private List<FormField> BuildEventFields(DeviceEvent existing)
        {
            var deviceOptions = _allDevices
                .Select(d => new FormOption(d.ID, d.Room.Home.Name + " · " + d.Room.Name + " · " + d.Name))
                .ToList();

            var typeOptions = new List<FormOption>
            {
                new FormOption("Manual", "Ручное событие"),
                new FormOption("StatusChanged", "Статус изменён"),
                new FormOption("ScenarioExecuted", "Сценарий выполнен"),
                new FormOption("SensorAlert", "Показание датчика"),
                new FormOption("Alarm", "Тревога"),
                new FormOption("Access", "Доступ"),
                new FormOption("Maintenance", "Обслуживание")
            };
            if (existing != null && !typeOptions.Any(t => Equals(t.Value, existing.EventType)))
                typeOptions.Add(new FormOption(existing.EventType, existing.EventType));

            var scenarioOptions = new List<FormOption> { new FormOption(null, "Без сценария") };
            scenarioOptions.AddRange(_allScenarios.Select(s => new FormOption(s.ID, s.Name)));

            return new List<FormField>
            {
                FormField.DateTime("EventDate", "Дата и время события",
                    existing == null ? (DateTime?)DateTime.Now : existing.EventDate, true),
                FormField.Combo("DeviceID", "Устройство", deviceOptions,
                    existing == null ? null : (object)existing.DeviceID, true),
                FormField.Combo("EventType", "Тип события", typeOptions,
                    existing == null ? "Manual" : (object)existing.EventType, true),
                FormField.Combo("ScenarioID", "Сценарий", scenarioOptions,
                    existing == null ? null : (object)existing.ScenarioID, false),
                FormField.Text("Description", "Описание", existing == null ? null : existing.Description,
                    false, 255, "Что произошло"),
                FormField.Text("OldValue", "Прежнее значение", existing == null ? null : existing.OldValue,
                    false, 100, "Например, Offline"),
                FormField.Text("NewValue", "Новое значение", existing == null ? null : existing.NewValue,
                    false, 100, "Например, Online")
            };
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (MonitoringTabs.SelectedIndex == 0) AddReading();
            else AddEvent();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (MonitoringTabs.SelectedIndex == 0) EditSelectedReading();
            else EditSelectedEvent();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (MonitoringTabs.SelectedIndex == 0) DeleteSelectedReading();
            else DeleteSelectedEvent();
        }

        private void AddReading()
        {
            if (_allDevices.Count == 0)
            {
                Ui.Warn(this, "Сначала добавьте устройство в разделе «Устройства».");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Новое показание",
                "Внесите результат измерения датчика", BuildReadingFields(null));
            if (values == null) return;

            SaveReading(null, values);
        }

        private void ReadingsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(ReadingsGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            ReadingsGrid.SelectedItem = row.Item;
            EditSelectedReading();
        }

        private void EditSelectedReading()
        {
            var reading = ReadingsGrid.SelectedItem as SensorReading;
            if (reading == null)
            {
                Ui.Warn(this, "Выберите показание в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить показание",
                reading.Device == null ? null : reading.Device.Name, BuildReadingFields(reading));
            if (values == null) return;

            SaveReading(reading.ID, values);
        }

        private void SaveReading(int? readingId, Dictionary<string, object> values)
        {
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    SensorReading reading;
                    if (readingId.HasValue)
                    {
                        reading = db.SensorReadings.Find(readingId.Value);
                        if (reading == null)
                        {
                            Ui.Warn(this, "Показание не найдено. Возможно, оно уже было удалено.");
                            LoadData();
                            return;
                        }
                    }
                    else
                    {
                        reading = new SensorReading();
                        db.SensorReadings.Add(reading);
                    }

                    reading.DeviceID = ValueHelper.Int(values["DeviceID"]);
                    reading.ReadingDate = ValueHelper.DateTime(values["ReadingDate"]);
                    reading.Value = ValueHelper.Decimal(values["Value"]);
                    reading.Unit = ValueHelper.Str(values["Unit"]);
                    db.SaveChanges();
                }

                LoadData();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteSelectedReading()
        {
            var reading = ReadingsGrid.SelectedItem as SensorReading;
            if (reading == null)
            {
                Ui.Warn(this, "Выберите показание в таблице.");
                return;
            }

            if (!Ui.Confirm(this, "Удалить показание от " + reading.ReadingDate.ToString("dd.MM.yyyy HH:mm") + "?", "Удаление показания"))
                return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.SensorReadings.Find(reading.ID);
                    if (item != null)
                    {
                        db.SensorReadings.Remove(item);
                        db.SaveChanges();
                    }
                }
                LoadData();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void AddEvent()
        {
            if (_allDevices.Count == 0)
            {
                Ui.Warn(this, "Сначала добавьте устройство в разделе «Устройства».");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Новое событие",
                "Добавьте запись в журнал устройства", BuildEventFields(null));
            if (values == null) return;

            SaveEvent(null, values);
        }

        private void EventsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(EventsGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            EventsGrid.SelectedItem = row.Item;
            EditSelectedEvent();
        }

        private void EditSelectedEvent()
        {
            var item = EventsGrid.SelectedItem as DeviceEvent;
            if (item == null)
            {
                Ui.Warn(this, "Выберите событие в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить событие",
                item.Device == null ? null : item.Device.Name, BuildEventFields(item));
            if (values == null) return;

            SaveEvent(item.ID, values);
        }

        private void SaveEvent(int? eventId, Dictionary<string, object> values)
        {
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    DeviceEvent item;
                    if (eventId.HasValue)
                    {
                        item = db.DeviceEvents.Find(eventId.Value);
                        if (item == null)
                        {
                            Ui.Warn(this, "Событие не найдено. Возможно, оно уже было удалено.");
                            LoadData();
                            return;
                        }
                    }
                    else
                    {
                        item = new DeviceEvent();
                        db.DeviceEvents.Add(item);
                    }

                    item.EventDate = ValueHelper.DateTime(values["EventDate"]);
                    item.DeviceID = ValueHelper.Int(values["DeviceID"]);
                    item.EventType = ValueHelper.Str(values["EventType"]);
                    item.ScenarioID = ValueHelper.NullableInt(values["ScenarioID"]);
                    item.Description = ValueHelper.Str(values["Description"]);
                    item.OldValue = ValueHelper.Str(values["OldValue"]);
                    item.NewValue = ValueHelper.Str(values["NewValue"]);
                    db.SaveChanges();
                }

                LoadData();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteSelectedEvent()
        {
            var item = EventsGrid.SelectedItem as DeviceEvent;
            if (item == null)
            {
                Ui.Warn(this, "Выберите событие в таблице.");
                return;
            }

            if (!Ui.Confirm(this, "Удалить событие «" + item.EventTypeDisplay + "» от " +
                                   item.EventDate.ToString("dd.MM.yyyy HH:mm") + "?", "Удаление события"))
                return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var entity = db.DeviceEvents.Find(item.ID);
                    if (entity != null)
                    {
                        db.DeviceEvents.Remove(entity);
                        db.SaveChanges();
                    }
                }
                LoadData();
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


