using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.DataLayers.SQLServer;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Sales;

namespace SV22T1020653.BusinessLayers
{
    public static class SalesDataService
    {
        private static readonly IOrderRepository orderDB;

        static SalesDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        #region Order Management

        public static async Task<PagedResult<OrderViewInfo>> ListOrdersAsync(OrderSearchInput input)
        {
            return await orderDB.ListAsync(input);
        }

        public static async Task<OrderViewInfo?> GetOrderAsync(int orderID)
        {
            return await orderDB.GetAsync(orderID);
        }

        //public static async Task<int> AddOrderAsync(int customerID, string deliveryProvince, string deliveryAddress)
        //{
        //    var order = new Order()
        //    {
        //        CustomerID = customerID == 0 ? null : customerID,
        //        DeliveryProvince = deliveryProvince,
        //        DeliveryAddress = deliveryAddress,
        //        Status = OrderStatusEnum.New,
        //        OrderTime = DateTime.Now
        //    };
        //    return await orderDB.AddAsync(order);
        //}

        // Tầng Business: Chỉ nhận dữ liệu và lưu, không quan tâm dữ liệu lấy từ đâu (Session hay Mobile App)
        public static async Task<int> AddOrderAsync(int customerID,
                                                    string deliveryProvince,
                                                    string deliveryAddress,
                                                    List<SV22T1020653.Models.Sales.OrderDetailViewInfo> cartItems) // Nhận danh sách ở đây
        {
            if (cartItems == null || !cartItems.Any()) return 0;

            var order = new Order()
            {
                CustomerID = customerID,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatusEnum.New,
                OrderTime = DateTime.Now
            };

            int orderID = await orderDB.AddAsync(order);

            if (orderID > 0)
            {
                foreach (var item in cartItems)
                {
                    await orderDB.AddDetailAsync(new OrderDetail()
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    });
                }
            }
            return orderID;
        }
        /// <summary>
        /// Xóa đơn hàng (Chỉ cho phép xóa nếu đơn hàng đang ở trạng thái Vừa lập)
        /// </summary>
        public static async Task<bool> DeleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null) return false;

            // Chỉ trạng thái New (1) mới được xóa
            if (order.Status != OrderStatusEnum.New)
                return false;

            return await orderDB.DeleteAsync(orderID);
        }

        #endregion

        #region Order Status Processing (Xử lý trạng thái)

        /// <summary>
        /// Duyệt đơn hàng (Chấp nhận đơn hàng)
        /// </summary>
        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New)
                return false;

            order.Status = OrderStatusEnum.Accepted;
            order.AcceptTime = DateTime.Now;
            order.EmployeeID = employeeID; // Lưu ID nhân viên xử lý

            return await orderDB.UpdateAsync(order);
        }


        /// <summary>
        /// Xác nhận chuyển hàng (Gán Shipper và chuyển trạng thái Đang giao)
        /// </summary>
        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Accepted)
                return false;

            order.Status = OrderStatusEnum.Shipping;
            order.ShipperID = shipperID;
            order.ShippedTime = DateTime.Now;
            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Hoàn tất đơn hàng (Giao hàng thành công)
        /// </summary>
        public static async Task<bool> FinishOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Shipping)
                return false;

            order.Status = OrderStatusEnum.Completed;
            order.FinishedTime = DateTime.Now;
            return await orderDB.UpdateAsync(order);
        }

        /// <summary>
        /// Từ chối đơn hàng
        /// </summary>
        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New)
                return false;

            order.Status = OrderStatusEnum.Rejected;
            order.FinishedTime = DateTime.Now;
            order.EmployeeID = employeeID; // Lưu ID nhân viên xử lý

            return await orderDB.UpdateAsync(order);
        }
        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        public static async Task<bool> CancelOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null) return false;

            // Đơn hàng chỉ có thể hủy nếu chưa giao hàng (New hoặc Accepted)
            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                return false;

            order.Status = OrderStatusEnum.Cancelled;
            order.FinishedTime = DateTime.Now;
            return await orderDB.UpdateAsync(order);
        }

        #endregion

        #region Order Details Management

        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            return await orderDB.ListDetailsAsync(orderID);
        }

        public static async Task<bool> AddDetailAsync(OrderDetail data)
        {
            var order = await orderDB.GetAsync(data.OrderID);
            if (order == null || order.Status != OrderStatusEnum.New)
                return false;

            return await orderDB.AddDetailAsync(data);
        }

        public static async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            var order = await orderDB.GetAsync(data.OrderID);
            if (order == null || order.Status != OrderStatusEnum.New)
                return false;

            return await orderDB.UpdateDetailAsync(data);
        }

        public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New)
                return false;

            return await orderDB.DeleteDetailAsync(orderID, productID);
        }

        #endregion

//using SV22T1020653.DataLayers.Interfaces;
//using SV22T1020653.DataLayers.SQLServer;
//using SV22T1020653.Models.Common;
//using SV22T1020653.Models.Sales;

