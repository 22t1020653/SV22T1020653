using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.DataLayers.SQLServer;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.HR;

namespace SV22T1020653.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến nhân sự của hệ thống    
    /// </summary>
    public static class HRDataService
    {
        private static readonly IEmployeeRepository employeeDB;

        /// <summary>
        /// Constructor
        /// </summary>
        static HRDataService()
        {
            employeeDB = new EmployeeRepository(Configuration.ConnectionString);
        }

        #region Employee

        /// <summary>
        /// Tìm kiếm và lấy danh sách nhân viên dưới dạng phân trang.
        /// </summary>
        /// <param name="input">
        /// Thông tin tìm kiếm và phân trang (từ khóa tìm kiếm, trang cần hiển thị, số dòng mỗi trang).
        /// </param>
        /// <returns>
        /// Kết quả tìm kiếm dưới dạng danh sách nhân viên có phân trang.
        /// </returns>
        public static async Task<PagedResult<Employee>> ListEmployeesAsync(PaginationSearchInput input)
        {
            return await employeeDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một nhân viên dựa vào mã nhân viên.
        /// </summary>
        /// <param name="employeeID">Mã nhân viên cần tìm.</param>
        /// <returns>
        /// Đối tượng Employee nếu tìm thấy, ngược lại trả về null.
        /// </returns>
        public static async Task<Employee?> GetEmployeeAsync(int employeeID)
        {
            return await employeeDB.GetAsync(employeeID);
        }

        /// <summary>
        /// Bổ sung một nhân viên mới vào hệ thống.
        /// </summary>
        /// <param name="data">Thông tin nhân viên cần bổ sung.</param>
        /// <returns>Mã nhân viên được tạo mới.</returns>
        public static async Task<int> AddEmployeeAsync(Employee data)
        {
            // 1. Kiểm tra null
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            // 2. Kiểm tra tên
            if (string.IsNullOrWhiteSpace(data.FullName))
                throw new ArgumentException("Họ tên không được để trống");

            // 3. Kiểm tra email
            if (string.IsNullOrWhiteSpace(data.Email))
                throw new ArgumentException("Email không được để trống");

            // 4. Chuẩn hóa dữ liệu
            data.FullName = data.FullName.Trim();
            data.Address = data.Address?.Trim();
            data.Phone = data.Phone?.Trim();
            data.Email = data.Email.Trim();

            // 5. Kiểm tra email hợp lệ (không trùng)
            if (!await employeeDB.ValidateEmailAsync(data.Email, 0))
                throw new ArgumentException("Email đã tồn tại");

            return await employeeDB.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin của một nhân viên.
        /// </summary>
        /// <param name="data">Thông tin nhân viên cần cập nhật.</param>
        /// <returns>
        /// True nếu cập nhật thành công, ngược lại False.
        /// </returns>
        public static async Task<bool> UpdateEmployeeAsync(Employee data)
        {
            // 1. Kiểm tra null
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            // 2. Kiểm tra ID
            if (data.EmployeeID <= 0)
                throw new ArgumentException("Mã nhân viên không hợp lệ");

            // 3. Kiểm tra tên
            if (string.IsNullOrWhiteSpace(data.FullName))
                throw new ArgumentException("Họ tên không được để trống");

            // 4. Kiểm tra email
            if (string.IsNullOrWhiteSpace(data.Email))
                throw new ArgumentException("Email không được để trống");

            // 5. Chuẩn hóa dữ liệu
            data.FullName = data.FullName.Trim();
            data.Address = data.Address?.Trim();
            data.Phone = data.Phone?.Trim();
            data.Email = data.Email.Trim();

            // 6. Kiểm tra tồn tại
            var oldData = await employeeDB.GetAsync(data.EmployeeID);
            if (oldData == null)
                return false;

            // 7. Kiểm tra email hợp lệ (không trùng với người khác)
            if (!await employeeDB.ValidateEmailAsync(data.Email, data.EmployeeID))
                throw new ArgumentException("Email đã tồn tại");

            return await employeeDB.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa một nhân viên dựa vào mã nhân viên.
        /// </summary>
        /// <param name="employeeID">Mã nhân viên cần xóa.</param>
        /// <returns>
        /// True nếu xóa thành công, False nếu nhân viên đang được sử dụng
        /// hoặc việc xóa không thực hiện được.
        /// </returns>
        public static async Task<bool> DeleteEmployeeAsync(int employeeID)
        {
            if (await employeeDB.IsUsedAsync(employeeID))
                return false;

            return await employeeDB.DeleteAsync(employeeID);
        }

        /// <summary>
        /// Kiểm tra xem một nhân viên có đang được sử dụng trong dữ liệu hay không.
        /// </summary>
        /// <param name="employeeID">Mã nhân viên cần kiểm tra.</param>
        /// <returns>
        /// True nếu nhân viên đang được sử dụng, ngược lại False.
        /// </returns>
        public static async Task<bool> IsUsedEmployeeAsync(int employeeID)
        {
            return await employeeDB.IsUsedAsync(employeeID);
        }

        /// <summary>
        /// Kiểm tra xem email của nhân viên có hợp lệ không
        /// (không bị trùng với email của nhân viên khác).
        /// </summary>
        /// <param name="email">Địa chỉ email cần kiểm tra.</param>
        /// <param name="employeeID">
        /// Nếu employeeID = 0: kiểm tra email đối với nhân viên mới.
        /// Nếu employeeID khác 0: kiểm tra email của nhân viên có mã là employeeID.
        /// </param>
        /// <returns>
        /// True nếu email hợp lệ (không trùng), ngược lại False.
        /// </returns>
        public static async Task<bool> ValidateEmployeeEmailAsync(string email, int employeeID = 0)
        {
            // 1. Kiểm tra null / rỗng
            if (string.IsNullOrWhiteSpace(email))
                return false;

            // 2. Chuẩn hóa dữ liệu
            email = email.Trim();

            // 3. Kiểm tra định dạng email (cơ bản)
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                if (addr.Address != email)
                    return false;
            }
            catch
            {
                return false;
            }

            // 4. Kiểm tra trùng email trong hệ thống
            return await employeeDB.ValidateEmailAsync(email, employeeID);
        }

        #endregion
    }
}