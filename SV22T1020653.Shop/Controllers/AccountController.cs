using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Partner;
using System.Text.RegularExpressions;

namespace SV22T1020653.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Giao diện Đăng ký
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register() => View();

        /// <summary>
        /// Xử lý Đăng ký
        /// </summary>
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Customer data, string confirmPassword)
        {
            try
            {
                // --- BẮT ĐẦU KIỂM TRA ĐỊNH DẠNG EMAIL ---
                if (string.IsNullOrWhiteSpace(data.Email))
                {
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập Email");
                }
                else
                {
                    // Regex kiểm tra định dạng email chuẩn
                    string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
                    if (!Regex.IsMatch(data.Email, emailPattern))
                    {
                        ModelState.AddModelError(nameof(data.Email), "Định dạng Email không hợp lệ! Vui lòng nhập lại Email");
                    }
                    else if (!await PartnerDataService.ValidateCustomerEmailAsync(data.Email, 0))
                    {
                        // Chỉ kiểm tra tồn tại nếu định dạng đã đúng
                        ModelState.AddModelError(nameof(data.Email), "Email này đã được đăng ký bởi tài khoản khác");
                    }
                }
                // --- KẾT THÚC KIỂM TRA EMAIL ---

                if (string.IsNullOrWhiteSpace(data.Password))
                    ModelState.AddModelError(nameof(data.Password), "Vui lòng nhập mật khẩu");

                if (data.Password != confirmPassword)
                    ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không khớp");

                if (!ModelState.IsValid) return View(data);

                // ... các phần xử lý lưu dữ liệu bên dưới giữ nguyên ...
                data.Password = CryptHelper.HashMD5(data.Password!);
                data.CustomerName = string.IsNullOrWhiteSpace(data.CustomerName) ? data.Email : data.CustomerName;
                data.IsLocked = false;

                int id = await PartnerDataService.AddCustomerAsync(data);
                if (id > 0)
                {
                    TempData["Message"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                    return RedirectToAction("Login");
                }

                return View(data);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(data);
            }
        }

        /// <summary>
        /// Giao diện Đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login() => View();

        /// <summary>
        /// Xử lý Đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            try
            {
                ViewBag.Username = username;
                if (string.IsNullOrWhiteSpace(username))
                    ModelState.AddModelError("username", "Vui lòng nhập Email");

                if (string.IsNullOrWhiteSpace(password))
                    ModelState.AddModelError("password", "Vui lòng nhập mật khẩu");

                if (!ModelState.IsValid) return View();

                string hashedPassword = CryptHelper.HashMD5(password);
                var userAccount = await SecurityDataService.AuthorizeAsync(username, hashedPassword, isCustomer: true);

                if (userAccount == null)
                {
                    ModelState.AddModelError(string.Empty,"Email hoặc mật khẩu không chính xác");
                    return View();
                }

                var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userAccount.UserId));
                var userData = new WebUserData()
                {
                    UserId = userAccount.UserId,
                    UserName = userAccount.UserName,
                    DisplayName = userAccount.DisplayName,
                    Email = userAccount.Email,
                    Photo = userAccount.Photo,
                    Province = customer?.Province ?? "",
                    Phone = customer?.Phone ?? "",
                    Address = customer?.Address ?? "",
                    Roles = new List<string> { "customer" }
                };

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                    userData.CreatePrincipal(), new AuthenticationProperties { IsPersistent = true });

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "Lỗi đăng nhập: " + ex.Message);
                return View();
            }
        }

        /// <summary>
        /// Hiển thị thông tin cá nhân
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Logout");

            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData.UserId!));
            if (customer == null) return RedirectToAction("Logout");

            return View(customer);
        }

        /// <summary>
        /// Xử lý cập nhật hồ sơ
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(Customer data)
        {
            try
            {
                var userData = User.GetUserData();
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Họ tên không được để trống");

                if (!ModelState.IsValid) return View("Profile", data);

                var current = await PartnerDataService.GetCustomerAsync(int.Parse(userData!.UserId!));
                if (current == null) return RedirectToAction("Logout");

                current.CustomerName = data.CustomerName;
                current.Phone = data.Phone ?? "";
                current.Address = data.Address ?? "";
                current.Province = data.Province ?? "";
                current.ContactName = data.CustomerName;

                bool isUpdated = await PartnerDataService.UpdateCustomerAsync(current);
                if (isUpdated)
                {
                    var newUserData = new WebUserData()
                    {
                        UserId = userData.UserId,
                        UserName = userData.UserName,
                        DisplayName = current.CustomerName,
                        Email = userData.Email,
                        Photo = userData.Photo,
                        Phone = current.Phone,
                        Province = current.Province,
                        Address = current.Address,
                        Roles = userData.Roles
                    };
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, newUserData.CreatePrincipal());

                    TempData["Message"] = "Cập nhật hồ sơ thành công!";
                    return RedirectToAction("Profile");
                }

                ModelState.AddModelError(string.Empty, "Không thể lưu dữ liệu thay đổi");
                return View("Profile", data);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Profile", data);
            }
        }

        /// <summary>
        /// Giao diện đổi mật khẩu
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChangePassword()
        {
            var userData = User.GetUserData();
            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData?.UserId ?? "0"));
            return View(customer);
        }

        /// <summary>
        /// Xử lý đổi mật khẩu
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(oldPassword))
                    ModelState.AddModelError(nameof(oldPassword), "Vui lòng nhập mật khẩu cũ");

                if (string.IsNullOrWhiteSpace(newPassword))
                    ModelState.AddModelError(nameof(newPassword), "Vui lòng nhập mật khẩu mới");

                if (newPassword != confirmPassword)
                    ModelState.AddModelError(nameof(confirmPassword), "Mật khẩu xác nhận không khớp");

                if (!ModelState.IsValid) return View();

                var userData = User.GetUserData();
                string hashedOld = CryptHelper.HashMD5(oldPassword);
                var auth = await SecurityDataService.AuthorizeAsync(userData!.UserName!, hashedOld, isCustomer: true);

                if (auth == null)
                {
                    ModelState.AddModelError(nameof(oldPassword), "Mật khẩu cũ không chính xác");
                    return View();
                }

                bool result = await SecurityDataService.ChangePasswordAsync(userData.UserName!, CryptHelper.HashMD5(newPassword), isCustomer: true);
                if (result)
                {
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    TempData["Message"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login");
                }

                ModelState.AddModelError(string.Empty, "Lỗi khi cập nhật mật khẩu");
                return View();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View();
            }
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
    }
}