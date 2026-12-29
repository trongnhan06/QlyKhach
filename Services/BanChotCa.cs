using System;
using System.Collections.Generic;
using QuanLyKhachSan.Models;

namespace QuanLyKhachSan.Services
{
    public sealed partial class DichVuChotCa
    {
        /// <summary>
        /// Bản chụp hồ sơ khách và số liệu thống kê tại thời điểm chốt ca.
        /// </summary>
        public sealed record BanChotCa(
            DateTime Ngay,
            string TenCa,
            DateTime ThoiDiemChot,
            string CanBoGiao,
            string CanBoNhan,
            string GhiChu,
            int TongLuot,
            int SoDaRa,
            int SoConTrong,
            int SoTheChuaTra,
            IReadOnlyList<KhachRaVao> DanhSachLucChot);
    }
}