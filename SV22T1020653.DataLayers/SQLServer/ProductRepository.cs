using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Catalog;
using SV22T1020653.Models.Common;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Product data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO Products(ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                               VALUES(@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                               SELECT CAST(SCOPE_IDENTITY() as int);";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE Products 
                               SET ProductName = @ProductName, 
                                   ProductDescription = @ProductDescription, 
                                   SupplierID = @SupplierID, 
                                   CategoryID = @CategoryID, 
                                   Unit = @Unit, 
                                   Price = @Price, 
                                   Photo = @Photo, 
                                   IsSelling = @IsSelling
                               WHERE ProductID = @ProductID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                // Xóa dữ liệu ở bảng liên quan trước khi xóa sản phẩm
                await connection.ExecuteAsync("DELETE FROM ProductPhotos WHERE ProductID = @ProductID", new { productID });
                await connection.ExecuteAsync("DELETE FROM ProductAttributes WHERE ProductID = @ProductID", new { productID });

                string sql = "DELETE FROM Products WHERE ProductID = @ProductID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { productID });
                return rowsAffected > 0;
            }
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM Products WHERE ProductID = @ProductID";
                return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
            }
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM OrderDetails WHERE ProductID = @ProductID) THEN 1 ELSE 0 END";
                return await connection.ExecuteScalarAsync<bool>(sql, new { productID });
            }
        }

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            var result = new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                var parameters = new
                {
                    SearchValue = $"%{input.SearchValue}%",
                    CategoryID = input.CategoryID,
                    SupplierID = input.SupplierID,
                    MinPrice = input.MinPrice,
                    MaxPrice = input.MaxPrice,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                };

                // CẬP NHẬT LẠI ĐIỀU KIỆN SQL:
                // Lưu ý: Dùng AND cho các điều kiện lọc độc lập.
                // Điều kiện giá: Luôn lớn hơn MinPrice. Nếu MaxPrice > 0 mới lọc giới hạn trên.
                string sqlCondition = @"WHERE ((@SearchValue = N'') OR (ProductName LIKE @SearchValue))
                        AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                        AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                        AND (Price >= @MinPrice)
                        AND (@MaxPrice <= 0 OR Price <= @MaxPrice)";

                string sqlCount = $"SELECT COUNT(*) FROM Products {sqlCondition}";
                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

                string sqlData = $@"SELECT * FROM Products 
                            {sqlCondition}
                            ORDER BY ProductName
                            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                var list = await connection.QueryAsync<Product>(sqlData, parameters);
                result.DataItems = list.ToList();
            }
            return result;
        }

        // --- XỬ LÝ ẢNH (ProductPhotos) ---

        /// <summary>
        /// Khớp với interface: ListPhotosAsync (có 's')
        /// </summary>
        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductPhotos WHERE ProductID = @ProductID ORDER BY DisplayOrder";
                return (await connection.QueryAsync<ProductPhoto>(sql, new { productID })).ToList();
            }
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductPhotos WHERE PhotoID = @PhotoID";
                return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID });
            }
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO ProductPhotos(ProductID, Photo, Description, DisplayOrder, IsHidden)
                               VALUES(@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                               SELECT CAST(SCOPE_IDENTITY() as bigint);";
                return await connection.ExecuteScalarAsync<long>(sql, data);
            }
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE ProductPhotos 
                               SET Photo = @Photo, Description = @Description, DisplayOrder = @DisplayOrder, IsHidden = @IsHidden
                               WHERE PhotoID = @PhotoID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "DELETE FROM ProductPhotos WHERE PhotoID = @PhotoID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { photoID });
                return rowsAffected > 0;
            }
        }

        // --- XỬ LÝ THUỘC TÍNH (ProductAttributes) ---

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductAttributes WHERE ProductID = @ProductID ORDER BY DisplayOrder";
                return (await connection.QueryAsync<ProductAttribute>(sql, new { productID })).ToList();
            }
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductAttributes WHERE AttributeID = @AttributeID";
                return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID });
            }
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"INSERT INTO ProductAttributes(ProductID, AttributeName, AttributeValue, DisplayOrder)
                               VALUES(@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                               SELECT CAST(SCOPE_IDENTITY() as bigint);";
                return await connection.ExecuteScalarAsync<long>(sql, data);
            }
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = @"UPDATE ProductAttributes 
                               SET AttributeName = @AttributeName, AttributeValue = @AttributeValue, DisplayOrder = @DisplayOrder
                               WHERE AttributeID = @AttributeID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "DELETE FROM ProductAttributes WHERE AttributeID = @AttributeID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { attributeID });
                return rowsAffected > 0;
            }
        }
    }
}