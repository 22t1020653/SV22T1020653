using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Security;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"SELECT CAST(EmployeeID as nvarchar) as UserId, 
                      Email as UserName, 
                      FullName as DisplayName, 
                      Email, 
                      Photo, 
                      RoleNames
               FROM Employees 
               WHERE RTRIM(Email) = @UserName 
                 AND RTRIM(Password) = @Password 
                 AND IsWorking = 1";

                return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { UserName = userName, Password = password });
            }
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "UPDATE Employees SET Password = @Password WHERE Email = @UserName";
                int rowsAffected = await connection.ExecuteAsync(sql, new { UserName = userName, Password = password });
                return rowsAffected > 0;
            }
        }
    }
}