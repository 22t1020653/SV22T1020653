namespace SV22T1020653.Models.Sales
{
    /// <summary>
    /// Thông tin của một đơn hàng khi xem chi tiết (DTO)
    /// </summary>
    public class OrderViewInfo : Order
    {
        /// <summary>
        /// Tên nhân viên phụ trách đơn hàng
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Tên khách hàng
        /// </summary>
        public string CustomerName { get; set; } = "";
        /// <summary>
        /// Tên giao dịch của khách hàng
        /// </summary>
        public string CustomerContactName { get; set; } = "";
        /// <summary>
        /// Email của khách hàng
        /// </summary>
        public string CustomerEmail { get; set; } = "";
        /// <summary>
        /// Điện thoại khách hàng
        /// </summary>
        public string CustomerPhone { get; set; } = "";
        /// <summary>
        /// Địa chỉ của khách hàng
        /// </summary>
        public string CustomerAddress { get; set; } = "";

        /// <summary>
        /// Tên người giao hàng
        /// </summary>
        public string ShipperName { get; set; } = "";
        /// <summary>
        /// Điện thoại người giao hàng
        /// </summary>
        public string ShipperPhone { get; set; } = "";
        /// <summary>
        /// Mô tả trạng thái đơn hàng (ví dụ: Đang chờ duyệt, Đã hủy,...)
        /// </summary>
        public string StatusDescription { get; set; } = "";

        /// <summary>
        /// Tổng tiền của đơn hàng 
        /// </summary>
        public decimal SumOfPrice { get; set; }
    }
}
