using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace QuanLyKhachSan.Models
{
    /// <summary>
    /// Thông tin và trạng thái của một lượt khách ra hoặc vào cổng.
    /// </summary>
    public partial class KhachRaVao
    {
        [Key]
        [Display(Name = "Mã lượt khách")]
        [Description("Mã định danh lượt khách ra vào")]
        public int IdKhachRaVao { get; set; }

        public int? IdLichHen { get; set; }

        // 1. Nhóm định danh và phân loại khách
        [Required(ErrorMessage = "Vui lòng nhập họ và tên khách")]
        [Display(Name = "Họ và tên")]
        [Description("Họ và tên đầy đủ của khách")]
        public string? HoTen { get; set; }

        [Display(Name = "Số CCCD / Số hiệu")]
        [Description("Số Căn cước công dân, Hộ chiếu hoặc Số hiệu CAND")]
        public string? SoCCCD { get; set; }

        [Display(Name = "Số điện thoại")]
        [Description("Số điện thoại liên hệ của khách")]
        public string? SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phân loại khách")]
        [Display(Name = "Phân loại khách")]
        [Description("Khách nội bộ hoặc Khách ở ngoài")]
        public string? PhanLoaiKhach { get; set; } = "Khách ở ngoài";

        [Display(Name = "Đơn vị của khách")]
        [Description("Công ty hoặc đơn vị công tác của khách đến")]
        public string? DonViKhach { get; set; }

        // 2. Nhóm thông tin tiếp đón và làm việc
        [Required(ErrorMessage = "Vui lòng nhập tên người tiếp đón / làm việc")]
        [Display(Name = "Làm việc với ai")]
        [Description("Họ tên cán bộ/nhân viên tiếp đón hoặc khách lưu trú")]
        public string? NguoiTiepDon { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập đơn vị hoặc số phòng tiếp đón")]
        [Display(Name = "Đơn vị / Số phòng")]
        [Description("Phòng ban làm việc hoặc Số phòng khách sạn")]
        public string? DonViTiepDon { get; set; }

        [Display(Name = "Nội dung làm việc")]
        [Description("Mục đích vào công ty/khách sạn")]
        public string? MucDich { get; set; }

        [Display(Name = "Số người đi cùng")]
        [Description("Số lượng người đi cùng trong đoàn")]
        public int? SoNguoiDiCung { get; set; } = 0;

        // 3. Nhóm thời gian vào và ra
        [Required(ErrorMessage = "Vui lòng nhập giờ vào")]
        [Display(Name = "Giờ vào")]
        [Description("Thời gian thực tế khách vào cổng")]
        public DateTime? GioVao { get; set; } = DateTime.Now;

        [Display(Name = "Giờ dự kiến ra")]
        [Description("Thời gian dự kiến kết thúc làm việc")]
        public DateTime? GioDuKienRa { get; set; }

        [Display(Name = "Giờ ra")]
        [Description("Thời gian thực tế khách rời khỏi đơn vị/khách sạn")]
        public DateTime? GioRa { get; set; }

        // 4. Nhóm kiểm soát thẻ, phương tiện và an ninh
        [Display(Name = "Mã thẻ khách")]
        [Description("Mã số thẻ khách hoặc thẻ từ thang máy cấp phát")]
        public string? MaTheKhach { get; set; }

        [Display(Name = "Đã trả thẻ")]
        [Description("Trạng thái thu hồi thẻ khi khách ra về")]
        public bool? HasTraThe { get; set; } = false;

        [Display(Name = "Biển số xe")]
        [Description("Biển kiểm soát phương tiện của khách")]
        public string? BienSoXe { get; set; }

        [Display(Name = "Tài sản mang theo")]
        [Description("Thiết bị, vật tư mang vào hoặc mang ra")]
        public string? TaiSanMangTheo { get; set; }

        [Display(Name = "Trạng thái")]
        [Description("Trạng thái hiện diện của khách")]
        public string? TrangThai { get; set; } = "Đang ở trong";

        [Display(Name = "Ghi chú")]
        [Description("Ghi chú thêm của lễ tân hoặc trực ban")]
        public string? GhiChu { get; set; }

        // Định dạng mã hiển thị từ IdKhachRaVao để không phải lưu thêm trường dư thừa
        public string MaLuotHienThi => $"LK-{IdKhachRaVao:D6}";
    }
}