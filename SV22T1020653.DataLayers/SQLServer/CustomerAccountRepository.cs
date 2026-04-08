using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Security;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Sử dụng ISNULL để xử lý các trường có thể bị NULL trong DB
                string sql = @"SELECT CAST(CustomerID as nvarchar) as UserId, 
                                      Email as UserName, 
                                      CustomerName as DisplayName, 
                                      Email, 
                                      N'' as Photo, 
                                      N'customer' as RoleNames,
                                      ISNULL(Phone, N'') as Phone,
                                      ISNULL(Province, N'') as Province,
                                      ISNULL(Address, N'') as Address
                               FROM Customers 
                               WHERE Email = @UserName 
                                 AND Password = @Password 
                                 AND ISNULL(IsLocked, 0) = 0"; // Xử lý nếu IsLocked bị NULL thì coi như không khóa

                return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql,
                             new { UserName = userName, Password = password });
            }
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "UPDATE Customers SET Password = @Password WHERE Email = @UserName";
                int rowsAffected = await connection.ExecuteAsync(sql, new { UserName = userName, Password = password });
                return rowsAffected > 0;
            }
        }
    }
}