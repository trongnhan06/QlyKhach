using System.Collections.Generic;

namespace QuanLyKhachSan.Services
{
    /// <summary>
    /// Kho lưu trữ lịch hẹn dùng chung trong suốt thời gian ứng dụng chạy.
    /// </summary>
    public static partial class KhoLichHen
    {
        public static readonly object Khoa = new();

        public static readonly List<LichHen> Kho = new();

        public static int IdTiepTheo = 1;
    }
}