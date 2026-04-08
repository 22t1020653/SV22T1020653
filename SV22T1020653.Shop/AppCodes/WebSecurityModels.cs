//using Microsoft.AspNetCore.Authentication.Cookies;
//using System.Security.Claims;

//namespace SV22T1020653.Shop
//{
//    /// <summary>
//    /// Thông tin tài khoản người dùng được lưu trong phiên đăng nhập (cookie)
//    /// </summary>
//    public class WebUserData
//    {
//        public string? UserId { get; set; }
//        public string? UserName { get; set; }
//        public string? DisplayName { get; set; }
//        public string? Email { get; set; }
//        public string? Photo { get; set; }
//        public List<string>? Roles { get; set; }

//        /// <summary>
//        /// Lấy danh sách các Claim chứa thông tin của user
//        /// </summary>
//        /// <returns></returns>
//        private List<Claim> Claims
//        {
//            get
//            {
//                List<Claim> claims = new List<Claim>()
//                {
//                    new Claim(nameof(UserId), UserId ?? ""),
//                    new Claim(nameof(UserName), UserName ?? ""),
//                    new Claim(nameof(DisplayName), DisplayName ?? ""),
//                    new Claim(nameof(Email), Email ?? ""),
//                    new Claim(nameof(Photo), Photo ?? "")
//                };
//                if (Roles != null)
//                    foreach (var role in Roles)
//                        claims.Add(new Claim(ClaimTypes.Role, role));
//                return claims;
//            }
//        }

//        /// <summary>
//        /// Tạo Principal dựa trên thông tin của người dùng
//        /// </summary>
//        /// <returns></returns>
//        public ClaimsPrincipal CreatePrincipal()
//        {
//            var claimIdentity = new ClaimsIdentity(Claims, CookieAuthenticationDefaults.AuthenticationScheme);
//            var claimPrincipal = new ClaimsPrincipal(claimIdentity);
//            return claimPrincipal;
//        }
//    }

//    /// <summary>
//    /// Định nghĩa tên của các role sử dụng trong phân quyền chức năng cho nhân viên
//    /// </summary>
//    public class WebUserRoles
//    {
//        /// <summary>
//        /// Quản trị
//        /// </summary>
//        public const string Administrator = "admin";
//        /// <summary>
//        /// Quản lý dữ liệu
//        /// </summary>
//        public const string DataManager = "datamanager";
//        /// <summary>
//        /// Quản lý bán hàng
//        /// </summary>
//        public const string Sales = "sales";
//    }

//    /// <summary>
//    /// Extension các phương thức cho các đối tượng liên quan đến xác thực tài khoản người dùng
//    /// </summary>
//    public static class WebUserExtensions
//    {
//        /// <summary>
//        /// 
//        /// </summary>
//        /// <param name="principal"></param>
//        /// <returns></returns>
//        public static WebUserData? GetUserData(this ClaimsPrincipal principal)
//        {
//            try
//            {
//                if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
//                    return null;

//                var userData = new WebUserData();

//                userData.UserId = principal.FindFirstValue(nameof(userData.UserId));
//                userData.UserName = principal.FindFirstValue(nameof(userData.UserName));
//                userData.DisplayName = principal.FindFirstValue(nameof(userData.DisplayName));
//                userData.Email = principal.FindFirstValue(nameof(userData.Email));
//                userData.Photo = principal.FindFirstValue(nameof(userData.Photo));

//                userData.Roles = new List<string>();
//                foreach (var claim in principal.FindAll(ClaimTypes.Role))
//                {
//                    userData.Roles.Add(claim.Value);
//                }

//                return userData;
//            }
//            catch
//            {
//                return null;
//            }

//        }
//    }
//}
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Collections.Generic;
using System.Linq;

namespace SV22T1020653.Shop
{
    /// <summary>
    /// Thông tin tài khoản người dùng được lưu trong phiên đăng nhập (cookie)
    /// </summary>
    public class WebUserData
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
        public string? Photo { get; set; }

        /// <summary>
        /// Tỉnh/Thành phố của người dùng (Bổ sung để dùng cho Checkout)
        /// </summary>
        public string? Province { get; set; }

        /// <summary>
        /// Địa chỉ chi tiết của người dùng (Bổ sung để dùng cho Checkout)
        /// </summary>
        public string? Address { get; set; }

        public List<string>? Roles { get; set; }
        public string? Phone { get; set; }

        /// <summary>
        /// Lấy danh sách các Claim chứa thông tin của user để lưu vào Cookie
        /// </summary>
        private List<Claim> Claims
        {
            get
            {
                List<Claim> claims = new List<Claim>()
                {
                    new Claim(nameof(UserId), UserId ?? ""),
                    new Claim(nameof(UserName), UserName ?? ""),
                    new Claim(nameof(DisplayName), DisplayName ?? ""),
                    new Claim(nameof(Email), Email ?? ""),
                    new Claim(nameof(Photo), Photo ?? ""),
                    new Claim(nameof(Phone), Phone ?? ""), // Lưu Province vào Cookie
                    new Claim(nameof(Address), Address ?? "")    // Lưu Address vào Cookie
                };

                if (Roles != null)
                {
                    foreach (var role in Roles)
                    {
                        claims.Add(new Claim(ClaimTypes.Role, role));
                    }
                }
                return claims;
            }
        }

        /// <summary>
        /// Tạo Principal dựa trên thông tin của người dùng để thực hiện SignIn
        /// </summary>
        public ClaimsPrincipal CreatePrincipal()
        {
            var claimIdentity = new ClaimsIdentity(Claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var claimPrincipal = new ClaimsPrincipal(claimIdentity);
            return claimPrincipal;
        }
    }

    /// <summary>
    /// Định nghĩa các Role cho hệ thống (nếu dùng chung cho cả Admin và Shop)
    /// </summary>
    public class WebUserRoles
    {
        public const string Administrator = "admin";
        public const string DataManager = "datamanager";
        public const string Sales = "sales";
        public const string Customer = "customer"; // Role dành cho khách mua hàng
    }

    /// <summary>
    /// Extension methods để truy xuất nhanh dữ liệu người dùng từ ClaimsPrincipal (User)
    /// </summary>
    public static class WebUserExtensions
    {
        /// <summary>
        /// Giải mã Cookie và chuyển thành đối tượng WebUserData
        /// </summary>
        public static WebUserData? GetUserData(this ClaimsPrincipal principal)
        {
            try
            {
                if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
                    return null;

                var userData = new WebUserData();

                // Sử dụng FindFirstValue để lấy giá trị từ Claim dựa trên tên thuộc tính
                userData.UserId = principal.FindFirstValue(nameof(userData.UserId));
                userData.UserName = principal.FindFirstValue(nameof(userData.UserName));
                userData.DisplayName = principal.FindFirstValue(nameof(userData.DisplayName));
                userData.Email = principal.FindFirstValue(nameof(userData.Email));
                userData.Photo = principal.FindFirstValue(nameof(userData.Photo));
                userData.Phone = principal.FindFirstValue(nameof(userData.Phone));
                userData.Province = principal.FindFirstValue(nameof(userData.Province));
                userData.Address = principal.FindFirstValue(nameof(userData.Address));

                userData.Roles = new List<string>();
                foreach (var claim in principal.FindAll(ClaimTypes.Role))
                {
                    userData.Roles.Add(claim.Value);
                }

                return userData;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Helper lấy nhanh giá trị của một Claim dựa trên key
        /// </summary>
        private static string FindFirstValue(this ClaimsPrincipal principal, string claimType)
        {
            return principal.FindFirst(claimType)?.Value ?? "";
        }
    }
}
