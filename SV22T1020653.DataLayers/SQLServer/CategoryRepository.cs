using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Catalog;
using SV22T1020653.Models.Common;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL</param>
        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm một loại hàng mới
        /// </summary>
        public async Task<int> AddAsync(Category data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO Categories(CategoryName, Description)
                               VALUES(@CategoryName, @Description);
                               SELECT CAST(SCOPE_IDENTITY() as int);";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        /// <summary>
        /// Xóa loại hàng theo mã
        /// </summary>
        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "DELETE FROM Categories WHERE CategoryID = @CategoryID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { CategoryID = id });
                return rowsAffected > 0;
            }
        }

        /// <summary>
        /// Lấy thông tin một loại hàng theo mã
        /// </summary>
        public async Task<Category?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM Categories WHERE CategoryID = @CategoryID";
                return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { CategoryID = id });
            }
        }

        /// <summary>
        /// Kiểm tra xem loại hàng hiện có đang được sử dụng (liên kết) bởi bảng khác (ví dụ: Products) không
        /// </summary>
        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                // Giả sử kiểm tra sự tồn tại của loại hàng trong bảng Products
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Products WHERE CategoryID = @CategoryID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { CategoryID = id });
            }
        }

        /// <summary>
        /// Tìm kiếm và phân trang danh sách loại hàng
        /// </summary>
        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Category>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                string searchValue = $"%{input.SearchValue}%";

                // Truy vấn đếm tổng số dòng thỏa điều kiện tìm kiếm
                string sqlCount = @"SELECT COUNT(*) FROM Categories 
                                    WHERE (@SearchValue = '') OR (CategoryName LIKE @SearchValue)";

                // Truy vấn lấy dữ liệu phân trang (Sử dụng OFFSET - FETCH cho SQL Server 2012+)
                string sqlData = @"SELECT * FROM Categories 
                                   WHERE (@SearchValue = '') OR (CategoryName LIKE @SearchValue)
                                   ORDER BY CategoryID
                                   OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                // Xử lý trường hợp không phân trang (PageSize = 0)
                if (input.PageSize == 0)
                {
                    sqlData = @"SELECT * FROM Categories 
                                WHERE (@SearchValue = '') OR (CategoryName LIKE @SearchValue)
                                ORDER BY CategoryID";
                }

                var parameters = new
                {
                    SearchValue = searchValue,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                };

                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);
                var list = await connection.QueryAsync<Category>(sqlData, parameters);
                result.DataItems = list.ToList();
            }

            return result;
        }

        /// <summary>
        /// Cập nhật thông tin loại hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Category data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE Categories 
                               SET CategoryName = @CategoryName, 
                                   Description = @Description
                               WHERE CategoryID = @CategoryID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }
    }
}