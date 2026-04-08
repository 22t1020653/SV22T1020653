using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho thực thể Shipper trên SQL Server
    /// </summary>
    public class ShipperRepository : IGenericRepository<Shipper>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến cơ sở dữ liệu</param>
        public ShipperRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Shipper data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"INSERT INTO Shippers(ShipperName, Phone)
                               VALUES(@ShipperName, @Phone);
                               SELECT CAST(SCOPE_IDENTITY() as int);";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "DELETE FROM Shippers WHERE ShipperID = @ShipperID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { ShipperID = id });
                return rowsAffected > 0;
            }
        }

        public async Task<Shipper?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT * FROM Shippers WHERE ShipperID = @ShipperID";
                return await connection.QueryFirstOrDefaultAsync<Shipper>(sql, new { ShipperID = id });
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Kiểm tra xem mã Shipper có tồn tại trong bảng Orders (Đơn hàng) hay không
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE ShipperID = @ShipperID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { ShipperID = id });
            }
        }

        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Shipper>()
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
                string sqlCount = @"SELECT COUNT(*) FROM Shippers 
                                    WHERE (@SearchValue = N'') OR (ShipperName LIKE @SearchValue)";
                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

                // Lấy dữ liệu của trang hiện tại
                string sqlData = @"SELECT * FROM Shippers 
                                   WHERE (@SearchValue = N'') OR (ShipperName LIKE @SearchValue)
                                   ORDER BY ShipperName
                                   OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                // Nếu PageSize <= 0 thì lấy toàn bộ (không phân trang)
                if (input.PageSize <= 0)
                {
                    sqlData = @"SELECT * FROM Shippers 
                                WHERE (@SearchValue = N'') OR (ShipperName LIKE @SearchValue)
                                ORDER BY ShipperName";
                }

                var list = await connection.QueryAsync<Shipper>(sqlData, parameters);
                result.DataItems = list.ToList();
            }

            return result;
        }

        public async Task<bool> UpdateAsync(Shipper data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"UPDATE Shippers 
                               SET ShipperName = @ShipperName, Phone = @Phone 
                               WHERE ShipperID = @ShipperID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }
    }
}