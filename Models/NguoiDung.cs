using System.ComponentModel.DataAnnotations;

namespace QuanLyKhachSan.Models
{
    /// <summary>
    /// Thông tin định danh, xác thực và vai trò của người dùng.
    /// </summary>
    public partial class NguoiDung
    {
        [Key]
        [Required]
        [Display(Name = "Mã người dùng")]
        public string IdNguoiDung { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Mật khẩu đã băm")]
        public string MatKhauHash { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Vai trò")]
        public string VaiTro { get; set; } = string.Empty;
    }
}