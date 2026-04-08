using Microsoft.AspNetCore.Mvc;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;

namespace SV22T1020653.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến người giao hàng
    /// </summary>
    public class ShipperController : Controller
    {
        /// <summary>
        /// tên biến session lưu điều kiện tìm kiếm người giao hàng
        /// </summary>
        private const string SHIPPER_SEARCH_INPUT = "ShipperSearchInput";
        /// <summary>
        /// Giao diện để nhập đầu vào tìm kiếm và hiển thị kết quả tìm kiếm
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH_INPUT);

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
        /// tìm kiếm người giao hàng và trả về dưới dạng phân trang
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListShippersAsync(input);
            ApplicationContext.SetSessionData(SHIPPER_SEARCH_INPUT, input);
            return View(result);//có truyền dữ liệu
        }
        /// <summary>
        /// bổ sung người giao hàng mới
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Người giao hàng";
            var model = new Shipper()
            {
                ShipperID = 0,
            };

            return View("Edit", model);
        }
        /// <summary>
        /// cập nhật thông tin người giao hàng
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> EditAsync(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        public async Task<IActionResult> SaveData(Shipper data)
        {
            ViewBag.Title = data.ShipperID == 0 ? "Bổ sung Nhà cung cấp" : "Cập nhật thông tin Nhà cung cấp";

            //TODO: Kiểm tra tính hợp lệ của dữ liệu và thông báo lỗi nếu dữ liệu không hợp lệ
            //Yêu cầu lưu dữ liệu vào CSDL
            if (data.ShipperID == 0)
            {
                await PartnerDataService.AddShipperAsync(data);
            }
            else
            {
                await PartnerDataService.UpdateShipperAsync(data);
            }
            return RedirectToAction("Index");
        }
        /// <summary>
        /// xóa người giao hàng
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteAsync(int id)
        {
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteShipperAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedShipperAsync(id));

            return View(model);
        }
    }
}
