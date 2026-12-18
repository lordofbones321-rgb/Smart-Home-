using System;
using System.Windows;

namespace SmartHome.Services
{
    /// <summary>Общие диалоги и вспомогательные методы для страниц.</summary>
    public static class Ui
    {
        public static Window Owner(FrameworkElement context)
        {
            return context == null ? null : Window.GetWindow(context);
        }

        public static void ShowError(FrameworkElement context, Exception exception)
        {
            var owner = Owner(context);
            string text = SmartHomeService.DescribeError(exception);
            if (owner != null)
                MessageBox.Show(owner, text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            else
                MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public static void ShowError(FrameworkElement context, string message)
        {
            var owner = Owner(context);
            if (owner != null)
                MessageBox.Show(owner, message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            else
                MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public static void Warn(FrameworkElement context, string message)
        {
            var owner = Owner(context);
            if (owner != null)
                MessageBox.Show(owner, message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            else
                MessageBox.Show(message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public static void Info(FrameworkElement context, string message, string title = "Smart Home")
        {
            var owner = Owner(context);
            if (owner != null)
                MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
            else
                MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static bool Confirm(FrameworkElement context, string message, string title = "Подтверждение")
        {
            var owner = Owner(context);
            var result = owner != null
                ? MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
                : MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            return result == MessageBoxResult.Yes;
        }
    }
}
