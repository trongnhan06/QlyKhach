using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using QuanLyKhachSan.Models;

namespace QuanLyKhachSan.Services
{
    /// <summary>
    /// Xác thực thông tin tài khoản người dùng được khai báo trong cấu hình hệ thống.
    /// </summary>
    public class DichVuXacThuc
    {
        private readonly IConfiguration _cauHinh;
        private readonly PasswordHasher<string> _boBamMatKhau;

        /// <summary>
        /// Khởi tạo dịch vụ xác thực.
        /// </summary>
        /// <param name="cauHinh">Cấu hình hệ thống.</param>
        public DichVuXacThuc(IConfiguration cauHinh)
        {
            _cauHinh = cauHinh;
            _boBamMatKhau = new PasswordHasher<string>();
        }

        /// <summary>
        /// Tìm và xác thực tài khoản dựa trên tên đăng nhập và mật khẩu.
        /// </summary>
        /// <param name="tenTaiKhoan">Tên đăng nhập cần kiểm tra.</param>
        /// <param name="matKhau">Mật khẩu người dùng nhập.</param>
        /// <returns>Đối tượng người dùng nếu hợp lệ; ngược lại trả về null.</returns>
        public NguoiDung? TimNguoiDungHopLe(string tenTaiKhoan, string matKhau)
        {
            if (string.IsNullOrWhiteSpace(tenTaiKhoan) ||
                string.IsNullOrWhiteSpace(matKhau))
            {
                return null;
            }

            List<NguoiDung> danhSachNguoiDung = NguoiDungGenerator.TaoDanhSach(_cauHinh);
            NguoiDung? nguoiDung = danhSachNguoiDung.FirstOrDefault(
                taiKhoan => taiKhoan.TenDangNhap == tenTaiKhoan);

            if (nguoiDung == null || string.IsNullOrWhiteSpace(nguoiDung.MatKhauHash))
            {
                return null;
            }

            try
            {
                PasswordVerificationResult ketQuaXacThuc = _boBamMatKhau.VerifyHashedPassword(
                    nguoiDung.TenDangNhap,
                    nguoiDung.MatKhauHash,
                    matKhau);

                return ketQuaXacThuc != PasswordVerificationResult.Failed
                    ? nguoiDung
                    : null;
            }
            catch (FormatException)
            {
                // Chuỗi băm trong cấu hình không đúng chuẩn Base64
                return null;
            }
        }
    }
}