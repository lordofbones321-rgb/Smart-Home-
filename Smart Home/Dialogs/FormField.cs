using System;
using System.Collections.Generic;

namespace SmartHome.Dialogs
{
    public enum FieldKind
    {
        Text,
        Multiline,
        Integer,
        Decimal,
        Date,
        DateTime,
        Bool,
        Combo,
        Password
    }

    public class FormOption
    {
        public FormOption()
        {
        }

        public FormOption(object value, string text)
        {
            Value = value;
            Text = text;
        }

        public object Value { get; set; }
        public string Text { get; set; }
    }

    /// <summary>Описание поля формы. Формы собираются в FormDialog.</summary>
    public class FormField
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public FieldKind Kind { get; set; }
        public bool Required { get; set; }
        public object InitialValue { get; set; }
        public IList<FormOption> Options { get; set; }
        public string Placeholder { get; set; }
        public string Hint { get; set; }
        public int MaxLength { get; set; }
        public decimal? Min { get; set; }
        public decimal? Max { get; set; }
        public string CheckText { get; set; }
        public double Height { get; set; }

        public static FormField Text(string key, string label, object initial = null, bool required = false,
            int maxLength = 0, string placeholder = null, string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Text,
                InitialValue = initial,
                Required = required,
                MaxLength = maxLength,
                Placeholder = placeholder,
                Hint = hint
            };
        }

        public static FormField Multiline(string key, string label, object initial = null, bool required = false,
            int maxLength = 0, string placeholder = null, string hint = null, double height = 84)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Multiline,
                InitialValue = initial,
                Required = required,
                MaxLength = maxLength,
                Placeholder = placeholder,
                Hint = hint,
                Height = height
            };
        }

        public static FormField Integer(string key, string label, object initial = null, bool required = false,
            long? min = null, long? max = null, string placeholder = null, string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Integer,
                InitialValue = initial,
                Required = required,
                Min = min,
                Max = max,
                Placeholder = placeholder,
                Hint = hint
            };
        }

        public static FormField Decimal(string key, string label, object initial = null, bool required = false,
            decimal? min = null, decimal? max = null, string placeholder = null, string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Decimal,
                InitialValue = initial,
                Required = required,
                Min = min,
                Max = max,
                Placeholder = placeholder,
                Hint = hint
            };
        }

        public static FormField Date(string key, string label, DateTime? initial = null, bool required = false,
            string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Date,
                InitialValue = initial,
                Required = required,
                Hint = hint
            };
        }

        public static FormField DateTime(string key, string label, DateTime? initial = null, bool required = false,
            string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.DateTime,
                InitialValue = initial,
                Required = required,
                Hint = hint
            };
        }

        public static FormField Bool(string key, string label, bool initial = false, string checkText = null,
            string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Bool,
                InitialValue = initial,
                CheckText = checkText,
                Hint = hint
            };
        }

        public static FormField Combo(string key, string label, IEnumerable<FormOption> options, object initial = null,
            bool required = false, string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Combo,
                Options = new List<FormOption>(options ?? new FormOption[0]),
                InitialValue = initial,
                Required = required,
                Hint = hint
            };
        }

        public static FormField Password(string key, string label, bool required = false, int maxLength = 128,
            string hint = null)
        {
            return new FormField
            {
                Key = key,
                Label = label,
                Kind = FieldKind.Password,
                Required = required,
                MaxLength = maxLength,
                Hint = hint
            };
        }
    }
}
