using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.DataLayers.SQLServer;
using SV22T1020653.Models.Security;

namespace SV22T1020653.BusinessLayers
{
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository employeeAccountDB;
        private static readonly IUserAccountRepository customerAccountDB;

        static SecurityDataService()
        {
            string connectionString = Configuration.ConnectionString;

            // Khởi tạo cả 2 repository
            employeeAccountDB = new EmployeeAccountRepository(connectionString);
            customerAccountDB = new CustomerAccountRepository(connectionString);
        }

        /// <summary>
        /// Xác thực tài khoản (Hỗ trợ cả Nhân viên và Khách hàng)
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="password"></param>
        /// <param name="isCustomer">True nếu là khách hàng đăng nhập (Shop), False nếu là nhân viên (Admin)</param>
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password, bool isCustomer = false)
        {
            if (isCustomer)
                return await customerAccountDB.AuthorizeAsync(userName, password);

            return await employeeAccountDB.AuthorizeAsync(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        public static async Task<bool> ChangePasswordAsync(string userName, string password, bool isCustomer = false)
        {
            if (isCustomer)
                return await customerAccountDB.ChangePasswordAsync(userName, password);

            return await employeeAccountDB.ChangePasswordAsync(userName, password);
        }
    }
}
//using SV22T1020653.DataLayers.Interfaces;
//using SV22T1020653.DataLayers.SQLServer;
//using SV22T1020653.Models.Security;

//namespace SV22T1020653.BusinessLayers
//{
//    /// <summary>
//    /// Các dịch vụ liên quan đến bảo mật và tài khoản (chỉ dành cho Nhân viên)
//    /// </summary>
//    public static class SecurityDataService
//    {
//        private static readonly IUserAccountRepository employeeAccountDB;

//        static SecurityDataService()
//        {
//            // Lấy chuỗi kết nối từ cấu hình hệ thống
//            string connectionString = Configuration.ConnectionString;
//            employeeAccountDB = new EmployeeAccountRepository(connectionString);
//        }

//        /// <summary>
//        /// Xác thực tài khoản nhân viên
//        /// </summary>
//        /// <param name="userName">Email/Tên đăng nhập</param>
//        /// <param name="password">Mật khẩu (đã mã hóa)</param>
//        /// <returns></returns>
//        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
//        {
//            return await employeeAccountDB.AuthorizeAsync(userName, password);
//        }

//        /// <summary>
//        /// Đổi mật khẩu cho nhân viên
//        /// </summary>
//        /// <param name="userName"></param>
//        /// <param name="password"></param>
//        /// <returns></returns>
//        public static async Task<bool> ChangePasswordAsync(string userName, string password)
//        {
//            return await employeeAccountDB.ChangePasswordAsync(userName, password);
//        }
//    }
//}