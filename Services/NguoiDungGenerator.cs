using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Microsoft.Extensions.Configuration;
using QuanLyKhachSan.Models;

namespace QuanLyKhachSan.Services
{
    /// <summary>
    /// Đọc cấu hình ứng dụng để khởi tạo danh sách tài khoản hệ thống.
    /// </summary>
    public static class NguoiDungGenerator
    {
        /// <summary>
        /// Tạo danh sách người dùng từ thông tin khai báo trong cấu hình.
        /// </summary>
        /// <param name="cauHinh">Cấu hình ứng dụng.</param>
        /// <returns>Danh sách tài khoản hợp lệ.</returns>
        public static List<NguoiDung> TaoDanhSach(IConfiguration cauHinh)
        {
            ArgumentNullException.ThrowIfNull(cauHinh);

            var danhSach = new List<NguoiDung>();

            ThemTaiKhoanNeuHopLe(
                danhSach,
                cauHinh,
                "TaiKhoanAdmin",
                "Quản trị viên",
                "Admin");

            ThemTaiKhoanNeuHopLe(
                danhSach,
                cauHinh,
                "TaiKhoanNhanVien",
                "Nhân viên tiếp tân",
                "TiepTan");

            ThemTaiKhoanNeuHopLe(
                danhSach,
                cauHinh,
                "TaiKhoanTrucBan",
                "Cán bộ trực ban",
                "TrucBan");

            return danhSach;
        }

        private static void ThemTaiKhoanNeuHopLe(
            List<NguoiDung> danhSach,
            IConfiguration cauHinh,
            string tenMucCauHinh,
            string hoTenHienThi,
            string vaiTro)
        {
            string? tenDangNhap = cauHinh[$"{tenMucCauHinh}:TenDangNhap"]?.Trim();
            string? matKhauBam = cauHinh[$"{tenMucCauHinh}:MatKhauBam"]?.Trim();

            if (string.IsNullOrWhiteSpace(tenDangNhap) ||
                string.IsNullOrWhiteSpace(matKhauBam))
            {
                return;
            }

            bool isTrungTenDangNhap = danhSach.Any(taiKhoan => string.Equals(
                taiKhoan.TenDangNhap,
                tenDangNhap,
                StringComparison.OrdinalIgnoreCase));

            if (isTrungTenDangNhap)
            {
                return;
            }

            // Mã hóa HTML để tránh lỗi hiển thị hoặc XSS khi xuất trực tiếp tên tài khoản
            string tenAnToan = WebUtility.HtmlEncode(tenDangNhap);

            danhSach.Add(new NguoiDung
            {
                IdNguoiDung = tenAnToan,
                TenDangNhap = tenAnToan,
                HoTen = hoTenHienThi,
                MatKhauHash = matKhauBam,
                VaiTro = vaiTro
            });
        }
    }
}