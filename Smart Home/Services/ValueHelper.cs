using System;

namespace SmartHome.Services
{
    /// <summary>Безопасное приведение значений, полученных из формы.</summary>
    public static class ValueHelper
    {
        public static string Str(object value)
        {
            return value == null ? null : Convert.ToString(value);
        }

        public static int Int(object value)
        {
            return Convert.ToInt32(value);
        }

        public static int? NullableInt(object value)
        {
            return value == null ? (int?)null : Convert.ToInt32(value);
        }

        public static long Long(object value)
        {
            return Convert.ToInt64(value);
        }

        public static decimal Decimal(object value)
        {
            return Convert.ToDecimal(value);
        }

        public static decimal? NullableDecimal(object value)
        {
            return value == null ? (decimal?)null : Convert.ToDecimal(value);
        }

        public static DateTime DateTime(object value)
        {
            return Convert.ToDateTime(value);
        }

        public static DateTime? NullableDateTime(object value)
        {
            return value == null ? (DateTime?)null : Convert.ToDateTime(value);
        }

        public static bool Bool(object value)
        {
            return value is bool && (bool)value;
        }
    }
}
