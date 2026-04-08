using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Catalog;
using SV22T1020653.Models.Sales;
using SV22T1020653.Admin;
using System.Threading.Tasks;

namespace SV22T1020653.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng (Dành cho Admin/Sales)
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Administrator}")]
    public class OrderController : Controller
    {
        #region Tìm kiếm đơn hàng
        private const string ORDER_SEARCH = "OrderSearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH)
                        ?? new OrderSearchInput { Page = 1, PageSize = ApplicationContext.PageSize, Status = 0 };
            return View(input);
        }

        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return View(result);
        }
        #endregion

        #region Lập đơn hàng (Tạo đơn trực tiếp tại quầy)
        private const string SEARCH_PRODUCT = "SearchProductToSale";

        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT)
                        ?? new ProductSearchInput { Page = 1, PageSize = ApplicationContext.PageSize };
            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
            return View(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            if (customerID <= 0 || string.IsNullOrWhiteSpace(province) || string.IsNullOrWhiteSpace(address))
            {
                TempData["Message"] = "Vui lòng nhập đầy đủ thông tin khách hàng và địa chỉ giao hàng";
                return RedirectToAction("Create");
            }

            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0)
            {
                TempData["Message"] = "Giỏ hàng đang trống, không thể lập đơn hàng";
                return RedirectToAction("Create");
            }

            // Gọi hàm AddOrderAsync với 4 tham số (bao gồm cả danh sách hàng cartItems)
            int orderId = await SalesDataService.AddOrderAsync(customerID, province, address, cart);
            if (orderId > 0)
            {
                ShoppingCartHelper.ClearCart();
                return RedirectToAction("Detail", new { id = orderId });
            }

            TempData["Message"] = "Lỗi khi lưu đơn hàng vào hệ thống";
            return RedirectToAction("Create");
        }
        #endregion

        #region Quản lý giỏ hàng trong lập đơn

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product != null && product.IsSelling && quantity > 0)
            {
                var item = new OrderDetailViewInfo()
                {
                    ProductID = productId,
                    ProductName = product.ProductName,
                    Unit = product.Unit,
                    Photo = product.Photo ?? "nophoto.png",
                    Quantity = quantity,
                    SalePrice = price > 0 ? price : product.Price
                };
                ShoppingCartHelper.AddItemToCart(item);
            }
            return RedirectToAction("Create");
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            if (salePrice >= 0 && quantity > 0)
                ShoppingCartHelper.UpdateCartItem(productID, quantity, salePrice);
            else if (quantity <= 0)
                ShoppingCartHelper.RemoveItemFromCart(productID);

            return RedirectToAction("Create");
        }

        public IActionResult DeleteCartItem(int productId = 0)
        {
            ShoppingCartHelper.RemoveItemFromCart(productId);
            return RedirectToAction("Create");
        }

        public IActionResult ClearCart()
        {
            ShoppingCartHelper.ClearCart();
            return RedirectToAction("Create");
        }
        #endregion

        #region Xem và xử lý quy trình đơn hàng

        public async Task<IActionResult> Detail(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");

            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Accept(int id)
        {
            int employeeID = int.Parse(User.GetUserData().UserId);
            await SalesDataService.AcceptOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id)
        {
            int employeeID = int.Parse(User.GetUserData().UserId);
            await SalesDataService.RejectOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID = 0)
        {
            if (shipperID <= 0)
            {
                TempData["Message"] = "Vui lòng chọn người giao hàng";
                return RedirectToAction("Detail", new { id });
            }
            await SalesDataService.ShipOrderAsync(id, shipperID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Finish(int id)
        {
            await SalesDataService.FinishOrderAsync(id);
            return RedirectToAction("Detail", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            await SalesDataService.CancelOrderAsync(id);
            return RedirectToAction("Detail", new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.DeleteOrderAsync(id);
                if (result) return RedirectToAction("Index");

                TempData["Message"] = "Không thể xóa đơn hàng ở trạng thái này";
            }
            return View(order);
        }
        #endregion
    }
}