using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace SmartHome.Dialogs
{
    public partial class FormDialog : Window
    {
        private sealed class EditorBinding
        {
            public FormField Field { get; set; }
            public Func<FormValue> Read { get; set; }
            public FrameworkElement FocusTarget { get; set; }
        }

        private sealed class FormValue
        {
            public bool Ok { get; set; }
            public string Error { get; set; }
            public object Value { get; set; }
            public FrameworkElement FocusTarget { get; set; }

            public static FormValue Success(object value)
            {
                return new FormValue { Ok = true, Value = value };
            }

            public static FormValue Fail(string error, FrameworkElement focusTarget = null)
            {
                return new FormValue { Ok = false, Error = error, FocusTarget = focusTarget };
            }
        }

        private readonly List<FormField> _fields;
        private readonly List<EditorBinding> _bindings = new List<EditorBinding>();

        public Dictionary<string, object> Values { get; private set; }

        public FormDialog(string title, string subtitle, IEnumerable<FormField> fields)
        {
            InitializeComponent();

            _fields = fields == null ? new List<FormField>() : fields.ToList();
            Title = title;
            TitleText.Text = title;
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                SubtitleText.Text = subtitle;
                SubtitleText.Visibility = Visibility.Visible;
            }

            BuildFields();
        }

        public static Dictionary<string, object> Show(Window owner, string title, string subtitle, IEnumerable<FormField> fields)
        {
            var dialog = new FormDialog(title, subtitle, fields);
            if (owner != null)
            {
                dialog.Owner = owner;
                dialog.Icon = owner.Icon;
            }

            return dialog.ShowDialog() == true ? dialog.Values : null;
        }

        private void BuildFields()
        {
            foreach (var field in _fields)
            {
                var block = new StackPanel { Margin = new Thickness(0, 0, 0, 15) };

                // Для логического поля подпись является частью переключателя.
                if (field.Kind != FieldKind.Bool)
                {
                    block.Children.Add(new TextBlock
                    {
                        Text = field.Label + (field.Required ? " *" : string.Empty),
                        Style = (Style)FindResource("FieldLabel")
                    });
                }

                FrameworkElement control;
                FrameworkElement focusTarget;
                Func<FormValue> reader;

                switch (field.Kind)
                {
                    case FieldKind.Text:
                    {
                        var box = new TextBox
                        {
                            Text = Convert.ToString(field.InitialValue, CultureInfo.CurrentCulture) ?? string.Empty,
                            Tag = field.Placeholder,
                            MaxLength = field.MaxLength > 0 ? field.MaxLength : 0
                        };
                        AutomationProperties.SetAutomationId(box, "Field_" + field.Key);
                        control = box;
                        focusTarget = box;
                        reader = () => ReadText(field, box.Text);
                        break;
                    }
                    case FieldKind.Multiline:
                    {
                        var box = new TextBox
                        {
                            Text = Convert.ToString(field.InitialValue, CultureInfo.CurrentCulture) ?? string.Empty,
                            Tag = field.Placeholder,
                            MaxLength = field.MaxLength > 0 ? field.MaxLength : 0,
                            Height = field.Height > 0 ? field.Height : 84,
                            AcceptsReturn = true,
                            TextWrapping = TextWrapping.Wrap,
                            VerticalContentAlignment = VerticalAlignment.Top,
                            Padding = new Thickness(12, 8, 12, 8),
                            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                        };
                        AutomationProperties.SetAutomationId(box, "Field_" + field.Key);
                        control = box;
                        focusTarget = box;
                        reader = () => ReadText(field, box.Text);
                        break;
                    }
                    case FieldKind.Integer:
                    {
                        var box = new TextBox
                        {
                            Text = Convert.ToString(field.InitialValue, CultureInfo.CurrentCulture) ?? string.Empty,
                            Tag = field.Placeholder
                        };
                        AutomationProperties.SetAutomationId(box, "Field_" + field.Key);
                        control = box;
                        focusTarget = box;
                        reader = () => ReadInteger(field, box.Text);
                        break;
                    }
                    case FieldKind.Decimal:
                    {
                        var box = new TextBox
                        {
                            Text = Convert.ToString(field.InitialValue, CultureInfo.CurrentCulture) ?? string.Empty,
                            Tag = field.Placeholder
                        };
                        AutomationProperties.SetAutomationId(box, "Field_" + field.Key);
                        control = box;
                        focusTarget = box;
                        reader = () => ReadDecimal(field, box.Text);
                        break;
                    }
                    case FieldKind.Date:
                    {
                        DateTime? initial = field.InitialValue is DateTime ? (DateTime?)field.InitialValue : null;
                        var picker = new DatePicker
                        {
                            SelectedDate = initial,
                            SelectedDateFormat = DatePickerFormat.Short
                        };
                        AutomationProperties.SetAutomationId(picker, "Field_" + field.Key);
                        control = picker;
                        focusTarget = picker;
                        reader = () => ReadDate(field, picker);
                        break;
                    }
                    case FieldKind.DateTime:
                    {
                        DateTime? initial = field.InitialValue is DateTime ? (DateTime?)field.InitialValue : null;
                        var grid = new Grid();
                        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });

                        var picker = new DatePicker
                        {
                            SelectedDate = initial.HasValue ? (DateTime?)initial.Value.Date : null,
                            SelectedDateFormat = DatePickerFormat.Short
                        };
                        AutomationProperties.SetAutomationId(picker, "Field_" + field.Key);
                        Grid.SetColumn(picker, 0);

                        var timeBox = new TextBox
                        {
                            Text = initial.HasValue ? initial.Value.ToString("HH:mm") : string.Empty,
                            Tag = "чч:мм",
                            MaxLength = 5,
                            Margin = new Thickness(8, 0, 0, 0)
                        };
                        AutomationProperties.SetAutomationId(timeBox, "Field_" + field.Key + "_Time");
                        Grid.SetColumn(timeBox, 1);

                        grid.Children.Add(picker);
                        grid.Children.Add(timeBox);

                        var capturedPicker = picker;
                        var capturedTime = timeBox;
                        control = grid;
                        focusTarget = picker;
                        reader = () => ReadDateTime(field, capturedPicker, capturedTime);
                        break;
                    }
                    case FieldKind.Bool:
                    {
                        var check = new CheckBox
                        {
                            Content = field.CheckText ?? "Да",
                            IsChecked = field.InitialValue is bool && (bool)field.InitialValue,
                            Style = (Style)FindResource("ToggleSwitch"),
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Margin = new Thickness(0, 2, 0, 0)
                        };
                        AutomationProperties.SetAutomationId(check, "Field_" + field.Key);
                        control = check;
                        focusTarget = check;
                        reader = () => FormValue.Success(check.IsChecked == true);
                        break;
                    }
                    case FieldKind.Combo:
                    {
                        var combo = new ComboBox
                        {
                            ItemsSource = field.Options,
                            DisplayMemberPath = "Text",
                            SelectedValuePath = "Value",
                            VerticalContentAlignment = VerticalAlignment.Center
                        };
                        AutomationProperties.SetAutomationId(combo, "Field_" + field.Key);

                        if (field.InitialValue == null)
                        {
                            combo.SelectedItem = field.Options == null ? null : field.Options.FirstOrDefault(o => o.Value == null);
                        }
                        else
                        {
                            combo.SelectedValue = field.InitialValue;
                        }

                        control = combo;
                        focusTarget = combo;
                        reader = () =>
                        {
                            var selected = combo.SelectedItem as FormOption;
                            if (field.Required && selected == null)
                                return FormValue.Fail("Выберите значение в поле «" + field.Label + "».", combo);
                            return FormValue.Success(selected == null ? null : selected.Value);
                        };
                        break;
                    }
                    case FieldKind.Password:
                    {
                        var box = new PasswordBox
                        {
                            MaxLength = field.MaxLength > 0 ? field.MaxLength : 128
                        };
                        AutomationProperties.SetAutomationId(box, "Field_" + field.Key);
                        control = box;
                        focusTarget = box;
                        reader = () => ReadPassword(field, box.Password);
                        break;
                    }
                    default:
                        throw new InvalidOperationException("Неизвестный тип поля формы.");
                }

                control.HorizontalAlignment = HorizontalAlignment.Stretch;
                block.Children.Add(control);

                if (!string.IsNullOrWhiteSpace(field.Hint))
                {
                    block.Children.Add(new TextBlock
                    {
                        Text = field.Hint,
                        Style = (Style)FindResource("MutedText"),
                        Margin = new Thickness(0, 5, 0, 0)
                    });
                }

                FieldsPanel.Children.Add(block);
                _bindings.Add(new EditorBinding
                {
                    Field = field,
                    Read = reader,
                    FocusTarget = focusTarget
                });
            }
        }

        private static FormValue ReadText(FormField field, string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return field.Required
                    ? FormValue.Fail("Поле «" + field.Label + "» обязательно для заполнения.")
                    : FormValue.Success(null);
            }
            return FormValue.Success(value);
        }

        private static FormValue ReadPassword(FormField field, string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return field.Required
                    ? FormValue.Fail("Поле «" + field.Label + "» обязательно для заполнения.")
                    : FormValue.Success(null);
            }
            return FormValue.Success(password);
        }

        private static FormValue ReadDate(FormField field, DatePicker picker)
        {
            if (!picker.SelectedDate.HasValue)
            {
                return field.Required
                    ? FormValue.Fail("Укажите дату в поле «" + field.Label + "».", picker)
                    : FormValue.Success(null);
            }
            return FormValue.Success((DateTime?)picker.SelectedDate.Value.Date);
        }

        private static FormValue ReadDateTime(FormField field, DatePicker picker, TextBox timeBox)
        {
            DateTime? date = picker.SelectedDate;
            string timeText = (timeBox.Text ?? string.Empty).Trim();

            if (!date.HasValue)
            {
                if (!string.IsNullOrEmpty(timeText))
                    return FormValue.Fail("Сначала укажите дату.", picker);
                return field.Required
                    ? FormValue.Fail("Укажите дату и время в поле «" + field.Label + "».", picker)
                    : FormValue.Success(null);
            }

            if (timeText.Length == 0)
                return FormValue.Success((DateTime?)date.Value.Date);

            DateTime parsedTime;
            if (!DateTime.TryParseExact(timeText, new[] { "H:mm", "HH:mm" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedTime))
            {
                return FormValue.Fail("Введите время в формате чч:мм, например 09:30.", timeBox);
            }

            return FormValue.Success((DateTime?)date.Value.Date.Add(parsedTime.TimeOfDay));
        }

        private static FormValue ReadInteger(FormField field, string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return field.Required
                    ? FormValue.Fail("Поле «" + field.Label + "» обязательно для заполнения.")
                    : FormValue.Success(null);
            }

            int number;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out number) &&
                !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                return FormValue.Fail("Поле «" + field.Label + "» должно быть целым числом.");
            }

            if (field.Min.HasValue && number < field.Min.Value)
                return FormValue.Fail("Значение поля «" + field.Label + "» не может быть меньше " + FormatNumber(field.Min.Value) + ".");
            if (field.Max.HasValue && number > field.Max.Value)
                return FormValue.Fail("Значение поля «" + field.Label + "» не может быть больше " + FormatNumber(field.Max.Value) + ".");

            return FormValue.Success((object)number);
        }

        private static FormValue ReadDecimal(FormField field, string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return field.Required
                    ? FormValue.Fail("Поле «" + field.Label + "» обязательно для заполнения.")
                    : FormValue.Success(null);
            }

            decimal number;
            if (!TryParseNumber(value, out number))
            {
                return FormValue.Fail("Поле «" + field.Label + "» должно быть числом, например 23,5.");
            }

            if (field.Min.HasValue && number < field.Min.Value)
                return FormValue.Fail("Значение поля «" + field.Label + "» не может быть меньше " + FormatNumber(field.Min.Value) + ".");
            if (field.Max.HasValue && number > field.Max.Value)
                return FormValue.Fail("Значение поля «" + field.Label + "» не может быть больше " + FormatNumber(field.Max.Value) + ".");

            return FormValue.Success((object)number);
        }

        private static bool TryParseNumber(string text, out decimal value)
        {
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value)) return true;
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value)) return true;
            if (decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out value)) return true;
            return false;
        }

        private static string FormatNumber(decimal value)
        {
            return value.ToString("0.###", CultureInfo.CurrentCulture);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var first = _bindings.FirstOrDefault();
            if (first != null)
            {
                first.FocusTarget.Focus();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            ErrorText.Text = string.Empty;

            var result = new Dictionary<string, object>();
            foreach (var binding in _bindings)
            {
                var value = binding.Read();
                if (!value.Ok)
                {
                    ErrorText.Text = value.Error;
                    ErrorText.Visibility = Visibility.Visible;
                    var target = value.FocusTarget ?? binding.FocusTarget;
                    if (target != null)
                    {
                        target.BringIntoView();
                        target.Focus();
                    }
                    return;
                }
                result[binding.Field.Key] = value.Value;
            }

            Values = result;
            DialogResult = true;
        }
    }
}
