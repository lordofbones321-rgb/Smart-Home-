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
    public partial class ReferencePage : Page
    {
        private List<DeviceType> _types = new List<DeviceType>();
        private List<Category> _categories = new List<Category>();

        public ReferencePage()
        {
            InitializeComponent();
            UpdateActionButtons();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (!AppSession.IsAdmin)
            {
                Ui.Warn(this, "Раздел «Справочники» доступен только администратору.");
                return;
            }
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    _types = db.DeviceTypes
                        .Include(t => t.Device)
                        .AsNoTracking()
                        .OrderBy(t => t.Name)
                        .ToList();

                    _categories = db.Categories
                        .Include(c => c.Payment)
                        .AsNoTracking()
                        .OrderBy(c => c.Name)
                        .ToList();
                }

                TypesGrid.ItemsSource = _types;
                CategoriesGrid.ItemsSource = _categories;

                EmptyTypesText.Visibility = _types.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                EmptyCategoriesText.Visibility = _categories.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                int devices = _types.Sum(t => t.Devices == null ? 0 : t.Devices.Count);
                int payments = _categories.Sum(c => c.Payments == null ? 0 : c.Payments.Count);

                TypesSummaryText.Text = _types.Count + " " + TextUtil.Plural(_types.Count, "тип", "типа", "типов") +
                                        " · " + devices + " " + TextUtil.Plural(devices, "устройство", "устройства", "устройств");
                CategoriesSummaryText.Text = _categories.Count + " " +
                                             TextUtil.Plural(_categories.Count, "категория", "категории", "категорий") +
                                             " · " + payments + " " + TextUtil.Plural(payments, "платёж", "платежа", "платежей");

                SummaryText.Text = "Типы устройств (" + _types.Count + ") и категории платежей (" + _categories.Count +
                                   ") — используются в формах и отчётах";

                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void UpdateActionButtons()
        {
            bool hasType = TypesGrid != null && TypesGrid.SelectedItem is DeviceType;
            bool hasCategory = CategoriesGrid != null && CategoriesGrid.SelectedItem is Category;
            if (EditTypeButton != null) EditTypeButton.IsEnabled = hasType;
            if (DeleteTypeButton != null) DeleteTypeButton.IsEnabled = hasType;
            if (EditCategoryButton != null) EditCategoryButton.IsEnabled = hasCategory;
            if (DeleteCategoryButton != null) DeleteCategoryButton.IsEnabled = hasCategory;
        }

        private void TypesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateActionButtons();
        }

        private void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateActionButtons();
        }

        private void TypesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(TypesGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            TypesGrid.SelectedItem = row.Item;
            EditSelectedType();
        }

        private void CategoriesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = ItemsControl.ContainerFromElement(CategoriesGrid, e.OriginalSource as DependencyObject) as DataGridRow;
            if (row == null) return;
            CategoriesGrid.SelectedItem = row.Item;
            EditSelectedCategory();
        }

        // ------------------------------------------------------- Типы устройств

        private static List<FormField> BuildTypeFields(DeviceType existing)
        {
            return new List<FormField>
            {
                FormField.Text("Name", "Название", existing == null ? null : existing.Name, true, 50,
                    "Например, «Освещение»"),
                FormField.Multiline("Description", "Описание", existing == null ? null : existing.Description,
                    false, 255, "Для чего используются устройства этого типа", height: 80)
            };
        }

        private void AddTypeButton_Click(object sender, RoutedEventArgs e)
        {
            var values = FormDialog.Show(Ui.Owner(this), "Новый тип устройства",
                "Тип используется для классификации оборудования", BuildTypeFields(null));
            if (values == null) return;

            string name = ValueHelper.Str(values["Name"]);
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    if (db.DeviceTypes.Any(t => t.Name == name))
                    {
                        Ui.Warn(this, "Тип устройства с названием «" + name + "» уже существует.");
                        return;
                    }
                    db.DeviceTypes.Add(new DeviceType
                    {
                        Name = name,
                        Description = ValueHelper.Str(values["Description"])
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

        private void EditTypeButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedType();
        }

        private void EditSelectedType()
        {
            var type = TypesGrid.SelectedItem as DeviceType;
            if (type == null)
            {
                Ui.Warn(this, "Выберите тип устройства в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить тип устройства",
                type.Name, BuildTypeFields(type));
            if (values == null) return;

            string name = ValueHelper.Str(values["Name"]);
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    if (db.DeviceTypes.Any(t => t.Name == name && t.ID != type.ID))
                    {
                        Ui.Warn(this, "Тип устройства с названием «" + name + "» уже существует.");
                        return;
                    }
                    var item = db.DeviceTypes.Find(type.ID);
                    if (item == null)
                    {
                        Ui.Warn(this, "Тип устройства не найден. Возможно, он уже был удалён.");
                    }
                    else
                    {
                        item.Name = name;
                        item.Description = ValueHelper.Str(values["Description"]);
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

        private void DeleteTypeButton_Click(object sender, RoutedEventArgs e)
        {
            var type = TypesGrid.SelectedItem as DeviceType;
            if (type == null)
            {
                Ui.Warn(this, "Выберите тип устройства в таблице.");
                return;
            }

            if (!Ui.Confirm(this, "Удалить тип устройства «" + type.Name + "»?", "Удаление типа")) return;

            try
            {
                SmartHomeService.DeleteDeviceType(type.ID);
                LoadData();
            }
            catch (InvalidOperationException ex)
            {
                Ui.Warn(this, ex.Message);
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        // --------------------------------------------------- Категории платежей

        private void AddCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            var values = FormDialog.Show(Ui.Owner(this), "Новая категория платежей",
                "Например: электроэнергия, водоснабжение, интернет",
                new List<FormField>
                {
                    FormField.Text("Name", "Название", null, true, 50, "Например, «Электроэнергия»")
                });
            if (values == null) return;

            string name = ValueHelper.Str(values["Name"]);
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    if (db.Categories.Any(c => c.Name == name))
                    {
                        Ui.Warn(this, "Категория с названием «" + name + "» уже существует.");
                        return;
                    }
                    db.Categories.Add(new Category { Name = name });
                    db.SaveChanges();
                }
                LoadData();
            }
            catch (Exception ex)
            {
                Ui.ShowError(this, ex);
            }
        }

        private void EditCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedCategory();
        }

        private void EditSelectedCategory()
        {
            var category = CategoriesGrid.SelectedItem as Category;
            if (category == null)
            {
                Ui.Warn(this, "Выберите категорию в таблице.");
                return;
            }

            var values = FormDialog.Show(Ui.Owner(this), "Изменить категорию",
                category.Name,
                new List<FormField>
                {
                    FormField.Text("Name", "Название", category.Name, true, 50, "Например, «Электроэнергия»")
                });
            if (values == null) return;

            string name = ValueHelper.Str(values["Name"]);
            try
            {
                using (var db = new SmartHomeDBEntities())
                {
                    if (db.Categories.Any(c => c.Name == name && c.ID != category.ID))
                    {
                        Ui.Warn(this, "Категория с названием «" + name + "» уже существует.");
                        return;
                    }
                    var item = db.Categories.Find(category.ID);
                    if (item == null)
                    {
                        Ui.Warn(this, "Категория не найдена. Возможно, она уже была удалена.");
                    }
                    else
                    {
                        item.Name = name;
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

        private void DeleteCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            var category = CategoriesGrid.SelectedItem as Category;
            if (category == null)
            {
                Ui.Warn(this, "Выберите категорию в таблице.");
                return;
            }

            if (!Ui.Confirm(this, "Удалить категорию «" + category.Name + "»?", "Удаление категории")) return;

            try
            {
                SmartHomeService.DeleteCategory(category.ID);
                LoadData();
            }
            catch (InvalidOperationException ex)
            {
                Ui.Warn(this, ex.Message);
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


