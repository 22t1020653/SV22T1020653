using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Catalog;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;

namespace SV22T1020653.Admin.Controllers
{
    /// <summary>
    /// các chức năng liên quan đến loại hàng
    /// </summary>
    public class CategoryController : Controller
    {
        /// <summary>
        /// tên biến session lưu điều kiện tìm kiếm loại hàng
        /// </summary>
        private const string CATEGORY_SEARCH_INPUT = "CategorySearchInput";
        /// <summary>
        /// Giao diện để nhập đầu vào tìm kiếm và hiển thị kết quả tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CATEGORY_SEARCH_INPUT);

            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }

            return View(input);
        }
        /// <summary>
        /// tìm kiếm loại hàng và trả về dưới dạng phân trang
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await CatalogDataService.ListCategoriesAsync(input);
            ApplicationContext.SetSessionData(CATEGORY_SEARCH_INPUT, input);
            return View(result);//có truyền dữ liệu
        }
        /// <summary>
        /// bổ sung loại hàng mới
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Loại hàng";
            var model = new Category()
            {
                CategoryID = 0,
            };
            return View("Edit", model);
        }
        /// <summary>
        /// cập nhật thông tin loại hàng
        /// </summary>
        /// <param name="id">mã loại hàng cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> EditAsync(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Loại hàng";
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        public async Task<IActionResult> SaveData(Category data)
        {
            try
            {
                ViewBag.Title = data.CategoryID == 0 ? "Bổ sung Loại hàng" : "Cập nhật thông tin Loại hàng";

                //TODO: Kiểm tra tính hợp lệ của dữ liệu và thông báo lỗi nếu dữ liệu không hợp lệ
                //Sử dụng ModelSate để kiểm soát thông báo lỗi và gửi thông báo lỗi cho View
                if (string.IsNullOrWhiteSpace(data.CategoryName))
                    ModelState.AddModelError(nameof(data.CategoryName), "Vui lòng nhập tên loại hàng");

                if (string.IsNullOrWhiteSpace(data.Description))
                    ModelState.AddModelError(nameof(data.Description), "Vui lòng cho biết mô tả của loại hàng");
                

                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }


                //Yêu cầu lưu dữ liệu vào CSDL
                if (data.CategoryID == 0)
                {
                    await CatalogDataService.AddCategoryAsync(data);
                }
                else
                {
                    await CatalogDataService.UpdateCategoryAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                //Lưu log lỗi trong ex
                ModelState.AddModelError("Error", "Hệ thống đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// xóa loại hàng
        /// </summary>
        /// <param name="id">mã loại hàng cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteAsync(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteCategoryAsync(id);
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedCategoryAsync(id));

            return View(model);
        }
    }
}
