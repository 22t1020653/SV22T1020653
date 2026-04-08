namespace SV22T1020653.Shop
{
    /// <summary>
    /// Thông tin một mặt hàng trong giỏ hàng
    /// </summary>
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "";
        public decimal Price { get; set; }
        public int Quantity { get; set; }

        // Thuộc tính tính toán: Thành tiền của 1 món
        public decimal TotalPrice => Price * Quantity;
    }
}