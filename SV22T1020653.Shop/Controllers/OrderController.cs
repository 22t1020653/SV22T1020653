using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Sales;

namespace SV22T1020653.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        /// <summary>
        /// Lịch sử đơn hàng
        /// </summary>
        public async Task<IActionResult> History(int page = 1, string searchValue = "")
        {
            var userData = User.GetUserData();
            var input = new OrderSearchInput()
            {
                Page = page,
                PageSize = 10,
                SearchValue = searchValue ?? "",
                CustomerID = int.Parse(userData.UserId)
            };
            var model = await SalesDataService.ListOrdersAsync(input);
            return View(model);
        }

        /// <summary>
        /// Chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Detail(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            var userData = User.GetUserData();

            if (order == null || order.CustomerID != int.Parse(userData.UserId))
                return RedirectToAction("History");

            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }

        /// <summary>
        /// Trang thanh toán - Model là danh sách sản phẩm trong giỏ
        /// </summary>
        public async Task<IActionResult> Checkout()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            var userData = User.GetUserData();
            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData.UserId));

            // Đưa thông tin Profile vào ViewBag để hiển thị lên Form
            ViewBag.Provinces = await SelectListHelper.Provinces();
            ViewBag.DeliveryProvince = customer?.Province ?? "";
            ViewBag.DeliveryAddress = customer?.Address ?? "";

            return View(cart);
        }

        /// <summary>
        /// Xử lý đặt hàng (Phong cách truyền thống - Form Post)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(string deliveryProvince, string deliveryAddress, string from = "")
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            var userData = User.GetUserData();

            // 1. Kiểm tra dữ liệu (Validation giống trang Register)
            if (cart.Count == 0)
                ModelState.AddModelError("", "Giỏ hàng của bạn đang trống.");

            if (string.IsNullOrWhiteSpace(deliveryProvince))
                ModelState.AddModelError(nameof(deliveryProvince), "Vui lòng chọn Tỉnh/Thành phố giao hàng.");

            if (string.IsNullOrWhiteSpace(deliveryAddress))
                ModelState.AddModelError(nameof(deliveryAddress), "Vui lòng nhập địa chỉ nhận hàng.");

            // 2. Nếu có lỗi: Nạp lại trang Checkout kèm thông báo lỗi
            if (!ModelState.IsValid)
            {
                ViewBag.Provinces = await SelectListHelper.Provinces();
                ViewBag.DeliveryProvince = deliveryProvince; // Giữ lại lựa chọn cũ
                ViewBag.DeliveryAddress = deliveryAddress;   // Giữ lại địa chỉ cũ

                // QUAN TRỌNG: Truyền lại 'cart' để không bị lỗi Model Item Invalid
                return View("Checkout", cart);
            }

            try
            {
                // 3. Gọi tầng Business xử lý lưu đơn hàng
                // Hàm này sẽ lưu Orders -> OrderDetails
                int orderID = await SalesDataService.AddOrderAsync(
                                    int.Parse(userData.UserId),
                                    deliveryProvince,
                                    deliveryAddress,
                                    cart);

                if (orderID > 0)
                {
                    // 4. Logic xóa giỏ hàng thông minh
                    if (from == "cart")
                    {
                        ShoppingCartHelper.ClearCart();
                    }

                    TempData["Message"] = "Đặt hàng thành công! Mã đơn hàng của bạn là #" + orderID;
                    return RedirectToAction("Detail", new { id = orderID });
                }
                else
                {
                    ModelState.AddModelError("", "Không thể lưu đơn hàng. Vui lòng thử lại sau.");
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
            }

            // Trả về view nếu lưu DB thất bại
            ViewBag.Provinces = await SelectListHelper.Provinces();
            ViewBag.DeliveryProvince = deliveryProvince;
            ViewBag.DeliveryAddress = deliveryAddress;
            return View("Checkout", cart);
        }

        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userData = User.GetUserData();
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != int.Parse(userData.UserId))
                return RedirectToAction("History");

            if (order.Status != OrderStatusEnum.New)
            {
                TempData["Error"] = "Đơn hàng đã được xử lý, không thể hủy.";
                return RedirectToAction("Detail", new { id = id });
            }

            bool result = await SalesDataService.CancelOrderAsync(id);
            if (result)
                TempData["Message"] = "Đã hủy đơn hàng #" + id;
            else
                TempData["Error"] = "Không thể hủy đơn hàng này.";

            return RedirectToAction("Detail", new { id = id });
        }
    }
}