//namespace SV22T1020653.BusinessLayers
//{
//    /// <summary>
//    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến bán hàng
//    /// bao gồm: đơn hàng (Order) và chi tiết đơn hàng (OrderDetail).
//    /// </summary>
//    public static class SalesDataService
//    {
//        private static readonly IOrderRepository orderDB;

//        /// <summary>
//        /// Constructor
//        /// </summary>
//        static SalesDataService()
//        {
//            orderDB = new OrderRepository(Configuration.ConnectionString);
//        }

//        #region Order

//        /// <summary>
//        /// Tìm kiếm và lấy danh sách đơn hàng dưới dạng phân trang
//        /// </summary>
//        public static async Task<PagedResult<OrderViewInfo>> ListOrdersAsync(OrderSearchInput input)
//        {
//            return await orderDB.ListAsync(input);
//        }

//        /// <summary>
//        /// Lấy thông tin chi tiết của một đơn hàng
//        /// </summary>
//        public static async Task<OrderViewInfo?> GetOrderAsync(int orderID)
//        {
//            return await orderDB.GetAsync(orderID);
//        }

//        /// <summary>
//        /// Tạo đơn hàng mới (viết sai)
//        /// </summary>
//        //public static async Task<int> AddOrderAsync(Order data)
//        //{
//        //    data.Status = OrderStatusEnum.New;
//        //    data.OrderTime = DateTime.Now;

//        //    return await orderDB.AddAsync(data);
//        //}

//        //viết đúng
//        public static async Task<int> AddOrderAsync (int customerID, string deliveryPronvice, string deliveryAddress)
//        {
//            var order = new Order()
//            {
//                CustomerID = customerID == 0 ? null : customerID,
//                DeliveryProvince = deliveryPronvice,
//                DeliveryAddress = deliveryAddress,
//                Status = OrderStatusEnum.New,
//                OrderTime = DateTime.Now,
//            };
//            return await orderDB.AddAsync(order);
//        }


//        /// <summary>
//        /// Cập nhật thông tin đơn hàng (Hàm này sai rồi)
//        /// </summary>
//        public static async Task<bool> UpdateOrderAsync(Order data)
//        {
//            if (data == null)
//                throw new ArgumentNullException(nameof(data));

//            if (data.OrderID <= 0)
//                throw new ArgumentException("Mã đơn hàng không hợp lệ");

//            var oldData = await orderDB.GetAsync(data.OrderID);
//            if (oldData == null)
//                return false;

//            // Không cho sửa nếu đơn đã kết thúc
//            if (oldData.Status == OrderStatusEnum.Completed ||
//                oldData.Status == OrderStatusEnum.Cancelled ||
//                oldData.Status == OrderStatusEnum.Rejected)
//                return false;

//            // Chuẩn hóa dữ liệu
//            data.DeliveryAddress = data.DeliveryAddress?.Trim();
//            data.DeliveryProvince = data.DeliveryProvince?.Trim();

//            return await orderDB.UpdateAsync(data);
//        }

//        /// <summary>
//        /// Xóa đơn hàng
//        /// </summary>
//        public static async Task<bool> DeleteOrderAsync(int orderID)
//        {
//            if (orderID <= 0)
//                return false;

//            var order = await orderDB.GetAsync(orderID);
//            if (order == null)
//                return false;

//            // Chỉ cho xóa khi đơn mới tạo
//            if (order.Status != OrderStatusEnum.New)
//                return false;

//            return await orderDB.DeleteAsync(orderID);
//        }

//        #endregion

//        #region Order Status Processing

//        /// <summary>
//        /// Duyệt đơn hàng
//        /// </summary>
//        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
//        {
//            var order = await orderDB.GetAsync(orderID);
//            if (order == null) 
//                return false;

//            if (order.Status != OrderStatusEnum.New)
//                return false;

//            order.EmployeeID = employeeID;
//            order.AcceptTime = DateTime.Now;
//            order.Status = OrderStatusEnum.Accepted;

//            return await orderDB.UpdateAsync(order);
//        }

//        /// <summary>
//        /// Từ chối đơn hàng
//        /// </summary>
//        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
//        {
//            var order = await orderDB.GetAsync(orderID);
//            if (order == null) 
//                return false;

//            if (order.Status != OrderStatusEnum.New)
//                return false;

//            order.EmployeeID = employeeID;
//            order.FinishedTime = DateTime.Now;
//            order.Status = OrderStatusEnum.Rejected;

//            return await orderDB.UpdateAsync(order);
//        }

//        /// <summary>
//        /// Hủy đơn hàng
//        /// </summary>
//        public static async Task<bool> CancelOrderAsync(int orderID)
//        {
//            var order = await orderDB.GetAsync(orderID);
//            if (order == null) 
//                return false;

//            if (order.Status != OrderStatusEnum.New &&
//                order.Status != OrderStatusEnum.Accepted)
//                return false;

//            order.FinishedTime = DateTime.Now;
//            order.Status = OrderStatusEnum.Cancelled;

//            return await orderDB.UpdateAsync(order);
//        }

//        /// <summary>
//        /// Giao đơn hàng cho người giao hàng
//        /// </summary>
//        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
//        {
//            var order = await orderDB.GetAsync(orderID);
//            if (order == null) 
//                return false;

