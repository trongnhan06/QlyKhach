using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuanLyKhachSan.Components;
using QuanLyKhachSan.Models;
using QuanLyKhachSan.Services;
using Radzen;

const string GioiHanDangNhap = "GioiHanDangNhap";
const int DoDaiTenTaiKhoanToiDa = 100;
const int DoDaiMatKhauToiDa = 256;
const int SoLanThuDangNhapToiDa = 10;
const int ThoiGianCuaSoGioiHanPhut = 1;
const int ThoiGianHetHanPhienPhut = 30;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình giới hạn tần suất yêu cầu đăng nhập
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(GioiHanDangNhap, nguCanhHttp =>
    {
        IPAddress? diaChiIp = nguCanhHttp.Connection.RemoteIpAddress;
        if (diaChiIp?.IsIPv4MappedToIPv6 == true)
        {
            diaChiIp = diaChiIp.MapToIPv4();
        }

        return RateLimitPartition.GetFixedWindowLimiter(
            diaChiIp?.ToString() ?? "khong-xac-dinh",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = SoLanThuDangNhapToiDa,
                Window = TimeSpan.FromMinutes(ThoiGianCuaSoGioiHanPhut),
                QueueLimit = 0
            });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan thoiGianCho))
        {
            int soGiayCho = Math.Max(1, (int)Math.Ceiling(thoiGianCho.TotalSeconds));
            context.HttpContext.Response.Headers["Retry-After"] =
                soGiayCho.ToString(CultureInfo.InvariantCulture);
        }

        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Bạn đã gửi quá nhiều yêu cầu đăng nhập. Vui lòng thử lại sau ít phút.",
            cancellationToken);
    };
});

// 2. Đăng ký các dịch vụ ứng dụng và giao diện
builder.Services.AddSingleton<DichVuKhachRaVao>();
builder.Services.AddSingleton<DichVuChotCa>();
builder.Services.AddScoped<DichVuXacThuc>();
builder.Services.AddSingleton<DichVuNhatKy>();

builder.Services.AddRadzenComponents();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// 3. Cấu hình xác thực qua Cookie
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.Name = "QuanLyKhach_XacThuc";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(ThoiGianHetHanPhienPhut);
        options.SlidingExpiration = true;
    });

// 4. Cấu hình các chính sách phân quyền theo vai trò
builder.Services.AddAuthorization(options =>
{
    string[] tatCaVaiTro = { "Admin", "TiepTan", "TrucBan" };
    string[] nhomAdminTrucBan = { "Admin", "TrucBan" };
    string[] nhomAdminTiepTan = { "Admin", "TiepTan" };
    string[] nhomAdmin = { "Admin" };

    void ThemQuyen(string tenQuyen, params string[] danhSachVaiTro)
    {
        options.AddPolicy(tenQuyen, policy =>
            policy.RequireAuthenticatedUser().RequireRole(danhSachVaiTro));
    }

    ThemQuyen("XemTongQuan", tatCaVaiTro);
    ThemQuyen("QuanLyKhach", tatCaVaiTro);
    ThemQuyen("CheckInKhach", tatCaVaiTro);
    ThemQuyen("CheckOutThuong", tatCaVaiTro);
    ThemQuyen("SuaThongTinTiepDon", tatCaVaiTro);
    ThemQuyen("TraCuuLichSu", tatCaVaiTro);
    ThemQuyen("XemNhatKyToanHeThong", nhomAdmin);
    ThemQuyen("XemLichHen", tatCaVaiTro);
    ThemQuyen("TaoLichHen", nhomAdminTiepTan);
    ThemQuyen("SuaLichHenChuaTiepNhan", nhomAdminTiepTan);
    ThemQuyen("DuyetLichHen", nhomAdminTrucBan);
    ThemQuyen("HuyLichHen", tatCaVaiTro);
    ThemQuyen("QuetQR", nhomAdminTrucBan);
    ThemQuyen("XacNhanVaoBangQR", nhomAdminTrucBan);
    ThemQuyen("XacNhanRaBangQR", nhomAdminTrucBan);
    ThemQuyen("QuanLyTaiKhoan", nhomAdmin);
    ThemQuyen("XemBaoCaoCaTruc", nhomAdminTrucBan);
    ThemQuyen("InBienBanCaTruc", nhomAdminTrucBan);
    ThemQuyen("ChotBanGiaoCa", nhomAdminTrucBan);
    ThemQuyen("XemChiTietKhach", tatCaVaiTro);
});

