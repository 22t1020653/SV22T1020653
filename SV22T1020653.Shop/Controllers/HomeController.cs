using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace SV22T1020653.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Trang chủ hiện tại sẽ tự động chuyển hướng sang trang danh sách sản phẩm
        /// </summary>
        public IActionResult Index()
        {
            // Chuyển hướng sang Action Index của ProductController
            return RedirectToAction("Index", "Product");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}