using System;

namespace SmartHome.Services
{
    public static class TextUtil
    {
        /// <summary>Русская форма множественного числа: 1 объект, 2 объекта, 5 объектов.</summary>
        public static string Plural(int value, string one, string few, string many)
        {
            int mod10 = Math.Abs(value) % 10;
            int mod100 = Math.Abs(value) % 100;

            if (mod10 == 1 && mod100 != 11) return one;
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few;
            return many;
        }
    }
}
