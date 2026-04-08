using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Security;
using SV22T1020653.Admin;
using System.Threading.Tasks;

namespace SV22T1020653.Admin.Controllers
{
    /// <summary>
    /// các chức năng liên quan đến tài khoản
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            try
            {
                // 1. Kiểm tra trống/định dạng (Giữ nguyên logic của bạn)
                if (string.IsNullOrWhiteSpace(oldPassword))
                    ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu cũ");

                if (string.IsNullOrWhiteSpace(newPassword))
                    ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới");
                else if (newPassword.Length < 6)
                    ModelState.AddModelError(nameof(newPassword), "Mật khẩu mới phải có ít nhất 6 ký tự");

                if (confirmPassword != newPassword)
                    ModelState.AddModelError(nameof(confirmPassword), "Xác nhận mật khẩu không khớp");

                if (!ModelState.IsValid) return View();

                // 2. Lấy thông tin Admin hiện tại
                var userData = User.GetUserData();
                if (userData == null) return RedirectToAction("Logout");

                // 3. Kiểm tra mật khẩu cũ (PHẢI LÀ isCustomer: false)
                string hashedOldPassword = CryptHelper.HashMD5(oldPassword);
                // Lưu ý: Đối với Admin, isCustomer phải là FALSE
                var user = await SecurityDataService.AuthorizeAsync(userData.UserName!, hashedOldPassword, isCustomer: false);

                if (user == null)
                {
                    ModelState.AddModelError(nameof(oldPassword), "Mật khẩu cũ không chính xác");
                    return View();
                }

                // 4. Thực hiện đổi mật khẩu (isCustomer: false)
                string hashedNewPassword = CryptHelper.HashMD5(newPassword);
                bool result = await SecurityDataService.ChangePasswordAsync(userData.UserName!, hashedNewPassword, isCustomer: false);

                if (result)
                {
                    // Đăng xuất Admin để bắt đăng nhập lại với pass mới
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    TempData["Message"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login");
                }

                ModelState.AddModelError(string.Empty, "Có lỗi xảy ra khi cập nhật mật khẩu. Vui lòng thử lại.");
                return View();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View();
            }
        }
        /// <summary>
        /// Giao diện đăng nhập
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        /// <summary>
        /// xử lý đăng nhập
        /// </summary>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        //[HttpPost]
        //public async Task<IActionResult> Login(string username, string password)
        //{
        //    ViewBag.UserName = username;
        //    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        //    {
        //        ModelState.AddModelError("Error", "Nhập đủ tên và mật khẩu");
        //        return View();
        //    }
        //    password = CryptHelper.HashMD5(password);
        //    //TODO: Kiểm tra xem tên đăng nhập và mật khẩu có đúng không?
        //    //Ví dụ:
        //    //var userAccount = await SecurityDataService.EmployeeAuthorizeAsync(User, password);

        //    //giả lập
        //    var userAccount = new UserAccount()
        //    {
        //        UserId = "12345",
        //        UserName = username,
        //        DisplayName = username,
        //        Email = username,
        //        Photo = "nophoto.png",
        //        RoleNames = "admin, datamanager"
        //    };

        //    if (userAccount == null)
        //    {
        //        ModelState.AddModelError("Error", "Đăng nhập thất bại");
        //        return View();
        //    }

        //    //Dữ liệu dùng để ghi vào giấy chứng nhận (principal)
        //    var userData = new WebUserData()
        //    {
        //        UserId = userAccount.UserId,
        //        UserName = userAccount.UserName,
        //        DisplayName = userAccount.DisplayName,
        //        Email = userAccount.Email,
        //        Photo = userAccount.Photo,
        //        Roles = userAccount.RoleNames.Split(',').ToList()
        //    };

        //    //Thiết lập phiên đăng nhập (cấp giấy chứng nhận)
        //    await HttpContext.SignInAsync(
        //        CookieAuthenticationDefaults.AuthenticationScheme,
        //        userData.CreatePrincipal()
        //    );
        //    return RedirectToAction("Index", "Home");
        //}

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            // 1. Lưu lại tên đăng nhập để đổ ngược lại View nếu đăng nhập sai
            ViewBag.UserName = username;

            // 2. Kiểm tra đầu vào trống
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            // 3. Mã hóa mật khẩu người dùng nhập vào bằng MD5 trước khi so sánh
            string hashedPassword = CryptHelper.HashMD5(password);

            // 4. Gọi Service để xác thực tài khoản Nhân viên (chỉ dùng cho Employee)
            var userAccount = await SecurityDataService.AuthorizeAsync(username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không chính xác");
                return View();
            }

            // 5. Chuẩn bị dữ liệu định danh (Principal) để ghi vào Cookie
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                // Cắt chuỗi quyền (admin,employee...) thành danh sách
                Roles = userAccount.RoleNames?.Split(',').Select(r => r.Trim()).ToList() ?? new List<string>()
            };

            // 6. Thực hiện đăng nhập (Thiết lập Cookie Authentication)
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal(),
                new AuthenticationProperties
                {
                    IsPersistent = true, // Ghi nhớ đăng nhập kể cả khi đóng trình duyệt
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) // Hết hạn sau 7 ngày
                }
            );

            // 7. Đăng nhập thành công, chuyển hướng về trang chủ
            return RedirectToAction("Index", "Home");
        }


        /// <summary>
        /// Đăng xuất
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
