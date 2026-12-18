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
    public partial class PaymentsPage : Page
    {
        private sealed class FilterItem
        {
            public object Value { get; set; }
            public string Text { get; set; }
        }

        private bool _ready;
        private bool _loadingFilters;
        private List<Payment> _allPayments = new List<Payment>();
        private List<Category> _categories = new List<Category>();
        private List<User> _users = new List<User>();

        public PaymentsPage()
        {
            InitializeComponent();
            _ready = true;
            if (OwnerColumn != null)
                OwnerColumn.Visibility = AppSession.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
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
                    _allPayments = SmartHomeService.Payments(db)
                        .Include(p => p.User)
                        .Include(p => p.Category)
                        .AsNoTracking()
                        .OrderByDescending(p => p.Date)
                        .ThenByDescending(p => p.ID)
                        .ToList();

                    _categories = db.Categories.AsNoTracking().OrderBy(c => c.Name).ToList();
                    _users = db.Users.AsNoTracking().OrderBy(u => u.FIO).ToList();
                }

                BuildFilters();
                UpdateSummary();
            }
            catch (Exception ex)
            {
                _loadingFilters = false;
                Ui.ShowError(this, ex);
            }
        }

        private void BuildFilters()
        {
            object currentCategory = GetSelectedValue(CategoryFilter);
            object currentPeriod = GetSelectedValue(PeriodFilter);

            _loadingFilters = true;

            var categoryItems = new List<FilterItem>
            {
                new FilterItem { Value = null, Text = "Все категории" }
            };
            categoryItems.AddRange(_categories.Select(c => new FilterItem { Value = c.ID, Text = c.Name }));
            CategoryFilter.ItemsSource = categoryItems;
            CategoryFilter.SelectedItem =
                categoryItems.FirstOrDefault(i => Equals(i.Value, currentCategory)) ?? categoryItems.First();

            var periodItems = new List<FilterItem>
            {
                new FilterItem { Value = "all", Text = "За всё время" },
                new FilterItem { Value = "current", Text = "Текущий месяц" },
                new FilterItem { Value = "previous", Text = "Прошлый месяц" },
                new FilterItem { Value = "3m", Text = "Последние 3 месяца" }
            };
            PeriodFilter.ItemsSource = periodItems;
            PeriodFilter.SelectedItem =
                periodItems.FirstOrDefault(i => Equals(i.Value, currentPeriod)) ?? periodItems.First();

            _loadingFilters = false;
            ApplyFilters();
        }

        private void UpdateSummary()
        {
            DateTime now = DateTime.Now;
            DateTime monthStart = new DateTime(now.Year, now.Month, 1);

            decimal monthSum = _allPayments.Where(p => p.Date >= monthStart).Sum(p => p.Price);
            decimal allSum = _allPayments.Sum(p => p.Price);
            int monthCount = _allPayments.Count(p => p.Date >= monthStart);
            decimal average = _allPayments.Count == 0 ? 0 : allSum / _allPayments.Count;

            MonthTotalText.Text = monthSum.ToString("N0") + " ₽";
            MonthCountText.Text = monthCount + " " + TextUtil.Plural(monthCount, "платёж", "платежа", "платежей");

            AllTotalText.Text = allSum.ToString("N0") + " ₽";
            AllCountText.Text = _allPayments.Count + " " + TextUtil.Plural(_allPayments.Count, "платёж", "платежа", "платежей");

            AverageText.Text = average.ToString("N0") + " ₽";
            AverageHintText.Text = _allPayments.Count == 0
                ? "пока нет данных"
                : "в среднем на один платёж";
        }

        private static object GetSelectedValue(ComboBox combo)
        {
            var item = combo.SelectedItem as FilterItem;
            return item == null ? null : item.Value;
        }

        private void ApplyFilters()
        {
            if (!_ready || _loadingFilters) return;

            IEnumerable<Payment> filtered = _allPayments;

            object categoryValue = GetSelectedValue(CategoryFilter);
            if (categoryValue != null)
            {
                int categoryId = Convert.ToInt32(categoryValue);
                filtered = filtered.Where(p => p.CategoryID == categoryId);
            }

            string period = GetSelectedValue(PeriodFilter) as string;
            DateTime now = DateTime.Now;
            DateTime monthStart = new DateTime(now.Year, now.Month, 1);

            if (period == "current")
            {
                filtered = filtered.Where(p => p.Date >= monthStart);
            }
            else if (period == "previous")
            {
                DateTime previousStart = monthStart.AddMonths(-1);
                filtered = filtered.Where(p => p.Date >= previousStart && p.Date < monthStart);
            }
            else if (period == "3m")
            {
                DateTime start = monthStart.AddMonths(-2);
                filtered = filtered.Where(p => p.Date >= start);
            }

            string search = (SearchBox.Text ?? string.Empty).Trim();
            if (search.Length > 0)
            {
                filtered = filtered.Where(p =>
                    Contains(p.Name, search) ||
                    (p.Category != null && Contains(p.Category.Name, search)) ||
                    (p.User != null && Contains(p.User.FIO, search)));
            }

            var list = filtered.ToList();
            PaymentsGrid.ItemsSource = list;
            decimal sum = list.Sum(p => p.Price);
            CountText.Text = "Показано " + list.Count + " из " + _allPayments.Count +
                             "  ·  сумма: " + sum.ToString("N0") + " ₽";

            if (list.Count == 0)
            {
                EmptyPaymentsText.Text = _allPayments.Count == 0
                    ? "Платежей пока нет. Нажмите «Добавить платёж», чтобы внести первую запись."
                    : "По выбранным условиям платежей не найдено.";
                EmptyPaymentsText.Visibility = Visibility.Visible;
            }
            else
            {
                EmptyPaymentsText.Visibility = Visibility.Collapsed;
            }

            UpdateActionButtons();
        }

        private static bool Contains(string source, string search)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void UpdateActionButtons()
        {
            bool hasSelected = PaymentsGrid != null && PaymentsGrid.SelectedItem is Payment;
            if (EditButton != null) EditButton.IsEnabled = hasSelected;
            if (DeleteButton != null) DeleteButton.IsEnabled = hasSelected;
        }

        private void PaymentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateActionButtons();
        }

        private void PaymentsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(PaymentsGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            PaymentsGrid.SelectedItem = row.Item;
            EditSelectedPayment();
        }

        private List<FormField> BuildPaymentFields(Payment existing)
        {
            var fields = new List<FormField>();

            if (AppSession.IsAdmin)
            {
                var owners = _users.Select(u => new FormOption(u.ID, u.FIO + " (" + u.Login + ")")).ToList();
                fields.Add(FormField.Combo("UserID", "Владелец", owners,
                    existing == null ? null : (object)existing.UserID, true));
            }

            var categoryOptions = _categories
                .Select(c => new FormOption(c.ID, c.Name))
                .ToList();

            fields.Add(FormField.Text("Name", "Назначение платежа", existing == null ? null : existing.Name,
                true, 50, "Например, «Электроэнергия»"));
            fields.Add(FormField.Combo("CategoryID", "Категория", categoryOptions,
                existing == null ? null : (object)existing.CategoryID, true));
            fields.Add(FormField.Date("Date", "Дата платежа",
                existing == null ? (DateTime?)DateTime.Today : existing.Date, true));
            fields.Add(FormField.Integer("Num", "Количество",
                existing == null ? null : (object)(int)existing.Num, true, 0, 1000000000,
                "Например, 285", "Количество единиц: кВт·ч, м³, месяцев и т.п."));
            fields.Add(FormField.Integer("Price", "Сумма, ₽",
                existing == null ? null : (object)(int)existing.Price, true, 0, 1000000000,
                "Например, 1840"));
            return fields;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (_categories.Count == 0)
            {
                Ui.Warn(this, "Сначала добавьте хотя бы одну категорию платежа в разделе «Справочники».");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Новый платёж",
                "Укажите назначение, категорию и сумму", BuildPaymentFields(null));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    db.Payments.Add(new Payment
                    {
                        UserID = AppSession.IsAdmin ? ValueHelper.Int(values["UserID"]) : SmartHomeService.RequireUserId(),
                        Name = ValueHelper.Str(values["Name"]),
                        CategoryID = ValueHelper.Int(values["CategoryID"]),
                        Date = ValueHelper.DateTime(values["Date"]).Date,
                        Num = Convert.ToDecimal(ValueHelper.Int(values["Num"])),
                        Price = Convert.ToDecimal(ValueHelper.Int(values["Price"]))
                    });
                    db.SaveChanges();
                }
                LoadData();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedPayment();
        }

        private void EditSelectedPayment()
        {
            var payment = PaymentsGrid.SelectedItem as Payment;
            if (payment == null)
            {
                Ui.Warn(this, "Выберите платёж в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить платёж",
                payment.Name, BuildPaymentFields(payment));
            if (values == null) return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Payments.Find(payment.ID);
                    if (item == null)
                    {
                        Ui.Warn(this, "Платёж не найден. Возможно, он уже был удалён.");
                    }
                    else
                    {
                        if (AppSession.IsAdmin) item.UserID = ValueHelper.Int(values["UserID"]);
                        item.Name = ValueHelper.Str(values["Name"]);
                        item.CategoryID = ValueHelper.Int(values["CategoryID"]);
                        item.Date = ValueHelper.DateTime(values["Date"]).Date;
                        item.Num = Convert.ToDecimal(ValueHelper.Int(values["Num"]));
                        item.Price = Convert.ToDecimal(ValueHelper.Int(values["Price"]));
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

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var payment = PaymentsGrid.SelectedItem as Payment;
            if (payment == null)
            {
                Ui.Warn(this, "Выберите платёж в таблице.");
                return;
            }

            if (!Ui.Confirm(this,
                    "Удалить платёж «" + payment.Name + "» на сумму " + payment.Price.ToString("N0") + " ₽?",
                    "Удаление платежа"))
                return;

            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    var item = db.Payments.Find(payment.ID);
                    if (item != null)
                    {
                        db.Payments.Remove(item);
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


