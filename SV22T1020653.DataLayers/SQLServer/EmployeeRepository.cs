using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.HR;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Employee data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"INSERT INTO Employees(FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
                               VALUES(@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
                               SELECT CAST(SCOPE_IDENTITY() as int);";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "DELETE FROM Employees WHERE EmployeeID = @EmployeeID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { EmployeeID = id });
                return rowsAffected > 0;
            }
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT * FROM Employees WHERE EmployeeID = @EmployeeID";
                return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { EmployeeID = id });
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Kiểm tra nhân viên có liên quan đến đơn hàng (người lập đơn) hoặc dữ liệu khác không
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @EmployeeID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { EmployeeID = id });
            }
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Employee>() { Page = input.Page, PageSize = input.PageSize };
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var parameters = new { SearchValue = $"%{input.SearchValue}%", Offset = input.Offset, PageSize = input.PageSize };

                string sqlCount = @"SELECT COUNT(*) FROM Employees 
                                    WHERE (@SearchValue = N'') OR (FullName LIKE @SearchValue) OR (Email LIKE @SearchValue)";
                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

                string sqlData = @"SELECT * FROM Employees 
                                   WHERE (@SearchValue = N'') OR (FullName LIKE @SearchValue) OR (Email LIKE @SearchValue)
                                   ORDER BY FullName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                var list = await connection.QueryAsync<Employee>(sqlData, parameters);
                result.DataItems = list.ToList();
            }
            return result;
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"UPDATE Employees 
                               SET FullName = @FullName, BirthDate = @BirthDate, Address = @Address, 
                                   Phone = @Phone, Email = @Email, Photo = @Photo, IsWorking = @IsWorking
                               WHERE EmployeeID = @EmployeeID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Employees WHERE Email = @Email AND EmployeeID <> @EmployeeID) THEN 1 ELSE 0 END";
                bool isExists = await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, EmployeeID = id });
                return !isExists; // Trả về true nếu email hợp lệ (không tồn tại bản ghi trùng)
            }
        }
    }
}