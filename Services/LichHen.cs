using System;

namespace QuanLyKhachSan.Services
{
    public static partial class KhoLichHen
    {
        /// <summary>
        /// Thông tin khách, thời gian và trạng thái của một lịch hẹn công tác.
        /// </summary>
        public class LichHen
        {
            public int Id { get; set; }

            public string MaQr { get; set; } = Guid.NewGuid().ToString("N");

            public string HoTen { get; set; } = string.Empty;

            public string CCCD { get; set; } = string.Empty;

            public string SoDienThoai { get; set; } = string.Empty;

            public string DonViKhach { get; set; } = string.Empty;

            public int SoNguoiDiCung { get; set; }

            public string BienSoXe { get; set; } = string.Empty;

            public string MaCanBo { get; set; } = string.Empty;

            public string NguoiTiepDon { get; set; } = string.Empty;

            public string PhongBan { get; set; } = string.Empty;

            public string PhongHop { get; set; } = string.Empty;

            public DateTime BatDau { get; set; }

            public DateTime KetThuc { get; set; }

            public string MucDich { get; set; } = string.Empty;

            public string TrangThai { get; set; } = "Chờ duyệt";
        }
    }
}