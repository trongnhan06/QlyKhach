using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components;
using QuanLyKhachSan.Services;

namespace QuanLyKhachSan.Components.Shared;

// Dùng chung phần kiểm tra Policy; chỉ UI và component, không thay đổi quyền đã khai báo ở Program.cs.
/// <summary>Cung cấp kiểm tra quyền và ghi nhật ký cho các trang Blazor.</summary>
public abstract class TrangCoPhanQuyen : ComponentBase
{
    [Inject]
    protected IAuthorizationService DichVuPhanQuyen { get; set; } = default!;

    [CascadingParameter]
    protected Task<AuthenticationState>? TrangThaiDangNhap { get; set; }

    protected async Task<bool> CoQuyenAsync(string tenChinhSach)
    {
        if (TrangThaiDangNhap == null)
        {
            return false;
        }

        var trangThai = await TrangThaiDangNhap;
        var ketQua = await DichVuPhanQuyen.AuthorizeAsync(trangThai.User, tenChinhSach);
        return ketQua.Succeeded;
    }

    [Inject]
    protected DichVuNhatKy DichVuNhatKy { get; set; } = default!;

    protected async Task GhiNhatKyAsync(
        string tieuDe,
        int? idKhach,
        string moTa,
        bool isLuotRa = false)
    {
        if (TrangThaiDangNhap == null)
        {
            throw new InvalidOperationException("Thiếu trạng thái đăng nhập.");
        }

        var trangThai = await TrangThaiDangNhap;
        var nguoiDung = trangThai.User;

        if (nguoiDung.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException();
        }

        await DichVuNhatKy.GhiAsync(
            tieuDe,
            idKhach,
            moTa,
            nguoiDung.Identity.Name ?? "KhongXacDinh",
            isLuotRa
        );
    }

}
