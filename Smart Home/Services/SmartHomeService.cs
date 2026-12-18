using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using Smart_Home;

namespace SmartHome.Services
{
    /// <summary>
    /// Бизнес-операции и правила видимости данных.
    /// Администратор видит все объекты, владелец — только свои.
    /// </summary>
    public static class SmartHomeService
    {
        public const string ConnectionErrorText =
            "Не удалось подключиться к базе данных SmartHomeDB.\n\n" +
            "Проверьте, что:\n" +
            "• служба SQL Server запущена;\n" +
            "• скрипт Database\\SmartHomeDB.sql выполнен;\n" +
            "• строка подключения в App.config указывает на ваш экземпляр сервера.";

        public static User Authenticate(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || password == null) return null;

            string loginText = login.Trim();
            string hash = PasswordHasher.Hash(password);

            using (var db = new SmartHomeDBEntities())
            {
                return db.Users.AsNoTracking().FirstOrDefault(u => u.Login == loginText && u.Password == hash);
            }
        }

        public static User Register(string login, string fio, string password)
        {
            login = (login ?? string.Empty).Trim();
            fio = (fio ?? string.Empty).Trim();

            if (login.Length < 3) throw new InvalidOperationException("Логин должен содержать не менее 3 символов.");
            if (fio.Length < 5) throw new InvalidOperationException("Укажите фамилию, имя и отчество полностью.");
            if (string.IsNullOrEmpty(password) || password.Length < 5)
                throw new InvalidOperationException("Пароль должен содержать не менее 5 символов.");

            using (var db = new SmartHomeDBEntities())
            {
                if (db.Users.Any(u => u.Login == login))
                    throw new InvalidOperationException("Пользователь с таким логином уже зарегистрирован.");

                var user = new User
                {
                    Login = login,
                    FIO = fio,
                    Password = PasswordHasher.Hash(password),
                    Role = "User",
                    Photo = null
                };
                db.Users.Add(user);
                db.SaveChanges();
                return user;
            }
        }

        // ------------------------------------------------------------ Видимость

        public static IQueryable<Home> Homes(SmartHomeDBEntities db)
        {
            var query = db.Homes.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(h => h.UserID == userId);
        }

        public static IQueryable<Room> Rooms(SmartHomeDBEntities db)
        {
            var query = db.Rooms.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(r => r.Home.UserID == userId);
        }

        public static IQueryable<Device> Devices(SmartHomeDBEntities db)
        {
            var query = db.Devices.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(d => d.Room.Home.UserID == userId);
        }

        public static IQueryable<Scenario> Scenarios(SmartHomeDBEntities db)
        {
            var query = db.Scenarios.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(s => s.UserID == userId);
        }

        public static IQueryable<DeviceEvent> Events(SmartHomeDBEntities db)
        {
            var query = db.DeviceEvents.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(e => e.Device.Room.Home.UserID == userId);
        }

        public static IQueryable<SensorReading> Readings(SmartHomeDBEntities db)
        {
            var query = db.SensorReadings.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(r => r.Device.Room.Home.UserID == userId);
        }

        public static IQueryable<Payment> Payments(SmartHomeDBEntities db)
        {
            var query = db.Payments.AsQueryable();
            if (AppSession.IsAdmin) return query;
            int userId = RequireUserId();
            return query.Where(p => p.UserID == userId);
        }

        public static IQueryable<User> Users(SmartHomeDBEntities db)
        {
            if (!AppSession.IsAdmin && AppSession.CurrentUser != null)
            {
                int currentId = AppSession.CurrentUser.ID;
                return db.Users.Where(u => u.ID == currentId);
            }
            return db.Users.AsQueryable();
        }

        public static int RequireUserId()
        {
            if (AppSession.CurrentUser == null)
                throw new InvalidOperationException("Сессия пользователя не найдена.");
            return AppSession.CurrentUser.ID;
        }

        // ------------------------------------------------------------ Сценарии

        /// <summary>Выполняет сценарий: создаёт событие для каждого устройства владельца.</summary>
        public static int ExecuteScenario(int scenarioId)
        {
            using (var db = new SmartHomeDBEntities())
            {
                var scenario = db.Scenarios.AsNoTracking().FirstOrDefault(s => s.ID == scenarioId);
                if (scenario == null) throw new InvalidOperationException("Сценарий не найден.");
                if (!AppSession.IsAdmin && AppSession.CurrentUser.ID != scenario.UserID)
                    throw new UnauthorizedAccessException("Недостаточно прав для запуска этого сценария.");
                if (!scenario.IsActive)
                    throw new InvalidOperationException("Сценарий выключен. Сначала включите его.");

                var devices = db.Devices
                    .Where(d => d.Room.Home.UserID == scenario.UserID)
                    .ToList();

                DateTime now = DateTime.Now;
                foreach (var device in devices)
                {
                    db.DeviceEvents.Add(new DeviceEvent
                    {
                        DeviceID = device.ID,
                        ScenarioID = scenario.ID,
                        EventDate = now,
                        EventType = "ScenarioExecuted",
                        Description = "Сценарий «" + scenario.Name + "» выполнен",
                        OldValue = null,
                        NewValue = "Выполнен"
                    });
                }

                db.SaveChanges();
                return devices.Count;
            }
        }

