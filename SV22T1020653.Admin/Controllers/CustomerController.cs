using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;
using System.Threading.Tasks;

namespace SV22T1020653.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến khách hàng
    /// </summary>
    [Authorize]
    public class CustomerController : Controller
    {
        //private const int PAGESIZE = 10;//hard code
        /// <summary>
        /// tên biến session lưu điều kiện tìm kiếm khách hàng
        /// </summary>
        private const string CUSTOMER_SEARCH_INPUT = "CustomerSearchInput";
        /// <summary>
        /// Giao diện để nhập đầu vào tìm kiếm và hiển thị kết quả tìm kiếm
        /// </summary>
        public IActionResult Index()
        {

            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CUSTOMER_SEARCH_INPUT);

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
        /// tìm kiếm khách hàng và trả về dưới dạng phân trang
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH_INPUT, input);
            return View(result);//có truyền dữ liệu
        }
        /// <summary>
        /// Bổ sung khách hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Khách hàng";
            var model = new Customer()
            {
                CustomerID = 0,
            };
            return View("Edit", model);
        }
        /// <summary>
        /// cập nhật thông tin khách hàng
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data)
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bổ sung Khách hàng" : "Cập nhật thông tin Khách hàng";

                //TODO: Kiểm tra tính hợp lệ của dữ liệu và thông báo lỗi nếu dữ liệu không hợp lệ
                //Sử dụng ModelSate để kiểm soát thông báo lỗi và gửi thông báo lỗi cho View
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên của khách hàng");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng cho biết email của khách hàng");
                else if (!(await PartnerDataService.ValidateCustomerEmailAsync(data.Email, data.CustomerID)))
                    ModelState.AddModelError(nameof(data.Email), "Email này đã có người sử dụng");

                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                //Điều chỉnh lại các giá trị dữ liệu khác theo qui định/qui ước của App
                if (string.IsNullOrEmpty(data.ContactName))
                    data.ContactName = "";
                if (string.IsNullOrEmpty(data.Phone))
                    data.Phone = "";
                if (string.IsNullOrEmpty(data.Address))
                    data.Address = "";

                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }


                //Yêu cầu lưu dữ liệu vào CSDL
                if (data.CustomerID == 0)
                {
                    await PartnerDataService.AddCustomerAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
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
        /// xóa khách hàng
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST") { 
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedCustomerAsync(id));

            return View(model);
        }
        /// <summary>
        /// đổi mật khẩu khách hàng
        /// </summary>
        /// <param name="id">mã khách hàng cần đổi mật khẩu</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Thực hiện đổi mật khẩu khách hàng (POST)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
        {
            // 1. Kiểm tra tính hợp lệ
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");
            }
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Xác nhận mật khẩu không khớp");
            }

            if (!ModelState.IsValid)
            {
                var model = await PartnerDataService.GetCustomerAsync(id);
                return View(model);
            }

            // 2. Lấy thông tin khách hàng để lấy Email (Username)
            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return RedirectToAction("Index");

            // 3. Mã hóa mật khẩu mới và gọi Service lưu vào CSDL
            string hashedPassword = CryptHelper.HashMD5(newPassword);

            // Giả sử hàm ChangePasswordAsync nằm trong SecurityDataService hoặc PartnerDataService tùy cấu trúc của bạn
            bool result = await SecurityDataService.ChangePasswordAsync(customer.Email, hashedPassword);

            if (result)
            {
                // Sau khi đổi xong quay về danh sách khách hàng
                return RedirectToAction("Index");
            }
            else
            {
                ModelState.AddModelError("Error", "Đã có lỗi xảy ra, không thể đổi mật khẩu");
                return View(customer);
            }
        }
    }
}
