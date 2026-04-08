using SV22T1020653.BusinessLayers;
using SV22T1020653.DataLayers.Interfaces;
using SV22T1020653.DataLayers.SQLServer;
using SV22T1020653.Models.Common;
using SV22T1020653.Models.Partner;

/// <summary>
/// Cung cấp các chức năng xử lý dữ liệu liên quan đến các đối tác của hệ thống
/// bao gồm: nhà cung cấp (Supplier), khách hàng (Customer) và người giao hàng (Shipper)
/// </summary>
public static class PartnerDataService
{
    private static readonly IGenericRepository<Supplier> supplierDB;
    private static readonly ICustomerRepository customerDB;
    private static readonly IGenericRepository<Shipper> shipperDB;

    /// <summary>
    /// Ctor
    /// </summary>
    static PartnerDataService()
    {
        supplierDB = new SupplierRepository(Configuration.ConnectionString);
        customerDB = new CustomerRepository(Configuration.ConnectionString);
        shipperDB = new ShipperRepository(Configuration.ConnectionString);
    }

    #region Supplier

    /// <summary>
    /// Tìm kiếm và lấy danh sách nhà cung cấp dưới dạng phân trang.
    /// </summary>
    /// <param name="input">
    /// Thông tin tìm kiếm và phân trang (từ khóa tìm kiếm, trang cần hiển thị, số dòng mỗi trang).
    /// </param>
    /// <returns>
    /// Kết quả tìm kiếm dưới dạng danh sách nhà cung cấp có phân trang.
    /// </returns>
    public static async Task<PagedResult<Supplier>> ListSuppliersAsync(PaginationSearchInput input)
    {
        return await supplierDB.ListAsync(input);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một nhà cung cấp dựa vào mã nhà cung cấp.
    /// </summary>
    /// <param name="supplierID">Mã nhà cung cấp cần tìm.</param>
    /// <returns>
    /// Đối tượng Supplier nếu tìm thấy, ngược lại trả về null.
    /// </returns>
    public static async Task<Supplier?> GetSupplierAsync(int supplierID)
    {
        return await supplierDB.GetAsync(supplierID);
    }

    /// <summary>
    /// Bổ sung một nhà cung cấp mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin nhà cung cấp cần bổ sung.</param>
    /// <returns>Mã nhà cung cấp được tạo mới.</returns>
    public static async Task<int> AddSupplierAsync(Supplier data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (string.IsNullOrWhiteSpace(data.SupplierName))
            throw new ArgumentException("Tên nhà cung cấp không được để trống");

        // Chuẩn hóa
        data.SupplierName = data.SupplierName.Trim();
        data.Address = data.Address?.Trim();
        data.Phone = data.Phone?.Trim();
        data.Email = data.Email?.Trim();

        return await supplierDB.AddAsync(data);
    }

    /// <summary>
    /// Cập nhật thông tin của một nhà cung cấp.
    /// </summary>
    /// <param name="data">Thông tin nhà cung cấp cần cập nhật.</param>
    /// <returns>
    /// True nếu cập nhật thành công, ngược lại False.
    /// </returns>
    public static async Task<bool> UpdateSupplierAsync(Supplier data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (data.SupplierID <= 0)
            throw new ArgumentException("Mã nhà cung cấp không hợp lệ");

        if (string.IsNullOrWhiteSpace(data.SupplierName))
            throw new ArgumentException("Tên nhà cung cấp không được để trống");

        var oldData = await supplierDB.GetAsync(data.SupplierID);
        if (oldData == null)
            return false;

        // Chuẩn hóa
        data.SupplierName = data.SupplierName.Trim();
        data.Address = data.Address?.Trim();
        data.Phone = data.Phone?.Trim();
        data.Email = data.Email?.Trim();

        return await supplierDB.UpdateAsync(data);
    }

    /// <summary>
    /// Xóa một nhà cung cấp dựa vào mã nhà cung cấp.
    /// </summary>
    /// <param name="supplierID">Mã nhà cung cấp cần xóa.</param>
    /// <returns>
    /// True nếu xóa thành công, False nếu nhà cung cấp đang được sử dụng
    /// hoặc việc xóa không thực hiện được.
    /// </returns>
    public static async Task<bool> DeleteSupplierAsync(int supplierID)
    {
        if (await supplierDB.IsUsedAsync(supplierID))
            return false;

        return await supplierDB.DeleteAsync(supplierID);
    }

    /// <summary>
    /// Kiểm tra xem một nhà cung cấp có đang được sử dụng trong dữ liệu hay không.
    /// </summary>
    /// <param name="supplierID">Mã nhà cung cấp cần kiểm tra.</param>
    /// <returns>
    /// True nếu nhà cung cấp đang được sử dụng, ngược lại False.
    /// </returns>
    public static async Task<bool> IsUsedSupplierAsync(int supplierID)
    {
        return await supplierDB.IsUsedAsync(supplierID);
    }

    #endregion

    #region Customer

    /// <summary>
    /// Tìm kiếm và lấy danh sách khách hàng dưới dạng phân trang.
    /// </summary>
    /// <param name="input">
    /// Thông tin tìm kiếm và phân trang.
    /// </param>
    /// <returns>
    /// Danh sách khách hàng phù hợp với điều kiện tìm kiếm.
    /// </returns>
    public static async Task<PagedResult<Customer>> ListCustomersAsync(PaginationSearchInput input)
    {
        return await customerDB.ListAsync(input);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một khách hàng dựa vào mã khách hàng.
    /// </summary>
    /// <param name="customerID">Mã khách hàng cần tìm.</param>
    /// <returns>
    /// Đối tượng Customer nếu tìm thấy, ngược lại trả về null.
    /// </returns>
    public static async Task<Customer?> GetCustomerAsync(int customerID)
    {
        return await customerDB.GetAsync(customerID);
    }

    /// <summary>
    /// Bổ sung một khách hàng mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin khách hàng cần bổ sung.</param>
    /// <returns>Mã khách hàng được tạo mới.</returns>
    //public static async Task<int> AddCustomerAsync(Customer data)
    //{
    //    if (data == null)
    //        throw new ArgumentNullException(nameof(data));

    //    if (string.IsNullOrWhiteSpace(data.CustomerName))
    //        throw new ArgumentException("Tên khách hàng không được để trống");

    //    if (string.IsNullOrWhiteSpace(data.ContactName))
    //        throw new ArgumentException("Tên giao dịch không được để trống");

    //    if (string.IsNullOrWhiteSpace(data.Email))
    //        throw new ArgumentException("Email không được để trống");

    //    // Chuẩn hóa
    //    data.CustomerName = data.CustomerName.Trim();
    //    data.ContactName = data.ContactName.Trim();
    //    data.Address = data.Address?.Trim();
    //    data.Phone = data.Phone?.Trim();
    //    data.Email = data.Email.Trim();

    //    // Kiểm tra email trùng
    //    if (!await customerDB.ValidateEmailAsync(data.Email, 0))
    //        throw new ArgumentException("Email đã tồn tại");

    //    return await customerDB.AddAsync(data);
    //}

    /// <summary>
    /// Bổ sung một khách hàng mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin khách hàng cần bổ sung.</param>
    /// <returns>Mã khách hàng được tạo mới.</returns>
    public static async Task<int> AddCustomerAsync(Customer data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        // 1. Kiểm tra các trường bắt buộc tối thiểu
        if (string.IsNullOrWhiteSpace(data.Email))
            throw new ArgumentException("Email không được để trống");

        if (string.IsNullOrWhiteSpace(data.Password))
            throw new ArgumentException("Mật khẩu không được để trống");

        // 2. Xử lý dữ liệu mặc định cho các trường không nhập từ Modal (Email/Pass)
        // Gán tên khách hàng và tên giao dịch mặc định là Email nếu để trống
        if (string.IsNullOrWhiteSpace(data.CustomerName))
            data.CustomerName = data.Email;

        if (string.IsNullOrWhiteSpace(data.ContactName))
            data.ContactName = data.Email;

        // GIẢI QUYẾT LỖI FOREIGN KEY PROVINCE:
        // Nếu Province trống, lấy giá trị đầu tiên từ danh sách tỉnh thành hợp lệ trong DB
        if (string.IsNullOrWhiteSpace(data.Province))
        {
            var provinces = await DictionaryDataService.ListProvincesAsync();
            data.Province = provinces.FirstOrDefault()?.ProvinceName ?? "";
        }

        // 3. Chuẩn hóa dữ liệu
        data.CustomerName = data.CustomerName.Trim();
        data.ContactName = data.ContactName.Trim();
        data.Address = data.Address?.Trim() ?? "";
        data.Phone = data.Phone?.Trim() ?? "";
        data.Email = data.Email.Trim();
        data.Province = data.Province.Trim();

        // Đảm bảo tài khoản mới không bị khóa
        data.IsLocked = false;

        // 4. Kiểm tra email trùng
        if (!await customerDB.ValidateEmailAsync(data.Email, 0))
            throw new ArgumentException($"Email {data.Email} đã được sử dụng bởi tài khoản khác");

        // 5. Lưu vào CSDL
        // Lưu ý: data.Password lúc này ĐÃ PHẢI ĐƯỢC MÃ HÓA MD5 từ Controller truyền xuống
        return await customerDB.AddAsync(data);
    }

    /// <summary>
    /// Cập nhật thông tin của một khách hàng.
    /// </summary>
    /// <param name="data">Thông tin khách hàng cần cập nhật.</param>
    /// <returns>
    /// True nếu cập nhật thành công, ngược lại False.
    /// </returns>
    public static async Task<bool> UpdateCustomerAsync(Customer data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (data.CustomerID <= 0)
            throw new ArgumentException("Mã khách hàng không hợp lệ");

        if (string.IsNullOrWhiteSpace(data.CustomerName))
            throw new ArgumentException("Tên khách hàng không được để trống");

        if (string.IsNullOrWhiteSpace(data.ContactName))
            throw new ArgumentException("Tên giao dịch không được để trống");

        if (string.IsNullOrWhiteSpace(data.Email))
            throw new ArgumentException("Email không được để trống");

        var oldData = await customerDB.GetAsync(data.CustomerID);
        if (oldData == null)
            return false;

        // Chuẩn hóa
        data.CustomerName = data.CustomerName.Trim();
        data.ContactName = data.ContactName.Trim();
        data.Address = data.Address?.Trim();
        data.Phone = data.Phone?.Trim();
        data.Email = data.Email.Trim();

        // Kiểm tra email trùng
        if (!await customerDB.ValidateEmailAsync(data.Email, data.CustomerID))
            throw new ArgumentException("Email đã tồn tại");

        return await customerDB.UpdateAsync(data);
    }

    /// <summary>
    /// Xóa một khách hàng dựa vào mã khách hàng.
    /// </summary>
    /// <param name="customerID">Mã khách hàng cần xóa.</param>
    /// <returns>
    /// True nếu xóa thành công, False nếu khách hàng đang được sử dụng
    /// hoặc việc xóa không thực hiện được.
    /// </returns>
    public static async Task<bool> DeleteCustomerAsync(int customerID)
    {
        if (await customerDB.IsUsedAsync(customerID))
            return false;

        return await customerDB.DeleteAsync(customerID);
    }

    /// <summary>
    /// Kiểm tra xem một khách hàng có đang được sử dụng trong dữ liệu hay không.
    /// </summary>
    /// <param name="customerID">Mã khách hàng cần kiểm tra.</param>
    /// <returns>
    /// True nếu khách hàng đang được sử dụng, ngược lại False.
    /// </returns>
    public static async Task<bool> IsUsedCustomerAsync(int customerID)
    {
        return await customerDB.IsUsedAsync(customerID);
    }

    /// <summary>
    /// Kiểm tra xem email của khách hàng có hợp lệ không
    /// </summary>
    /// <param name="email">Địa chỉ email cần kiểm tra</param>
    /// <param name="customerID">
    /// Bằng 0 nếu kiểm tra email đối với khách hàng mới.
    /// Khác 0 nếu kiểm tra email của khách hàng có mã là <paramref name="customerID"/>
    /// </param>
    /// <returns></returns>
    public static async Task<bool> ValidateCustomerEmailAsync(string email, int customerID = 0)
    {
        return await customerDB.ValidateEmailAsync(email, customerID);
    }

    #endregion

    #region Shipper

    /// <summary>
    /// Tìm kiếm và lấy danh sách người giao hàng dưới dạng phân trang.
    /// </summary>
    /// <param name="input">
    /// Thông tin tìm kiếm và phân trang.
    /// </param>
    /// <returns>
    /// Danh sách người giao hàng phù hợp với điều kiện tìm kiếm.
    /// </returns>
    public static async Task<PagedResult<Shipper>> ListShippersAsync(PaginationSearchInput input)
    {
        return await shipperDB.ListAsync(input);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một người giao hàng dựa vào mã người giao hàng.
    /// </summary>
    /// <param name="shipperID">Mã người giao hàng cần tìm.</param>
    /// <returns>
    /// Đối tượng Shipper nếu tìm thấy, ngược lại trả về null.
    /// </returns>
    public static async Task<Shipper?> GetShipperAsync(int shipperID)
    {
        return await shipperDB.GetAsync(shipperID);
    }

    /// <summary>
    /// Bổ sung một người giao hàng mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin người giao hàng cần bổ sung.</param>
    /// <returns>Mã người giao hàng được tạo mới.</returns>
    public static async Task<int> AddShipperAsync(Shipper data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (string.IsNullOrWhiteSpace(data.ShipperName))
            throw new ArgumentException("Tên người giao hàng không được để trống");

        // Chuẩn hóa
        data.ShipperName = data.ShipperName.Trim();
        data.Phone = data.Phone?.Trim();

        return await shipperDB.AddAsync(data);
    }

    /// <summary>
    /// Cập nhật thông tin của một người giao hàng.
    /// </summary>
    /// <param name="data">Thông tin người giao hàng cần cập nhật.</param>
    /// <returns>
    /// True nếu cập nhật thành công, ngược lại False.
    /// </returns>
    public static async Task<bool> UpdateShipperAsync(Shipper data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (data.ShipperID <= 0)
            throw new ArgumentException("Mã người giao hàng không hợp lệ");

        if (string.IsNullOrWhiteSpace(data.ShipperName))
            throw new ArgumentException("Tên người giao hàng không được để trống");

        var oldData = await shipperDB.GetAsync(data.ShipperID);
        if (oldData == null)
            return false;

        // Chuẩn hóa
        data.ShipperName = data.ShipperName.Trim();
        data.Phone = data.Phone?.Trim();

        return await shipperDB.UpdateAsync(data);
    }

    /// <summary>
    /// Xóa một người giao hàng dựa vào mã người giao hàng.
    /// </summary>
    /// <param name="shipperID">Mã người giao hàng cần xóa.</param>
    /// <returns>
    /// True nếu xóa thành công, False nếu người giao hàng đang được sử dụng
    /// hoặc việc xóa không thực hiện được.
    /// </returns>
    public static async Task<bool> DeleteShipperAsync(int shipperID)
    {
        if (await shipperDB.IsUsedAsync(shipperID))
            return false;

        return await shipperDB.DeleteAsync(shipperID);
    }

    /// <summary>
    /// Kiểm tra xem một người giao hàng có đang được sử dụng trong dữ liệu hay không.
    /// </summary>
    /// <param name="shipperID">Mã người giao hàng cần kiểm tra.</param>
    /// <returns>
    /// True nếu người giao hàng đang được sử dụng, ngược lại False.
    /// </returns>
    public static async Task<bool> IsUsedShipperAsync(int shipperID)
    {
        return await shipperDB.IsUsedAsync(shipperID);
    }

    public static async Task AddSupplierAsync(Shipper data)
    {
        throw new NotImplementedException();
    }

    #endregion
}