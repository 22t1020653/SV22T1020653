using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho nhà cung cấp (Supplier) trên SQL Server
    /// </summary>
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo Repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString"></param>
        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Supplier data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"INSERT INTO Suppliers(SupplierName, ContactName, Province, Address, Phone, Email)
                               VALUES(@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                               SELECT CAST(SCOPE_IDENTITY() as int);";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "DELETE FROM Suppliers WHERE SupplierID = @SupplierID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { SupplierID = id });
                return rowsAffected > 0;
            }
        }

        public async Task<Supplier?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT * FROM Suppliers WHERE SupplierID = @SupplierID";
                return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { SupplierID = id });
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Kiểm tra xem nhà cung cấp có mặt hàng nào liên quan không
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Products WHERE SupplierID = @SupplierID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { SupplierID = id });
            }
        }

        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Supplier>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var parameters = new
                {
                    SearchValue = $"%{input.SearchValue}%",
                    Offset = input.Offset,
                    PageSize = input.PageSize
                };

                // Đếm tổng số dòng khớp điều kiện tìm kiếm
                string sqlCount = @"SELECT COUNT(*) FROM Suppliers 
                                    WHERE (@SearchValue = N'') 
                                       OR (SupplierName LIKE @SearchValue)
                                       OR (ContactName LIKE @SearchValue)";
                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

                // Lấy dữ liệu phân trang
                string sqlData = @"SELECT * FROM Suppliers 
                                   WHERE (@SearchValue = N'') 
                                      OR (SupplierName LIKE @SearchValue)
                                      OR (ContactName LIKE @SearchValue)
                                   ORDER BY SupplierName
                                   OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                // Trường hợp PageSize = 0 (Lấy tất cả)
                if (input.PageSize <= 0)
                {
                    sqlData = @"SELECT * FROM Suppliers 
                                WHERE (@SearchValue = N'') 
                                   OR (SupplierName LIKE @SearchValue)
                                   OR (ContactName LIKE @SearchValue)
                                ORDER BY SupplierName";
                }

                var list = await connection.QueryAsync<Supplier>(sqlData, parameters);
                result.DataItems = list.ToList();
            }

            return result;
        }

        public async Task<bool> UpdateAsync(Supplier data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"UPDATE Suppliers 
                               SET SupplierName = @SupplierName, 
                                   ContactName = @ContactName, 
                                   Province = @Province, 
                                   Address = @Address, 
                                   Phone = @Phone, 
                                   Email = @Email 
                               WHERE SupplierID = @SupplierID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }
    }
}