        public static void DeleteScenario(int scenarioId)
        {
            using (var db = new SmartHomeDBEntities())
            using (var transaction = db.Database.BeginTransaction())
            {
                var scenario = db.Scenarios.Find(scenarioId);
                if (scenario == null) return;

                var events = db.DeviceEvents.Where(e => e.ScenarioID == scenarioId).ToList();
                foreach (var item in events) item.ScenarioID = null;
                db.SaveChanges();

                db.Scenarios.Remove(scenario);
                db.SaveChanges();
                transaction.Commit();
            }
        }

        // --------------------------------------------------------- Пользователи

        public static void DeleteUser(int userId)
        {
            if (AppSession.CurrentUser != null && AppSession.CurrentUser.ID == userId)
                throw new InvalidOperationException("Нельзя удалить собственную учётную запись.");

            using (var db = new SmartHomeDBEntities())
            using (var transaction = db.Database.BeginTransaction())
            {
                var user = db.Users.Find(userId);
                if (user == null) return;

                // События могут ссылаться на сценарии удаляемого пользователя.
                var relatedEvents = db.DeviceEvents
                    .Where(e => e.Scenario != null && e.Scenario.UserID == userId)
                    .ToList();
                foreach (var item in relatedEvents) item.ScenarioID = null;
                db.SaveChanges();

                db.Users.Remove(user);
                db.SaveChanges();
                transaction.Commit();
            }
        }

        // ----------------------------------------------------------- Справочники

        public static void DeleteDeviceType(int typeId)
        {
            using (var db = new SmartHomeDBEntities())
            {
                if (db.Devices.Any(d => d.DeviceTypeID == typeId))
                    throw new InvalidOperationException("Нельзя удалить тип: к нему привязаны устройства.");
                var item = db.DeviceTypes.Find(typeId);
                if (item != null)
                {
                    db.DeviceTypes.Remove(item);
                    db.SaveChanges();
                }
            }
        }

        public static void DeleteCategory(int categoryId)
        {
            using (var db = new SmartHomeDBEntities())
            {
                if (db.Payments.Any(p => p.CategoryID == categoryId))
                    throw new InvalidOperationException("Нельзя удалить категорию: по ней уже есть платежи.");
                var item = db.Categories.Find(categoryId);
                if (item != null)
                {
                    db.Categories.Remove(item);
                    db.SaveChanges();
                }
            }
        }

        // ---------------------------------------------------------- Ошибки БД

        public static bool IsConnectionError(Exception ex)
        {
            var sql = FindSqlException(ex);
            if (sql != null)
            {
                return sql.Number == 4060 || sql.Number == 18456 || sql.Number == 53 ||
                       sql.Number == 40 || sql.Number == 10053 || sql.Number == 10054 ||
                       sql.Number == 233 || sql.Number == 64;
            }

            var baseException = ex == null ? null : ex.GetBaseException();
            if (baseException == null) return false;
            string message = baseException.Message ?? string.Empty;
            return baseException is SqlException ||
                   message.IndexOf("network-related", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("network related", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("error: 40", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("error: 26", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("SmartHomeDB", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string DescribeError(Exception ex)
        {
            if (ex == null) return "Неизвестная ошибка.";
            if (IsConnectionError(ex)) return ConnectionErrorText;

            var sql = FindSqlException(ex);
            if (sql != null)
            {
                switch (sql.Number)
                {
                    case 2601:
                    case 2627:
                        return "Запись с такими уникальными данными уже существует (например, логин или серийный номер).";
                    case 547:
                        return "Операция нарушает целостность данных: на запись ссылаются другие объекты либо указано недопустимое значение.";
                    case 515:
                        return "Не заполнено обязательное поле.";
                    case 2628:
                    case 8152:
                        return "Слишком длинное значение для одного из полей.";
                    case 8115:
                        return "Число вне допустимого диапазона.";
                    case 242:
                    case 241:
                        return "Некорректный формат даты или времени.";
                }
            }

            if (ex is InvalidOperationException || ex is ArgumentException)
                return ex.Message;

            var baseException = ex.GetBaseException();
            return "Не удалось выполнить операцию.\n\n" + (baseException == null ? ex.Message : baseException.Message);
        }

        private static SqlException FindSqlException(Exception ex)
        {
            Exception current = ex;
            while (current != null)
            {
                var sql = current as SqlException;
                if (sql != null) return sql;
                current = current.InnerException;
            }
            return null;
        }
    }
}

