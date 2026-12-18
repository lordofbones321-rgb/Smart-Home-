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
    public partial class HomesPage : Page
    {
        private bool _ready;
        private int? _selectedHomeId;
        private Home _selectedHome;

        public HomesPage()
        {
            InitializeComponent();
            _ready = true;
            UpdateRoomButtons();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadHomes(_selectedHomeId);
        }

        private void LoadHomes(int? selectId)
        {
            if (!_ready) return;

            try
            {
                int? targetId = selectId ?? _selectedHomeId;
                List<Home> homes;
                string search = (SearchBox.Text ?? string.Empty).Trim();

                using (var db = new SmartHomeDBEntities())
                {
                    var query = SmartHomeService.Homes(db)
                        .Include(h => h.User)
                        .Include(h => h.Room.Select(r => r.Device))
                        .AsNoTracking();

                    if (search.Length > 0)
                        query = query.Where(h => h.Name.Contains(search) || h.Address.Contains(search));

                    homes = query.OrderByDescending(h => h.CreatedDate).ThenBy(h => h.Name).ToList();
                }

                HomesList.ItemsSource = homes;

                var selected = targetId.HasValue
                    ? homes.FirstOrDefault(h => h.ID == targetId.Value)
                    : null;
                if (selected == null) selected = homes.FirstOrDefault();

                bool hasHomes = homes.Count > 0;
                if (hasHomes)
                {
                    EmptyHomesText.Visibility = Visibility.Collapsed;
                    HomesList.SelectedItem = selected;
                }
                else
                {
                    EmptyHomesText.Text = search.Length > 0
                        ? "По вашему запросу ничего не найдено.\nПопробуйте изменить условия поиска."
                        : "Домов пока нет.\nНажмите «Добавить дом», чтобы создать первый объект.";
                    EmptyHomesText.Visibility = Visibility.Visible;
                    ShowEmptyDetail();
                }
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void HomesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var home = HomesList.SelectedItem as Home;
            if (home == null)
            {
                ShowEmptyDetail();
                return;
            }
            ShowHome(home);
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready) return;
            LoadHomes(_selectedHomeId);
        }

        private void ShowEmptyDetail()
        {
            _selectedHome = null;
            _selectedHomeId = null;
            DetailGrid.Visibility = Visibility.Collapsed;
            EmptyDetailText.Visibility = Visibility.Visible;
            if (HomesList.Items.Count == 0)
                EmptyDetailText.Text = "Домов пока нет. Добавьте первый объект, чтобы управлять помещениями и устройствами.";
            else
                EmptyDetailText.Text = "Выберите дом в списке слева, чтобы посмотреть его помещения";
        }

        private void ShowHome(Home home)
        {
            _selectedHome = home;
            _selectedHomeId = home.ID;

            EmptyDetailText.Visibility = Visibility.Collapsed;
            DetailGrid.Visibility = Visibility.Visible;

            HomeNameText.Text = home.Name;
            HomeAddressText.Text = home.Address;
            HomeDescriptionText.Text = string.IsNullOrWhiteSpace(home.Description)
                ? "Описание не заполнено."
                : home.Description;

            var parts = new List<string>();
            parts.Add(home.Area.HasValue ? home.Area.Value.ToString("0.##") + " м²" : "площадь не указана");
            parts.Add(home.Rooms.Count + " " + TextUtil.Plural(home.Rooms.Count, "помещение", "помещения", "помещений"));
            parts.Add(home.DevicesCount + " " + TextUtil.Plural(home.DevicesCount, "устройство", "устройства", "устройств"));
            if (home.User != null) parts.Add("владелец: " + home.User.FIO);
            parts.Add("создан " + home.CreatedDate.ToString("dd.MM.yyyy"));
            HomeMetaText.Text = string.Join("  ·  ", parts);

            var rooms = home.Rooms
                .OrderBy(r => r.Floor ?? int.MaxValue)
                .ThenBy(r => r.Name)
                .ToList();
            RoomsGrid.ItemsSource = rooms;
            RoomsCountText.Text = rooms.Count == 0
                ? "пока нет"
                : "· " + rooms.Count + " " + TextUtil.Plural(rooms.Count, "помещение", "помещения", "помещений");
            EmptyRoomsText.Visibility = rooms.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateRoomButtons();
        }

        private void UpdateRoomButtons()
        {
            bool hasRoom = RoomsGrid != null && RoomsGrid.SelectedItem is Room;
            if (EditRoomButton != null) EditRoomButton.IsEnabled = hasRoom;
            if (DeleteRoomButton != null) DeleteRoomButton.IsEnabled = hasRoom;
        }

        private void RoomsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateRoomButtons();
        }

        private void RoomsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(RoomsGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            RoomsGrid.SelectedItem = row.Item;
            EditSelectedRoom();
        }

        private List<FormField> BuildHomeFields(Home existing)
        {
            var fields = new List<FormField>();

            if (AppSession.IsAdmin)
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var owners = db.Users
                        .OrderBy(u => u.FIO)
                        .Select(u => new FormOption(u.ID, u.FIO + " (" + u.Login + ")"))
                        .ToList();
                    fields.Add(FormField.Combo("UserID", "Владелец", owners, existing == null ? null : (object)existing.UserID, true));
                }
            }

            fields.Add(FormField.Text("Name", "Название", existing == null ? null : existing.Name, true, 100,
                "Например, «Квартира на Ленина»"));
            fields.Add(FormField.Text("Address", "Адрес", existing == null ? null : existing.Address, true, 255,
                "Город, улица, дом, квартира"));
            fields.Add(FormField.Decimal("Area", "Площадь, м²", existing == null ? null : (object)existing.Area, false,
                0, 100000, "Например, 62,5", "Необязательное поле"));
            fields.Add(FormField.Multiline("Description", "Описание", existing == null ? null : existing.Description,
                false, 500, "Краткая информация об объекте", height: 72));
            return fields;
        }

        private void AddHomeButton_Click(object sender, RoutedEventArgs e)
        {
            var values = FormDialog.Show(Ui.Owner(this), "Новый дом", "Укажите основные сведения об объекте", BuildHomeFields(null));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var home = new Home
                    {
                        UserID = AppSession.IsAdmin ? ValueHelper.Int(values["UserID"]) : SmartHomeService.RequireUserId(),
                        Name = ValueHelper.Str(values["Name"]),
                        Address = ValueHelper.Str(values["Address"]),
                        Area = ValueHelper.NullableDecimal(values["Area"]),
                        Description = ValueHelper.Str(values["Description"]),
                        CreatedDate = DateTime.Now
                    };
                    db.Homes.Add(home);
                    db.SaveChanges();
                    _selectedHomeId = home.ID;
                }
                LoadHomes(_selectedHomeId);
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void EditHomeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedHome == null) return;

            int homeId = _selectedHome.ID;
            var values = FormDialog.Show(Ui.Owner(this), "Изменить дом", "Обновите сведения об объекте", BuildHomeFields(_selectedHome));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var home = db.Homes.Find(homeId);
                    if (home == null)
                    {
                        Ui.Warn(this, "Дом не найден. Возможно, он уже был удалён.");
                        LoadHomes(null);
                        return;
                    }

                    if (AppSession.IsAdmin) home.UserID = ValueHelper.Int(values["UserID"]);
                    home.Name = ValueHelper.Str(values["Name"]);
                    home.Address = ValueHelper.Str(values["Address"]);
                    home.Area = ValueHelper.NullableDecimal(values["Area"]);
                    home.Description = ValueHelper.Str(values["Description"]);
                    db.SaveChanges();
                }
                LoadHomes(homeId);
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteHomeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedHome == null) return;
            var home = _selectedHome;

            string details = home.RoomsCount > 0
                ? "\n\nБудут удалены все помещения (" + home.RoomsCount + "), устройства (" + home.DevicesCount +
                  "), их показания и события."
                : string.Empty;

            if (!Ui.Confirm(this, "Удалить дом «" + home.Name + "»?" + details, "Удаление дома")) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Homes.Find(home.ID);
                    if (item != null)
                    {
                        db.Homes.Remove(item);
                        db.SaveChanges();
                    }
                }
                _selectedHomeId = null;
                LoadHomes(null);
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private static List<FormField> BuildRoomFields(Room existing)
        {
            return new List<FormField>
            {
                FormField.Text("Name", "Название", existing == null ? null : existing.Name, true, 100,
                    "Например, «Гостиная»"),
                FormField.Integer("Floor", "Этаж", existing == null ? null : (object)existing.Floor, false,
                    -5, 200, "Например, 1", "Необязательное поле"),
                FormField.Decimal("Area", "Площадь, м²", existing == null ? null : (object)existing.Area, false,
                    0, 100000, "Например, 22,4", "Необязательное поле")
            };
        }

        private void AddRoomButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedHome == null)
            {
                Ui.Warn(this, "Сначала выберите дом.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Новое помещение",
                "Дом: " + _selectedHome.Name, BuildRoomFields(null));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    db.Rooms.Add(new Room
                    {
                        HomeID = _selectedHome.ID,
                        Name = ValueHelper.Str(values["Name"]),
                        Floor = ValueHelper.NullableInt(values["Floor"]),
                        Area = ValueHelper.NullableDecimal(values["Area"])
                    });
                    db.SaveChanges();
                }
                LoadHomes(_selectedHomeId);
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void EditRoomButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedRoom();
        }

        private void EditSelectedRoom()
        {
            var room = RoomsGrid.SelectedItem as Room;
            if (room == null)
            {
                Ui.Warn(this, "Выберите помещение в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить помещение",
                "Дом: " + _selectedHome.Name, BuildRoomFields(room));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Rooms.Find(room.ID);
                    if (item == null)
                    {
                        Ui.Warn(this, "Помещение не найдено. Возможно, оно уже было удалено.");
                    }
                    else
                    {
                        item.Name = ValueHelper.Str(values["Name"]);
                        item.Floor = ValueHelper.NullableInt(values["Floor"]);
                        item.Area = ValueHelper.NullableDecimal(values["Area"]);
                        db.SaveChanges();
                    }
                }
                LoadHomes(_selectedHomeId);
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void DeleteRoomButton_Click(object sender, RoutedEventArgs e)
        {
            var room = RoomsGrid.SelectedItem as Room;
            if (room == null)
            {
                Ui.Warn(this, "Выберите помещение в таблице.");
                return;
            }

            int deviceCount = room.Devices == null ? 0 : room.Devices.Count;
            string details = deviceCount > 0
                ? "\n\nВместе с помещением будут удалены устройства (" + deviceCount + ") и их данные."
                : string.Empty;

            if (!Ui.Confirm(this, "Удалить помещение «" + room.Name + "»?" + details, "Удаление помещения")) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Rooms.Find(room.ID);
                    if (item != null)
                    {
                        db.Rooms.Remove(item);
                        db.SaveChanges();
                    }
                }
                LoadHomes(_selectedHomeId);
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


