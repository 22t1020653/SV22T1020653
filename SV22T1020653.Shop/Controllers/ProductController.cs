using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Catalog;
using System.Threading.Tasks;

namespace SV22T1020653.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const string SESSION_PRODUCT_SEARCH = "ShopProductSearch";

        /// <summary>
        /// Trang chủ của cửa hàng - Thiết lập khung tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SESSION_PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }
            return View(input);
        }

        /// <summary>
        /// Xử lý tìm kiếm AJAX và trả về danh sách Card sản phẩm
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            // Luôn lấy trang 1 và kích thước là 12
            input.Page = 1;
            input.PageSize = 12;

            var result = await CatalogDataService.ListProductsAsync(input);

            // Lưu lại vào Session để đồng bộ
            ApplicationContext.SetSessionData(SESSION_PRODUCT_SEARCH, input);

            // Trả về Partial View chứa danh sách card
            return PartialView(result);
        }

        /// <summary>
        /// Xem chi tiết sản phẩm dành cho khách mua hàng
        /// </summary>
        public async Task<IActionResult> Detail(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View(product);
        }
    }
}