builder.Services.AddCascadingAuthenticationState();

WebApplication app = builder.Build();

// Khởi tạo sẵn dữ liệu mẫu khách ra vào và lịch hẹn ngay khi mở ứng dụng
_ = app.Services.GetRequiredService<DichVuKhachRaVao>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// 5. Bổ sung các header bảo mật cho phản hồi HTTP
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("X-XSS-Protection", "1; mode=block");
    await next();
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// 6. Endpoint xử lý đăng nhập và đăng xuất
app.MapPost("/auth/login", async (
    HttpContext nguCanhHttp,
    IAntiforgery chongGiaMao,
    DichVuXacThuc dichVuXacThuc,
    DichVuNhatKy dichVuNhatKy) =>
{
    try
    {
        await chongGiaMao.ValidateRequestAsync(nguCanhHttp);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest("Yêu cầu không hợp lệ.");
    }

    IFormCollection duLieuForm = await nguCanhHttp.Request.ReadFormAsync();
    string tenTaiKhoan = duLieuForm["TenTaiKhoan"].ToString().Trim();
    string matKhau = duLieuForm["MatKhau"].ToString();

    if (string.IsNullOrWhiteSpace(tenTaiKhoan) ||
        string.IsNullOrWhiteSpace(matKhau) ||
        tenTaiKhoan.Length > DoDaiTenTaiKhoanToiDa ||
        matKhau.Length > DoDaiMatKhauToiDa)
    {
        return Results.LocalRedirect("/login?loi=1");
    }

    if (!Regex.IsMatch(tenTaiKhoan, "^[a-zA-Z0-9_.\\-@]+$"))
    {
        return Results.LocalRedirect("/login?loi=2");
    }

    NguoiDung? taiKhoan = dichVuXacThuc.TimNguoiDungHopLe(tenTaiKhoan, matKhau);
    if (taiKhoan == null ||
        (taiKhoan.VaiTro != "Admin" &&
         taiKhoan.VaiTro != "TiepTan" &&
         taiKhoan.VaiTro != "TrucBan"))
    {
        return Results.LocalRedirect("/login?loi=1");
    }

    var danhSachQuyen = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, taiKhoan.IdNguoiDung),
        new Claim(ClaimTypes.Name, taiKhoan.TenDangNhap),
        new Claim(ClaimTypes.Role, taiKhoan.VaiTro)
    };

    var danhTinh = new ClaimsIdentity(
        danhSachQuyen,
        CookieAuthenticationDefaults.AuthenticationScheme);

    var nguoiDung = new ClaimsPrincipal(danhTinh);

    await nguCanhHttp.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        nguoiDung,
        new AuthenticationProperties
        {
            IsPersistent = false
        });

    await dichVuNhatKy.ThuGhiXacThucAsync(
        "Đăng nhập hệ thống",
        $"Đăng nhập thành công - Vai trò: {taiKhoan.VaiTro}",
        taiKhoan.TenDangNhap);

    return Results.LocalRedirect("/tong-quan");
}).RequireRateLimiting(GioiHanDangNhap);

app.MapPost("/auth/logout", async (
    HttpContext nguCanhHttp,
    IAntiforgery chongGiaMao,
    DichVuNhatKy dichVuNhatKy) =>
{
    try
    {
        await chongGiaMao.ValidateRequestAsync(nguCanhHttp);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest("Yêu cầu không hợp lệ.");
    }

    string tenTaiKhoan = nguCanhHttp.User.Identity?.Name ?? "KhongXacDinh";

    await nguCanhHttp.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    await dichVuNhatKy.ThuGhiXacThucAsync(
        "Đăng xuất hệ thống",
        "Người dùng kết thúc phiên đăng nhập",
        tenTaiKhoan);

    return Results.LocalRedirect("/login");
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();