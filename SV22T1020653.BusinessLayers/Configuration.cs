using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV22T1020653.BusinessLayers
{
    /// <summary>
    /// lưu giữ các thông tin cấu hình  sử dụng trong BusinessLayers
    /// </summary>
    public class Configuration
    {
        private static string _connectionString = "";
        /// <summary>
        /// khởi tạo các cấu hình cho BusinessLayers
        /// (hàm này được gọi trước khi chạy ứng dụng)
        /// </summary>
        /// <param name="connectionString"></param>
        public static void Initialize(string connectionString)
        {
            
            _connectionString = connectionString;
        }
        /// <summary>
        /// lấy chuỗi tham số kết nối CSDL
        /// </summary>
        public static string ConnectionString => _connectionString;
    }
}