//            if (order.Status != OrderStatusEnum.Accepted)
//                return false;

//            order.ShipperID = shipperID;
//            order.ShippedTime = DateTime.Now;
//            order.Status = OrderStatusEnum.Shipping;

//            return await orderDB.UpdateAsync(order);
//        }

//        /// <summary>
//        /// Hoàn tất đơn hàng
//        /// </summary>
//        public static async Task<bool> CompleteOrderAsync(int orderID)
//        {
//            var order = await orderDB.GetAsync(orderID);
//            if (order == null) 
//                return false;

//            if (order.Status != OrderStatusEnum.Shipping)
//                return false;

//            order.FinishedTime = DateTime.Now;
//            order.Status = OrderStatusEnum.Completed;

//            return await orderDB.UpdateAsync(order);
//        }

//        #endregion

//        #region Order Detail

//        /// <summary>
//        /// Lấy danh sách mặt hàng của đơn hàng
//        /// </summary>
//        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
//        {
//            return await orderDB.ListDetailsAsync(orderID);
//        }

//        /// <summary>
//        /// Lấy thông tin một mặt hàng trong đơn hàng
//        /// </summary>
//        public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
//        {
//            return await orderDB.GetDetailAsync(orderID, productID);
//        }

//        /// <summary>
//        /// Thêm mặt hàng vào đơn hàng
//        /// </summary>
//        public static async Task<bool> AddDetailAsync(OrderDetail data)
//        {
//            if (data == null)
//                throw new ArgumentNullException(nameof(data));

//            if (data.OrderID <= 0 || data.ProductID <= 0)
//                throw new ArgumentException("Dữ liệu không hợp lệ");

//            if (data.Quantity <= 0)
//                throw new ArgumentException("Số lượng phải > 0");

//            if (data.SalePrice < 0)
//                throw new ArgumentException("Giá bán không hợp lệ");

//            var order = await orderDB.GetAsync(data.OrderID);
//            if (order == null)
//                return false;

//            // Chỉ cho thêm khi đơn chưa xử lý
//            if (order.Status != OrderStatusEnum.New)
//                return false;

//            return await orderDB.AddDetailAsync(data);
//        }

//        /// <summary>
//        /// Cập nhật mặt hàng trong đơn hàng
//        /// </summary>
//        public static async Task<bool> UpdateDetailAsync(OrderDetail data)
//        {
//            if (data == null)
//                throw new ArgumentNullException(nameof(data));

//            if (data.OrderID <= 0 || data.ProductID <= 0)
//                throw new ArgumentException("Dữ liệu không hợp lệ");

//            if (data.Quantity <= 0)
//                throw new ArgumentException("Số lượng phải > 0");

//            if (data.SalePrice < 0)
//                throw new ArgumentException("Giá bán không hợp lệ");

//            var order = await orderDB.GetAsync(data.OrderID);
//            if (order == null)
//                return false;

//            // Chỉ cho sửa khi đơn chưa xử lý
//            if (order.Status != OrderStatusEnum.New)
//                return false;

//            return await orderDB.UpdateDetailAsync(data);
//        }


//        /// <summary>
//        /// Xóa mặt hàng khỏi đơn hàng
//        /// </summary>
//        public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
//        {
//            if (orderID <= 0 || productID <= 0)
//                return false;

//            var order = await orderDB.GetAsync(orderID);
//            if (order == null)
//                return false;

//            // Chỉ cho xóa khi đơn chưa xử lý
//            if (order.Status != OrderStatusEnum.New)
//                return false;

//            return await orderDB.DeleteDetailAsync(orderID, productID);
//        }
//        /// <summary>
//        /// Khởi tạo một đơn hàng mới từ giỏ hàng.
//        /// Quy trình: Lưu thông tin đơn hàng (Orders) -> Lấy ID -> Lưu chi tiết sản phẩm (OrderDetails)
//        /// </summary>
//        /// <param name="order">Thông tin đơn hàng chính</param>
//        /// <param name="cart">Danh sách các mặt hàng từ giỏ hàng</param>
//        /// <returns>Trả về OrderID vừa tạo, nếu thất bại trả về 0</returns>
public static async Task<int> SaveOrderAsync(Order order, List<OrderDetailViewInfo> cart)
        {
            if (order == null || cart == null || cart.Count == 0)
                return 0;

            // 1. Lưu thông tin đơn hàng chính vào bảng Orders
            // orderDB.AddAsync trả về OrderID vừa được sinh ra trong CSDL (SCOPE_IDENTITY)
            int orderID = await orderDB.AddAsync(order);

            if (orderID > 0)
            {
                // 2. Duyệt qua từng món hàng trong giỏ để lưu vào bảng OrderDetails
                foreach (var item in cart)
                {
                    var detail = new OrderDetail()
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    };

                    // Lưu chi tiết từng mặt hàng
                    await orderDB.AddDetailAsync(detail);
                }
            }

            return orderID;
        }
    } }
//        #endregion
//    }
//}