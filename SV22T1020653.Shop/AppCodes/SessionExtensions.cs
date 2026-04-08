using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace SV22T1020653.Shop
{
    public static class SessionExtensions
    {
        // Hàm lưu đối tượng vào Session dưới dạng chuỗi JSON
        public static void SetJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        // Hàm đọc chuỗi JSON từ Session và chuyển ngược lại thành đối tượng
        public static T? GetJson<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }
    }
}