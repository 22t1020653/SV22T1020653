using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        //public async Task<int> AddAsync(Customer data)
        //{
        //    using (var connection = new SqlConnection(_connectionString))
        //    {
        //        await connection.OpenAsync();
        //        string sql = @"INSERT INTO Customers(CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
        //                       VALUES(@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);
        //                       SELECT CAST(SCOPE_IDENTITY() as int);";
        //        return await connection.ExecuteScalarAsync<int>(sql, data);
        //    }
        //}

        public async Task<int> AddAsync(Customer data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Bổ sung cột Password vào danh sách fields và values
                string sql = @"INSERT INTO Customers(CustomerName, ContactName, Province, Address, 
                                             Phone, Email, Password, IsLocked)
                       VALUES(@CustomerName, @ContactName, @Province, @Address, 
                              @Phone, @Email, @Password, @IsLocked);
                       
                       SELECT CAST(SCOPE_IDENTITY() as int);";

                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "DELETE FROM Customers WHERE CustomerID = @CustomerID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { CustomerID = id });
                return rowsAffected > 0;
            }
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT * FROM Customers WHERE CustomerID = @CustomerID";
                return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { CustomerID = id });
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Kiểm tra xem khách hàng có đơn hàng nào không
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE CustomerID = @CustomerID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { CustomerID = id });
            }
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Customer>() { Page = input.Page, PageSize = input.PageSize };
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var parameters = new { SearchValue = $"%{input.SearchValue}%", Offset = input.Offset, PageSize = input.PageSize };

                string sqlCount = @"SELECT COUNT(*) FROM Customers 
                                    WHERE (@SearchValue = N'') OR (CustomerName LIKE @SearchValue) OR (ContactName LIKE @SearchValue)";
                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

                string sqlData = @"SELECT * FROM Customers 
                                   WHERE (@SearchValue = N'') OR (CustomerName LIKE @SearchValue) OR (ContactName LIKE @SearchValue)
                                   ORDER BY CustomerName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                var list = await connection.QueryAsync<Customer>(sqlData, parameters);
                result.DataItems = list.ToList();
            }
            return result;
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"UPDATE Customers 
                               SET CustomerName = @CustomerName, ContactName = @ContactName, Province = @Province, 
                                   Address = @Address, Phone = @Phone, Email = @Email, IsLocked = @IsLocked
                               WHERE CustomerID = @CustomerID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Customers WHERE Email = @Email AND CustomerID <> @CustomerID) THEN 1 ELSE 0 END";
                return !await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, CustomerID = id });
            }
        }
    }
}