using SV22T1020653.Shop;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Globalization;
using SV22T1020653.BusinessLayers;

var builder = WebApplication.CreateBuilder(args);

// 1. Add services
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews()
                .AddMvcOptions(option =>
                {
                    option.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                });

// 2. Configure Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.Cookie.Name = "SV22T1020653.Shop.Auth";
                    option.LoginPath = "/Account/Login";
                    option.AccessDeniedPath = "/Account/AccessDenied";
                    option.ExpireTimeSpan = TimeSpan.FromDays(7);
                    option.SlidingExpiration = true;
                    option.Cookie.HttpOnly = true;
                });

// 3. Configure Session
builder.Services.AddSession(option =>
{
    option.IdleTimeout = TimeSpan.FromHours(2);
    option.Cookie.HttpOnly = true;
    option.Cookie.IsEssential = true;
});

var app = builder.Build();

// 4. Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

// --- THỨ TỰ QUAN TRỌNG: Session -> Authentication -> Authorization ---
app.UseSession();         // Khởi tạo phiên làm việc (Giỏ hàng)
app.UseAuthentication();  // Xác nhận danh tính
app.UseAuthorization();   // Kiểm tra quyền (Admin/Sales...)

// 5. Configure Routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 6. Configure Culture (Định dạng ngày tháng/tiền tệ Việt Nam)
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// 7. Configure Application Context (Dùng IHttpContextAccessor)
ApplicationContext.Configure(
    httpContextAccessor: app.Services.GetRequiredService<IHttpContextAccessor>(),
    webHostEnvironment: app.Services.GetRequiredService<IWebHostEnvironment>(),
    configuration: app.Configuration
);

// 8. Initialize Business Layer (Kết nối Database)
string connectionString = app.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("ConnectionString 'LiteCommerceDB' not found.");

SV22T1020653.BusinessLayers.Configuration.Initialize(connectionString);

app.Run();