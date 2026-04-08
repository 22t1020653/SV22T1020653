using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Sales;
using System.Data;

namespace SV22T1020653.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var parameters = new
                {
                    // THÊM DÒNG NÀY: Truyền CustomerID vào tham số truy vấn
                    CustomerID = input.CustomerID,
                    Status = (int)input.Status,
                    FromTime = input.DateFrom,
                    ToTime = input.DateTo,
                    SearchValue = $"%{input.SearchValue}%",
                    Offset = (input.Page - 1) * input.PageSize,
                    PageSize = input.PageSize
                };

                // CẬP NHẬT ĐIỀU KIỆN LỌC: Thêm dòng kiểm tra CustomerID
                string sqlCondition = @"
            WHERE (@CustomerID = 0 OR o.CustomerID = @CustomerID) -- Lọc theo khách hàng
              AND (@Status = 0 OR o.Status = @Status)
              AND (@FromTime IS NULL OR o.OrderTime >= @FromTime)
              AND (@ToTime IS NULL OR o.OrderTime <= @ToTime)
              AND (@SearchValue = N'' 
                   OR c.CustomerName LIKE @SearchValue 
                   OR o.DeliveryProvince LIKE @SearchValue 
                   OR o.DeliveryAddress LIKE @SearchValue 
                   OR e.FullName LIKE @SearchValue)";

                // 1. Câu lệnh đếm tổng số dòng
                string sqlCount = $@"
            SELECT COUNT(*) 
            FROM Orders o
            LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
            LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
            {sqlCondition}";

                result.RowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

                // 2. Câu lệnh lấy dữ liệu phân trang
                string sqlData = $@"
            SELECT o.*, 
                   c.CustomerName, 
                   c.Phone as CustomerPhone, 
                   e.FullName as EmployeeName,
                   (SELECT SUM(Quantity * SalePrice) 
                    FROM OrderDetails 
                    WHERE OrderID = o.OrderID) as SumOfPrice 
            FROM Orders o
            LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
            LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
            {sqlCondition}
            ORDER BY o.OrderTime DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                var list = await connection.QueryAsync<OrderViewInfo>(sqlData, parameters);
                result.DataItems = list.ToList();
            }

            return result;
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"
                    SELECT o.*, c.CustomerName, c.ContactName as CustomerContactName, c.Email as CustomerEmail,
                           c.Phone as CustomerPhone, c.Address as CustomerAddress,
                           e.FullName as EmployeeName,
                           s.ShipperName, s.Phone as ShipperPhone
                    FROM Orders o
                    LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                    LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                    LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                    WHERE o.OrderID = @OrderID";
                return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { OrderID = orderID });
            }
        }

        public async Task<int> AddAsync(Order data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"INSERT INTO Orders(CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, 
                                                  EmployeeID, AcceptTime, ShipperID, ShippedTime, FinishedTime, Status)
                               VALUES(@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, 
                                      @EmployeeID, @AcceptTime, @ShipperID, @ShippedTime, @FinishedTime, @Status);
                               SELECT CAST(SCOPE_IDENTITY() as int);";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"UPDATE Orders 
                               SET CustomerID = @CustomerID, OrderTime = @OrderTime, DeliveryProvince = @DeliveryProvince,
                                   DeliveryAddress = @DeliveryAddress, EmployeeID = @EmployeeID, AcceptTime = @AcceptTime,
                                   ShipperID = @ShipperID, ShippedTime = @ShippedTime, FinishedTime = @FinishedTime, Status = @Status
                               WHERE OrderID = @OrderID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Xóa chi tiết đơn hàng trước khi xóa đơn hàng (đảm bảo ràng buộc)
                await connection.ExecuteAsync("DELETE FROM OrderDetails WHERE OrderID = @OrderID", new { OrderID = orderID });
                int rowsAffected = await connection.ExecuteAsync("DELETE FROM Orders WHERE OrderID = @OrderID", new { OrderID = orderID });
                return rowsAffected > 0;
            }
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"SELECT od.*, p.ProductName, p.Unit, p.Photo
                               FROM OrderDetails od
                               JOIN Products p ON od.ProductID = p.ProductID
                               WHERE od.OrderID = @OrderID";
                var list = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID });
                return list.ToList();
            }
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"SELECT od.*, p.ProductName, p.Unit, p.Photo
                               FROM OrderDetails od
                               JOIN Products p ON od.ProductID = p.ProductID
                               WHERE od.OrderID = @OrderID AND od.ProductID = @ProductID";
                return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID, ProductID = productID });
            }
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"IF EXISTS (SELECT 1 FROM OrderDetails WHERE OrderID = @OrderID AND ProductID = @ProductID)
                                    UPDATE OrderDetails 
                                    SET Quantity = Quantity + @Quantity, SalePrice = @SalePrice
                                    WHERE OrderID = @OrderID AND ProductID = @ProductID
                               ELSE
                                    INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
                                    VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = @"UPDATE OrderDetails 
                               SET Quantity = @Quantity, SalePrice = @SalePrice
                               WHERE OrderID = @OrderID AND ProductID = @ProductID";
                int rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "DELETE FROM OrderDetails WHERE OrderID = @OrderID AND ProductID = @ProductID";
                int rowsAffected = await connection.ExecuteAsync(sql, new { OrderID = orderID, ProductID = productID });
                return rowsAffected > 0;
            }
        }
    }
}