using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace QuanLyKhachSan.Services
{
    /// <summary>
    /// Kiểm tra quyền và lưu trữ các bản chốt ca trong bộ nhớ ứng dụng.
    /// </summary>
    public sealed partial class DichVuChotCa
    {
        private const string TenCaSang = "Ca Sáng (06:30 - 14:00)";
        private const string TenCaChieu = "Ca Chiều (14:00 - 22:00)";
        private const string TenCaDem = "Ca Đêm (22:00 - 06:30)";

        private const int GioKetThucCaSang = 14;
        private const int GioKetThucCaChieu = 22;
        private const int GioKetThucCaDem = 6;
        private const int PhutKetThucCaDem = 30;

        private readonly object _khoa = new();
        private readonly IAuthorizationService _dichVuPhanQuyen;
        private readonly Dictionary<(DateTime Ngay, string TenCa), BanChotCa> _banDaChot = new();

        /// <summary>
        /// Khởi tạo dịch vụ chốt ca.
        /// </summary>
        /// <param name="dichVuPhanQuyen">Dịch vụ kiểm tra quyền người dùng.</param>
        public DichVuChotCa(IAuthorizationService dichVuPhanQuyen)
        {
            _dichVuPhanQuyen = dichVuPhanQuyen;
        }

        /// <summary>
        /// Lấy bản sao của bản chốt ca theo ngày và tên ca.
        /// </summary>
        /// <param name="ngay">Ngày của ca trực.</param>
        /// <param name="tenCa">Tên ca trực cần tra cứu.</param>
        /// <returns>Bản sao của bản chốt ca nếu đã chốt; ngược lại trả về null.</returns>
        public BanChotCa? TimBanChot(DateTime ngay, string tenCa)
        {
            lock (_khoa)
            {
                BanChotCa? banChot = _banDaChot.GetValueOrDefault((ngay.Date, tenCa));
                if (banChot is null)
                {
                    return null;
                }

                return SaoChepBanChot(banChot);
            }
        }

        /// <summary>
        /// Kiểm tra điều kiện bàn giao và lưu bản chốt nếu ca chưa được chốt.
        /// </summary>
        /// <param name="banMoi">Thông tin bản chốt ca mới.</param>
        /// <param name="nguoiThaoTac">Thông tin định danh người thực hiện.</param>
        /// <returns>Kết quả xử lý và thông báo phản hồi.</returns>
        public async Task<(bool ThanhCong, string ThongBao)> ChotAsync(
            BanChotCa banMoi,
            ClaimsPrincipal nguoiThaoTac)
        {
            ArgumentNullException.ThrowIfNull(banMoi);

            // 1. Kiểm tra quyền chốt bàn giao ca
            AuthorizationResult ketQuaQuyen = await _dichVuPhanQuyen.AuthorizeAsync(
                nguoiThaoTac,
                "ChotBanGiaoCa");

            if (nguoiThaoTac?.Identity?.IsAuthenticated != true || !ketQuaQuyen.Succeeded)
            {
                return (false, "Bạn không có quyền chốt ca trực.");
            }

            // 2. Kiểm tra thông tin cán bộ giao và nhận ca
            if (string.IsNullOrWhiteSpace(banMoi.CanBoGiao) ||
                string.IsNullOrWhiteSpace(banMoi.CanBoNhan))
            {
                return (false, "Vui lòng nhập cán bộ giao và nhận ca.");
            }

            if (string.Equals(
                banMoi.CanBoGiao.Trim(),
                banMoi.CanBoNhan.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Cán bộ giao và nhận ca phải là hai người khác nhau.");
            }

            // 3. Xác định thời điểm kết thúc ca trực
            DateTime ketThucCa;
            switch (banMoi.TenCa)
            {
                case TenCaSang:
                    ketThucCa = banMoi.Ngay.Date.AddHours(GioKetThucCaSang);
                    break;
                case TenCaChieu:
                    ketThucCa = banMoi.Ngay.Date.AddHours(GioKetThucCaChieu);
                    break;
                case TenCaDem:
                    ketThucCa = banMoi.Ngay.Date
                        .AddDays(1)
                        .AddHours(GioKetThucCaDem)
                        .AddMinutes(PhutKetThucCaDem);
                    break;
                default:
                    return (false, "Ca trực không hợp lệ.");
            }

            if (DateTime.Now < ketThucCa)
            {
                return (false, "Chưa đến giờ kết thúc ca trực.");
            }

            // 4. Lưu bản chốt ca vào bộ nhớ
            lock (_khoa)
            {
                var khoaCa = (banMoi.Ngay.Date, banMoi.TenCa);
                if (_banDaChot.ContainsKey(khoaCa))
                {
                    return (false, "Ca này đã được chốt.");
                }

                _banDaChot[khoaCa] = SaoChepBanChot(banMoi);
                return (true, "Đã chốt ca và lưu trong bộ nhớ ứng dụng.");
            }
        }

        private static BanChotCa SaoChepBanChot(BanChotCa banGoc)
        {
            return banGoc with
            {
                DanhSachLucChot = banGoc.DanhSachLucChot
                    .Select(DichVuKhachRaVao.SaoChep)
                    .ToList()
                    .AsReadOnly()
            };
        }
    }
}