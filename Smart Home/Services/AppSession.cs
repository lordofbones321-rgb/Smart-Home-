using System;
using SmartHome.Models;

namespace SmartHome.Services
{
    /// <summary>Текущая сессия пользователя и роли доступа.</summary>
    public static class AppSession
    {
        public static User CurrentUser { get; private set; }

        public static bool IsAdmin
        {
            get { return CurrentUser != null && CurrentUser.IsAdmin; }
        }

        public static bool IsAuthenticated
        {
            get { return CurrentUser != null; }
        }

        public static event Action UserChanged;

        public static void SignIn(User user)
        {
            CurrentUser = user;
            RaiseUserChanged();
        }

        public static void SignOut()
        {
            CurrentUser = null;
            RaiseUserChanged();
        }

        public static void NotifyUserUpdated()
        {
            RaiseUserChanged();
        }

        private static void RaiseUserChanged()
        {
            var handler = UserChanged;
            if (handler != null) handler();
        }
    }
}
