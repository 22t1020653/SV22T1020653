using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models;
using SV22T1020653.Models.Sales;

namespace SV22T1020653.Shop.Controllers
{
    public class CartController : Controller
    {
        /// <summary>
        /// Trang danh sách giỏ hàng
        /// </summary>
        public IActionResult Index()
        {
            return View(ShoppingCartHelper.GetShoppingCart());
        }

        /// <summary>
        /// Thêm hàng vào giỏ (AJAX)
        /// </summary>
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            var item = new OrderDetailViewInfo
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                Photo = product.Photo,
                Unit = product.Unit,
                SalePrice = product.Price,
                Quantity = quantity
            };

            ShoppingCartHelper.AddItemToCart(item);

            var cart = ShoppingCartHelper.GetShoppingCart();
            return Json(new { success = true, totalCount = cart.Sum(x => x.Quantity) });
        }

        /// <summary>
        /// Cập nhật số lượng trong giỏ hàng
        /// </summary>
        [Authorize]
        [HttpPost]
        public IActionResult UpdateQuantity(int id, int quantity)
        {
            if (quantity <= 0) return Json(new { success = false });

            // Lấy giá hiện tại từ sản phẩm hoặc dùng giá cũ trong giỏ
            var cart = ShoppingCartHelper.GetShoppingCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);

            if (item != null)
            {
                ShoppingCartHelper.UpdateCartItem(id, quantity, item.SalePrice);
            }

            return Json(new { success = true, totalCount = ShoppingCartHelper.GetShoppingCart().Sum(x => x.Quantity) });
        }

        /// <summary>
        /// Xóa mặt hàng khỏi giỏ
        /// </summary>
        [Authorize]
        public IActionResult Remove(int id)
        {
            ShoppingCartHelper.RemoveItemFromCart(id);
            return RedirectToAction("Index");
        }


        /// <summary>
        /// Mua ngay: Thêm sản phẩm vào giỏ (giữ lại đồ cũ) và đi tới trang thanh toán cho riêng món này
        /// </summary>
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> BuyNow(int id, int quantity = 1)
        {
            // 1. Lấy thông tin sản phẩm mới nhất
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null) return RedirectToAction("Index", "Home");

            // 2. Tạo item mới
            var item = new OrderDetailViewInfo()
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                Photo = product.Photo,
                Unit = product.Unit,
                SalePrice = product.Price,
                Quantity = quantity
            };

            // 3. Thêm vào giỏ hàng (giữ lại các món cũ trong Session)
            // Nếu món này đã có trong giỏ, hàm AddItemToCart thường sẽ tự cộng dồn số lượng
            ShoppingCartHelper.AddItemToCart(item);

            // 4. Điều hướng sang Checkout của OrderController
            // Truyền tham số ids để trang Checkout chỉ hiển thị đúng sản phẩm này
            // Tham số from=buy-now giúp PlaceOrder biết chỉ cần xóa món này sau khi đặt xong
            return RedirectToAction("Checkout", "Order", new { ids = id, from = "buy-now" });
        }
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InitOrder(string deliveryProvince, string deliveryAddress)
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new { success = false, message = "Giỏ hàng trống" });

            if (string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress))
                return Json(new { success = false, message = "Vui lòng nhập địa chỉ giao hàng" });

            var userData = User.GetUserData();
            int customerID = int.Parse(userData.UserId);

            // Chuyển đổi dữ liệu sang Model Order (Dùng SaveOrderAsync để đảm bảo Transaction)
            var order = new Order()
            {
                CustomerID = customerID,
                OrderTime = DateTime.Now,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatusEnum.New
            };

            // Lưu cả Order và danh sách chi tiết (OrderDetail) trong 1 hàm xử lý duy nhất ở Service
            int orderID = await SalesDataService.SaveOrderAsync(order, cart);

            if (orderID > 0)
            {
                ShoppingCartHelper.ClearCart();
                return Json(new { success = true, orderID = orderID });
            }

            return Json(new { success = false, message = "Không thể tạo đơn hàng" });
        }
    }
}