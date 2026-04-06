using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oralink.Services
{
    public class DateTimeConverter : JsonConverter<DateTime>
    {
        private readonly string format = "yyyy-MM-dd HH:mm:ss";
        private readonly TimeZoneInfo egyptTimeZone;

        public DateTimeConverter()
        {
            egyptTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo"
            );
        }

        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var str = reader.GetString()!;
            var dt = DateTime.Parse(str, null, System.Globalization.DateTimeStyles.RoundtripKind);

            return dt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                : dt.ToUniversalTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var egyptTime = TimeZoneInfo.ConvertTimeFromUtc(
                value.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
                    : value.ToUniversalTime(),
                egyptTimeZone
            );
            writer.WriteStringValue(egyptTime.ToString(format));
        }
    }

    // ✅ Add this class right here in the same file
    public class NullableDateTimeConverter : JsonConverter<DateTime?>
    {
        private readonly DateTimeConverter _inner = new();

        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            return _inner.Read(ref reader, typeof(DateTime), options);
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNullValue();
                return;
            }

            _inner.Write(writer, value.Value, options);
        }
    }
}