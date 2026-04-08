using Microsoft.AspNetCore.Mvc;
using SV22T1020653.Admin;
using SV22T1020653.BusinessLayers;
using SV22T1020653.Models.Catalog;

namespace SV22T1020162.Admin.Controllers
{
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH_INPUT = "ProductSearchInput";

        #region Product (Mặt hàng chính)

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH_INPUT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH_INPUT, input);
            return PartialView(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            return View("Edit", new Product() { ProductID = 0, IsSelling = true });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                // 1. Validation dữ liệu đầu vào
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");
                if (data.CategoryID <= 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");
                if (data.SupplierID <= 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                // 2. Xử lý File ảnh
                if (uploadPhoto != null)
                {
                    var ext = Path.GetExtension(uploadPhoto.FileName).ToLower();
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    if (!allowed.Contains(ext))
                        ModelState.AddModelError(nameof(data.Photo), "Ảnh không đúng định dạng (.jpg, .png, .gif)");

                    if (ModelState.IsValid)
                    {
                        // Tạo tên file duy nhất
                        string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName.Replace(" ", "_")}";

                        // --- ĐƯỜNG DẪN ADMIN ---
                        string adminFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products");
                        if (!Directory.Exists(adminFolder)) Directory.CreateDirectory(adminFolder);
                        string adminFilePath = Path.Combine(adminFolder, fileName);

                        // --- ĐƯỜNG DẪN SHOP (WEB KHÁCH HÀNG) ---
                        // Điều chỉnh "SV22T1020653.Shop" cho khớp với tên folder project của bạn
                        string shopFolder = Path.Combine(Directory.GetCurrentDirectory(), "..", "SV22T1020653.Shop", "wwwroot", "images", "products");

                        // Lưu file vào Admin trước
                        using (var stream = new FileStream(adminFilePath, FileMode.Create))
                        {
                            await uploadPhoto.CopyToAsync(stream);
                        }

                        // Copy file sang Shop nếu tìm thấy folder Shop
                        try
                        {
                            if (!Directory.Exists(shopFolder)) Directory.CreateDirectory(shopFolder);
                            string shopFilePath = Path.Combine(shopFolder, fileName);
                            System.IO.File.Copy(adminFilePath, shopFilePath, true);
                        }
                        catch { /* Ghi log hoặc bỏ qua nếu không tìm thấy thư mục Shop */ }

                        data.Photo = fileName;
                    }
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật mặt hàng";
                    ViewBag.Photos = await CatalogDataService.ListPhotosAsync(data.ProductID);
                    ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(data.ProductID);
                    return View("Edit", data);
                }

                // 3. Lưu vào Database
                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(model);
        }

        #endregion

        #region PHOTO (Quản lý ảnh phụ)

        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung ảnh phụ";
            return View("EditPhoto", new ProductPhoto() { ProductID = id, PhotoID = 0, DisplayOrder = 1, IsHidden = false });
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật ảnh phụ";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            // Bắt buộc chọn ảnh nếu là thêm mới
            if (data.PhotoID == 0 && uploadPhoto == null)
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn file ảnh");

            if (uploadPhoto != null)
            {
                var ext = Path.GetExtension(uploadPhoto.FileName).ToLower();
                var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                if (!allowed.Contains(ext))
                    ModelState.AddModelError(nameof(data.Photo), "Định dạng file không hợp lệ");

                if (ModelState.IsValid)
                {
                    string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName.Replace(" ", "_")}";

                    // --- ĐƯỜNG DẪN ADMIN ---
                    string adminFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products");
                    if (!Directory.Exists(adminFolder)) Directory.CreateDirectory(adminFolder);
                    string adminFilePath = Path.Combine(adminFolder, fileName);

                    // --- ĐƯỜNG DẪN SHOP ---
                    string shopFolder = Path.Combine(Directory.GetCurrentDirectory(), "..", "SV22T1020653.Shop", "wwwroot", "images", "products");

                    // Lưu vào Admin
                    using (var stream = new FileStream(adminFilePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    // Copy sang Shop
                    try
                    {
                        if (!Directory.Exists(shopFolder)) Directory.CreateDirectory(shopFolder);
                        string shopFilePath = Path.Combine(shopFolder, fileName);
                        System.IO.File.Copy(adminFilePath, shopFilePath, true);
                    }
                    catch { /* Bỏ qua nếu lỗi đường dẫn */ }

                    data.Photo = fileName;
                }
            }

            if (!ModelState.IsValid) return View("EditPhoto", data);

            // Lưu vào Database
            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }
        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeletePhotoAsync(photoId);
                return RedirectToAction("Edit", new { id });
            }
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            return View(model);
        }

        #endregion

        #region ATTRIBUTE (Quản lý thuộc tính)

        public IActionResult CreateAttribute(int id)
        {
            ViewBag.Title = "Bổ sung thuộc tính";
            return View("EditAttribute", new ProductAttribute() { ProductID = id, AttributeID = 0, DisplayOrder = 1 });
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật thuộc tính";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị không được để trống");

            if (!ModelState.IsValid) return View("EditAttribute", data);

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteAttributeAsync(attributeId);
                return RedirectToAction("Edit", new { id });
            }
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            return View(model);
        }

        #endregion
    }
}