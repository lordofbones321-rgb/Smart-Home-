using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace Smart_Home
{
    // Совместимость сгенерированной EDMX-модели с кодом приложения:
    // множественные имена навигаций и вычисляемые свойства для интерфейса.

    public partial class SmartHomeDBEntities
    {
        public DbSet<User> Users { get { return User; } }
        public DbSet<Home> Homes { get { return Home; } }
        public DbSet<Room> Rooms { get { return Room; } }
        public DbSet<Category> Categories { get { return Category; } }
        public DbSet<Device> Devices { get { return Device; } }
        public DbSet<DeviceEvent> DeviceEvents { get { return DeviceEvent; } }
        public DbSet<DeviceType> DeviceTypes { get { return DeviceType; } }
        public DbSet<Payment> Payments { get { return Payment; } }
        public DbSet<Scenario> Scenarios { get { return Scenario; } }
        public DbSet<SensorReading> SensorReadings { get { return SensorReading; } }
    }

    public partial class User
    {
        public ICollection<Home> Homes { get { return Home; } }
        public ICollection<Scenario> Scenarios { get { return Scenario; } }
        public ICollection<Payment> Payments { get { return Payment; } }

        public bool IsAdmin
        {
            get { return string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase); }
        }

        public string RoleDisplay
        {
            get { return IsAdmin ? "Администратор" : "Владелец"; }
        }

        public string Initials
        {
            get
            {
                var parts = (FIO ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return "?";
                if (parts.Length == 1) return char.ToUpper(parts[0][0]).ToString();
                return string.Concat(char.ToUpper(parts[0][0]), char.ToUpper(parts[1][0]));
            }
        }

        public string FirstName
        {
            get
            {
                var parts = (FIO ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1) return parts[1];
                return parts.Length == 1 ? parts[0] : "пользователь";
            }
        }
    }

    public partial class Home
    {
        public ICollection<Room> Rooms { get { return Room; } }

        public string AreaText
        {
            get { return Area.HasValue ? Area.Value.ToString("0.##") + " м²" : "—"; }
        }

        public int RoomsCount
        {
            get { return Room == null ? 0 : Room.Count; }
        }

        public int DevicesCount
        {
            get
            {
                return Room == null
                    ? 0
                    : Room.Sum(r => r.Device == null ? 0 : r.Device.Count);
            }
        }
    }

    public partial class Room
    {
        public ICollection<Device> Devices { get { return Device; } }

        public string AreaText
        {
            get { return Area.HasValue ? Area.Value.ToString("0.##") + " м²" : "—"; }
        }

        public string FloorText
        {
            get { return Floor.HasValue ? Floor.Value.ToString() : "—"; }
        }
    }

    public partial class DeviceType
    {
        public ICollection<Device> Devices { get { return Device; } }

        public int DevicesCount
        {
            get { return Device == null ? 0 : Device.Count; }
        }
    }

    public partial class Device
    {
        public ICollection<DeviceEvent> DeviceEvents { get { return DeviceEvent; } }
        public ICollection<SensorReading> SensorReadings { get { return SensorReading; } }

        public string StatusDisplay
        {
            get
            {
                switch (Status)
                {
                    case "Online": return "В сети";
                    case "Offline": return "Не в сети";
                    case "Maintenance": return "Обслуживание";
                    default: return Status ?? "—";
                }
            }
        }

        public bool IsOnline
        {
            get { return string.Equals(Status, "Online", StringComparison.OrdinalIgnoreCase); }
        }

        public string Subtitle
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Model)) return SerialNumber ?? string.Empty;
                return Model + " · " + SerialNumber;
            }
        }
    }

    public partial class Scenario
    {
        public ICollection<DeviceEvent> DeviceEvents { get { return DeviceEvent; } }

        public string TriggerTypeDisplay
        {
            get
            {
                switch (TriggerType)
                {
                    case "Time": return "По времени";
                    case "Sensor": return "По датчику";
                    case "Manual": return "Вручную";
                    default: return TriggerType ?? "—";
                }
            }
        }

        public string TriggerSummary
        {
            get
            {
                if (string.IsNullOrWhiteSpace(TriggerValue)) return TriggerTypeDisplay;
                return TriggerTypeDisplay + " · " + TriggerValue;
            }
        }

        public string StatusText
        {
            get { return IsActive ? "Активен" : "Выключен"; }
        }

        public string DescriptionText
        {
            get
            {
                return string.IsNullOrWhiteSpace(Description) ? "Описание не задано." : Description;
            }
        }
    }

    public partial class DeviceEvent
    {
        public string EventTypeDisplay
        {
            get
            {
                switch (EventType)
                {
                    case "StatusChanged": return "Статус изменён";
                    case "ScenarioExecuted": return "Сценарий выполнен";
                    case "SensorAlert": return "Показание датчика";
                    case "Alarm": return "Тревога";
                    case "Access": return "Доступ";
                    case "Manual": return "Ручное событие";
                    case "Maintenance": return "Обслуживание";
                    default: return EventType ?? "Событие";
                }
            }
        }

        public string ScenarioName
        {
            get { return Scenario == null ? "—" : Scenario.Name; }
        }
    }

    public partial class SensorReading
    {
        public string ValueText
        {
            get { return Value.ToString("0.####") + " " + (Unit ?? string.Empty); }
        }
    }

    public partial class Category
    {
        public ICollection<Payment> Payments { get { return Payment; } }

        public int PaymentsCount
        {
            get { return Payment == null ? 0 : Payment.Count; }
        }
    }

    public partial class Payment
    {
        public string CategoryName
        {
            get { return Category == null ? "—" : Category.Name; }
        }
    }
}
