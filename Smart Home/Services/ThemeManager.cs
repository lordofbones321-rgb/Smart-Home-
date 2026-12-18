using System;
using System.Linq;
using System.Windows;

namespace SmartHome.Services
{
    /// <summary>Переключение светлой и тёмной темы во время работы приложения.</summary>
    public static class ThemeManager
    {
        public static bool IsDark { get; private set; }

        public static void Apply(bool dark)
        {
            var app = Application.Current;
            if (app == null) return;

            var dictionaries = app.Resources.MergedDictionaries;
            ResourceDictionary oldTheme = null;
            int oldIndex = 0;

            for (int i = 0; i < dictionaries.Count; i++)
            {
                string source = dictionaries[i].Source == null ? null : dictionaries[i].Source.OriginalString;
                if (source != null &&
                    (source.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                     source.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase)))
                {
                    oldTheme = dictionaries[i];
                    oldIndex = i;
                    break;
                }
            }

            string fileName = dark ? "Dark.xaml" : "Light.xaml";
            var newTheme = new ResourceDictionary
            {
                Source = new Uri("Themes/" + fileName, UriKind.Relative)
            };

            if (oldTheme != null)
            {
                dictionaries.RemoveAt(oldIndex);
            }
            dictionaries.Insert(Math.Min(oldIndex, dictionaries.Count), newTheme);

            IsDark = dark;
        }
    }
}
