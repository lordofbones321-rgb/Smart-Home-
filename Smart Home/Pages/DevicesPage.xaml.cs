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
    public partial class DevicesPage : Page
    {
        private sealed class FilterItem
        {
            public object Value { get; set; }
            public string Text { get; set; }
        }

        private bool _ready;
        private bool _loadingFilters;
        private List<Device> _allDevices = new List<Device>();
        private List<Room> _allRooms = new List<Room>();
        private List<DeviceType> _allTypes = new List<DeviceType>();

        public DevicesPage()
        {
            InitializeComponent();
            _ready = true;
            UpdateActionButtons();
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
                        .OrderBy(d => d.Name)
                        .ToList();

                    _allRooms = SmartHomeService.Rooms(db)
                        .Include(r => r.Home)
                        .AsNoTracking()
                        .OrderBy(r => r.Home.Name)
                        .ThenBy(r => r.Name)
                        .ToList();

                    _allTypes = db.DeviceTypes.AsNoTracking().OrderBy(t => t.Name).ToList();
                }

                var currentRoom = GetSelectedValue(RoomFilter);
                var currentStatus = GetSelectedValue(StatusFilter) as string;

                _loadingFilters = true;

                var roomItems = new List<FilterItem> { new FilterItem { Value = null, Text = "Все помещения" } };
                roomItems.AddRange(_allRooms.Select(r => new FilterItem
                {
                    Value = r.ID,
                    Text = r.Home.Name + " · " + r.Name
                }));
                RoomFilter.ItemsSource = roomItems;
                RoomFilter.SelectedItem = roomItems.FirstOrDefault(i => Equals(i.Value, currentRoom)) ?? roomItems.First();

                var statusItems = new List<FilterItem>
                {
                    new FilterItem { Value = null, Text = "Все статусы" },
                    new FilterItem { Value = "Online", Text = "В сети" },
                    new FilterItem { Value = "Offline", Text = "Не в сети" },
                    new FilterItem { Value = "Maintenance", Text = "На обслуживании" }
                };
                StatusFilter.ItemsSource = statusItems;
                StatusFilter.SelectedItem = statusItems.FirstOrDefault(i => Equals(i.Value, currentStatus)) ?? statusItems.First();

                _loadingFilters = false;
                ApplyFilters();
            }
            catch (Exception ex)
            {
                _loadingFilters = false;
                Ui.ShowError(this, ex);
            }
        }

        private static object GetSelectedValue(ComboBox combo)
        {
            var item = combo.SelectedItem as FilterItem;
            return item == null ? null : item.Value;
        }

        private void ApplyFilters()
        {
            if (!_ready || _loadingFilters) return;

            IEnumerable<Device> filtered = _allDevices;

            string search = (SearchBox.Text ?? string.Empty).Trim();
            if (search.Length > 0)
            {
                filtered = filtered.Where(d =>
                    Contains(d.Name, search) ||
                    Contains(d.Model, search) ||
                    Contains(d.SerialNumber, search));
            }

            object roomValue = GetSelectedValue(RoomFilter);
            if (roomValue != null)
            {
                int roomId = Convert.ToInt32(roomValue);
                filtered = filtered.Where(d => d.RoomID == roomId);
            }

            string status = GetSelectedValue(StatusFilter) as string;
            if (!string.IsNullOrEmpty(status))
            {
                filtered = filtered.Where(d => string.Equals(d.Status, status, StringComparison.OrdinalIgnoreCase));
            }

            var list = filtered.ToList();
            DevicesGrid.ItemsSource = list;
            CountText.Text = "Показано " + list.Count + " из " + _allDevices.Count;

            if (list.Count == 0)
            {
                EmptyDevicesText.Text = _allDevices.Count == 0
                    ? "Устройств пока нет. Нажмите «Добавить устройство», чтобы подключить первое оборудование."
                    : "По выбранным условиям устройства не найдены.";
                EmptyDevicesText.Visibility = Visibility.Visible;
            }
            else
            {
                EmptyDevicesText.Visibility = Visibility.Collapsed;
            }

            UpdateActionButtons();
        }

        private static bool Contains(string source, string search)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void UpdateActionButtons()
        {
            bool hasSelected = DevicesGrid != null && DevicesGrid.SelectedItem is Device;
            if (EditButton != null) EditButton.IsEnabled = hasSelected;
            if (DeleteButton != null) DeleteButton.IsEnabled = hasSelected;
        }

        private void DevicesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateActionButtons();
        }

        private void DevicesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(DevicesGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            DevicesGrid.SelectedItem = row.Item;
            EditSelectedDevice();
        }

        private List<FormField> BuildDeviceFields(Device existing)
        {
            var roomOptions = _allRooms
                .Select(r => new FormOption(r.ID, r.Home.Name + " · " + r.Name))
                .ToList();
            var typeOptions = _allTypes
                .Select(t => new FormOption(t.ID, t.Name))
                .ToList();
            var statusOptions = new List<FormOption>
            {
                new FormOption("Online", "В сети"),
                new FormOption("Offline", "Не в сети"),
                new FormOption("Maintenance", "На обслуживании")
            };

            return new List<FormField>
            {
                FormField.Text("Name", "Название", existing == null ? null : existing.Name, true, 100,
                    "Например, «Умная лампа в гостиной»"),
                FormField.Combo("RoomID", "Помещение", roomOptions,
                    existing == null ? null : (object)existing.RoomID, true),
                FormField.Combo("DeviceTypeID", "Тип устройства", typeOptions,
                    existing == null ? null : (object)existing.DeviceTypeID, true),
                FormField.Text("Model", "Модель", existing == null ? null : existing.Model, false, 100,
                    "Например, Xiaomi Smart Bulb 2"),
                FormField.Text("SerialNumber", "Серийный номер", existing == null ? null : existing.SerialNumber,
                    true, 50, "Например, SH-LT-000101"),
                FormField.Combo("Status", "Статус", statusOptions,
                    existing == null ? "Online" : (object)existing.Status, true),
                FormField.Date("InstallDate", "Дата установки",
                    existing == null ? (DateTime?)null : existing.InstallDate, false, "Необязательное поле"),
                FormField.Decimal("PowerRating", "Мощность, Вт",
                    existing == null ? null : (object)existing.PowerRating, false, 0, 1000000,
                    "Например, 9,5", "Необязательное поле")
            };
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (_allRooms.Count == 0)
            {
                Ui.Warn(this, "Сначала добавьте дом и хотя бы одно помещение в разделе «Дома и комнаты».");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Новое устройство",
                "Укажите параметры подключаемого оборудования", BuildDeviceFields(null));
            if (values == null) return;

            SaveDevice(null, values);
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedDevice();
        }

        private void EditSelectedDevice()
        {
            var device = DevicesGrid.SelectedItem as Device;
            if (device == null)
            {
                Ui.Warn(this, "Выберите устройство в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить устройство",
                device.Name, BuildDeviceFields(device));
            if (values == null) return;

            SaveDevice(device.ID, values);
        }

        private void SaveDevice(int? deviceId, Dictionary<string, object> values)
        {
            string serial = ValueHelper.Str(values["SerialNumber"]);

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var duplicate = db.Devices.Any(d => d.SerialNumber == serial && d.ID != (deviceId ?? 0));
                    if (duplicate)
                    {
                        Ui.Warn(this, "Устройство с серийным номером «" + serial + "» уже существует. Укажите другой номер.");
                        return;
                    }

                    Device device;
                    if (deviceId.HasValue)
                    {
                        device = db.Devices.Find(deviceId.Value);
                        if (device == null)
                        {
                            Ui.Warn(this, "Устройство не найдено. Возможно, оно уже было удалено.");
                            LoadData();
                            return;
                        }
                    }
                    else
                    {
                        device = new Device();
                        db.Devices.Add(device);
                    }

                    device.Name = ValueHelper.Str(values["Name"]);
                    device.RoomID = ValueHelper.Int(values["RoomID"]);
                    device.DeviceTypeID = ValueHelper.Int(values["DeviceTypeID"]);
                    device.Model = ValueHelper.Str(values["Model"]);
                    device.SerialNumber = serial;
                    device.Status = ValueHelper.Str(values["Status"]);
                    device.InstallDate = ValueHelper.NullableDateTime(values["InstallDate"]);
                    device.PowerRating = ValueHelper.NullableDecimal(values["PowerRating"]);

                    db.SaveChanges();
                }

                LoadData();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var device = DevicesGrid.SelectedItem as Device;
            if (device == null)
            {
                Ui.Warn(this, "Выберите устройство в таблице.");
                return;
            }

            try
            {
                int readingsCount;
                int eventsCount;
                using (var db = new SmartHomeDBEntities())
                {
                    readingsCount = db.SensorReadings.Count(r => r.DeviceID == device.ID);
                    eventsCount = db.DeviceEvents.Count(ev => ev.DeviceID == device.ID);
                }

                string message = "Удалить устройство «" + device.Name + "»?";
                if (readingsCount > 0 || eventsCount > 0)
                {
                    message += "\n\nБудут удалены его показания (" + readingsCount + ") и события (" + eventsCount + ").";
                }

                if (!Ui.Confirm(this, message, "Удаление устройства")) return;

                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Devices.Find(device.ID);
                    if (item != null)
                    {
                        db.Devices.Remove(item);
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


