using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using QuanLyKhachSan.Models;

namespace QuanLyKhachSan.Services
{
    /// <summary>
    /// Quản lý hồ sơ khách và xác nhận các lượt qua cổng.
    /// </summary>
    public sealed class DichVuKhachRaVao
    {
        private const int SoLuotKhachMau = 100;
        private const int SoNguoiDiCungToiDa = 100;
        private const int MocIdKhachMau = 100;
        private const int HatGiongDuLieuMau = 20261105;
        private const int SoPhutSaiSoChoPhep = 5;
        private const int SoKhachQuaGioToiThieu = 2;
        private const int SoNgayLichSuMau = 15;
        private const int SoLichHenMau = 4;

        private readonly object _khoaDuLieu = new();
        private readonly IAuthorizationService _dichVuPhanQuyen;
        private List<KhachRaVao> _danhSachKhach = new();

        /// <summary>
        /// Danh sách bản sao hồ sơ khách hiện có.
        /// </summary>
        public List<KhachRaVao> DanhSachKhach
        {
            get
            {
                lock (_khoaDuLieu)
                {
                    // Trả về bản sao để tránh việc giao diện trực tiếp sửa dữ liệu gốc
                    return _danhSachKhach.Select(SaoChep).ToList();
                }
            }
        }

        /// <summary>
        /// Khởi tạo dịch vụ quản lý khách ra vào và tạo dữ liệu mẫu ban đầu.
        /// </summary>
        /// <param name="dichVuPhanQuyen">Dịch vụ phân quyền người dùng.</param>
        public DichVuKhachRaVao(IAuthorizationService dichVuPhanQuyen)
        {
            _dichVuPhanQuyen = dichVuPhanQuyen;
            TaoDuLieuMau();
        }

        /// <summary>
        /// Kiểm tra quyền trước khi đăng ký mới hoặc cập nhật hồ sơ khách.
        /// </summary>
        /// <param name="banNhap">Dữ liệu hồ sơ khách cần lưu.</param>
        /// <param name="isDangChinhSua">Cờ đánh dấu thao tác chỉnh sửa hồ sơ cũ.</param>
        /// <param name="nguoiThaoTac">Thông tin người thực hiện.</param>
        /// <returns>Kết quả lưu, thông báo và mã định danh hồ sơ khách.</returns>
        public async Task<(bool ThanhCong, string ThongBao, int IdKhach)> LuuHoSoAsync(
            KhachRaVao banNhap,
            bool isDangChinhSua,
            ClaimsPrincipal nguoiThaoTac)
        {
            if (nguoiThaoTac?.Identity?.IsAuthenticated != true)
            {
                return (false, "Bạn chưa đăng nhập.", 0);
            }

            string tenQuyen = isDangChinhSua ? "SuaThongTinTiepDon" : "CheckInKhach";
            AuthorizationResult ketQuaPhanQuyen = await _dichVuPhanQuyen.AuthorizeAsync(
                nguoiThaoTac,
                tenQuyen);

            if (!ketQuaPhanQuyen.Succeeded)
            {
                return (false, "Bạn không có quyền thực hiện thao tác này.", 0);
            }

            return LuuHoSoNoiBo(banNhap, isDangChinhSua, idLichHen: null);
        }

        /// <summary>
        /// Kiểm tra quyền và cập nhật lượt khách đã rời cổng.
        /// </summary>
        /// <param name="idKhach">Mã lượt khách cần xác nhận ra cổng.</param>
        /// <param name="gioRaThucTe">Thời điểm khách rời cổng.</param>
        /// <param name="hasNhanLaiThe">Trạng thái đã thu hồi lại thẻ khách.</param>
        /// <param name="nguoiThaoTac">Thông tin người thực hiện.</param>
        /// <returns>Kết quả xử lý, thông báo và mã hiển thị của lượt khách.</returns>
        public async Task<(bool ThanhCong, string ThongBao, string MaLuot)> XacNhanRaCongAsync(
            int idKhach,
            DateTime gioRaThucTe,
            bool hasNhanLaiThe,
            ClaimsPrincipal nguoiThaoTac)
        {
            AuthorizationResult ketQuaQuyen = await _dichVuPhanQuyen.AuthorizeAsync(
                nguoiThaoTac,
                "CheckOutThuong");

            if (nguoiThaoTac?.Identity?.IsAuthenticated != true || !ketQuaQuyen.Succeeded)
            {
                return (false, "Bạn không có quyền thực hiện thủ tục ra cổng.", string.Empty);
            }

            lock (KhoLichHen.Khoa)
            {
                lock (_khoaDuLieu)
                {
                    int viTri = _danhSachKhach.FindIndex(khach => khach.IdKhachRaVao == idKhach);
                    if (viTri < 0)
                    {
                        return (false, "Không tìm thấy lượt khách.", string.Empty);
                    }

                    KhachRaVao khachHienTai = _danhSachKhach[viTri];
                    if (khachHienTai.GioRa.HasValue)
                    {
                        return (
                            false,
                            $"Lượt {khachHienTai.MaLuotHienThi} đã ra cổng, không thể ghi nhận lần hai.",
                            khachHienTai.MaLuotHienThi);
                    }

                    if (!khachHienTai.GioVao.HasValue ||
                        gioRaThucTe.AddMinutes(1) <= khachHienTai.GioVao.Value)
                    {
                        return (
                            false,
                            "Giờ ra không được trước giờ vào.",
                            khachHienTai.MaLuotHienThi);
                    }

                    // Ô nhập thời gian cắt phần giây nên cần chuẩn hóa nếu trùng phút với giờ vào
                    if (gioRaThucTe < khachHienTai.GioVao.Value)
                    {
                        gioRaThucTe = khachHienTai.GioVao.Value;
                    }

                    if (gioRaThucTe > DateTime.Now.AddMinutes(SoPhutSaiSoChoPhep))
                    {
                        return (
                            false,
                            "Giờ ra không được nằm trong tương lai.",
                            khachHienTai.MaLuotHienThi);
                    }

                    if (!string.IsNullOrWhiteSpace(khachHienTai.MaTheKhach) && !hasNhanLaiThe)
                    {
                        return (
                            false,
                            "Phải xác nhận đã nhận lại thẻ trước khi cho khách ra cổng.",
                            khachHienTai.MaLuotHienThi);
                    }

                    KhachRaVao banCapNhat = SaoChep(khachHienTai);
                    banCapNhat.GioRa = gioRaThucTe;
                    banCapNhat.TrangThai = "Đã ra về";
                    banCapNhat.HasTraThe = !string.IsNullOrWhiteSpace(banCapNhat.MaTheKhach);

                    var danhSachMoi = _danhSachKhach.ToList();
                    danhSachMoi[viTri] = banCapNhat;
                    _danhSachKhach = danhSachMoi;

                    if (banCapNhat.IdLichHen is int idLichHen)
                    {
                        KhoLichHen.LichHen? lichHen = KhoLichHen.Kho
                            .FirstOrDefault(lich => lich.Id == idLichHen);

                        if (lichHen?.TrangThai == "Đã vào cổng")
                        {
                            lichHen.TrangThai = "Hoàn thành";
                        }
                    }

                    return (
                        true,
                        $"Đã xác nhận ra cổng {banCapNhat.MaLuotHienThi} và hoàn tất kiểm soát thẻ.",
                        banCapNhat.MaLuotHienThi);
                }
            }
        }

        /// <summary>
        /// Xác nhận khách vào cổng theo lịch hẹn và cập nhật trạng thái lịch hẹn.
        /// </summary>
        /// <param name="idLichHen">Mã lịch hẹn cần xác nhận.</param>
        /// <param name="maTheKhach">Mã thẻ cấp phát cho khách.</param>
        /// <param name="nguoiThaoTac">Thông tin người thực hiện.</param>
        /// <returns>Kết quả xử lý, thông báo và mã hồ sơ khách mới tạo.</returns>
        public async Task<(bool ThanhCong, string ThongBao, int IdKhach)> XacNhanVaoCongTuLichHenAsync(
            int idLichHen,
            string maTheKhach,
            ClaimsPrincipal nguoiThaoTac)
        {
            AuthorizationResult ketQuaQuyen = await _dichVuPhanQuyen.AuthorizeAsync(
                nguoiThaoTac,
                "XacNhanVaoBangQR");

            if (!ketQuaQuyen.Succeeded)
            {
                return (false, "Bạn không có quyền xác nhận khách vào từ lịch hẹn.", 0);
            }

            if (string.IsNullOrWhiteSpace(maTheKhach))
            {
                return (false, "Cần nhập mã thẻ khách.", 0);
            }

            lock (KhoLichHen.Khoa)
            {
                KhoLichHen.LichHen? lichHen = KhoLichHen.Kho
                    .FirstOrDefault(lich => lich.Id == idLichHen);

                if (lichHen == null || lichHen.TrangThai != "Đã duyệt")
                {
                    return (false, "Lịch hẹn cần được phê duyệt và chưa được sử dụng.", 0);
                }

                DateTime thoiDiemHienTai = DateTime.Now;
                if (thoiDiemHienTai >= lichHen.KetThuc)
                {
                    return (
                        false,
                        $"Lịch đã kết thúc lúc {lichHen.KetThuc:HH:mm dd/MM/yyyy}.",
                        0);
                }

                var hoSoTuLichHen = new KhachRaVao
                {
                    HoTen = lichHen.HoTen,
                    SoCCCD = lichHen.CCCD,
                    SoDienThoai = lichHen.SoDienThoai,
                    PhanLoaiKhach = "Khách có lịch hẹn",
                    DonViKhach = lichHen.DonViKhach,
                    NguoiTiepDon = lichHen.NguoiTiepDon,
                    DonViTiepDon = lichHen.PhongBan,
                    MucDich = lichHen.MucDich,
                    SoNguoiDiCung = lichHen.SoNguoiDiCung,
                    BienSoXe = lichHen.BienSoXe,
                    GioVao = thoiDiemHienTai,
                    GioDuKienRa = lichHen.KetThuc,
                    MaTheKhach = maTheKhach
                };

                var ketQuaLuu = LuuHoSoNoiBo(
                    hoSoTuLichHen,
                    isDangChinhSua: false,
                    idLichHen: lichHen.Id);

                if (ketQuaLuu.ThanhCong)
                {
                    lichHen.TrangThai = "Đã vào cổng";
                }

                return ketQuaLuu;
            }
        }

        internal static KhachRaVao SaoChep(KhachRaVao hoSoGoc)
        {
            return new KhachRaVao
            {
                IdKhachRaVao = hoSoGoc.IdKhachRaVao,
                IdLichHen = hoSoGoc.IdLichHen,
                HoTen = hoSoGoc.HoTen,
                SoCCCD = hoSoGoc.SoCCCD,
                SoDienThoai = hoSoGoc.SoDienThoai,
                PhanLoaiKhach = hoSoGoc.PhanLoaiKhach,
                DonViKhach = hoSoGoc.DonViKhach,
                NguoiTiepDon = hoSoGoc.NguoiTiepDon,
                DonViTiepDon = hoSoGoc.DonViTiepDon,
                MucDich = hoSoGoc.MucDich,
                SoNguoiDiCung = hoSoGoc.SoNguoiDiCung,
                GioVao = hoSoGoc.GioVao,
                GioDuKienRa = hoSoGoc.GioDuKienRa,
                GioRa = hoSoGoc.GioRa,
                MaTheKhach = hoSoGoc.MaTheKhach,
                HasTraThe = hoSoGoc.HasTraThe,
                BienSoXe = hoSoGoc.BienSoXe,
                TaiSanMangTheo = hoSoGoc.TaiSanMangTheo,
                TrangThai = hoSoGoc.TrangThai,
                GhiChu = hoSoGoc.GhiChu
            };
        }

        private (bool ThanhCong, string ThongBao, int IdKhach) LuuHoSoNoiBo(
            KhachRaVao banNhap,
            bool isDangChinhSua,
            int? idLichHen)
        {
            lock (_khoaDuLieu)
            {
                if (banNhap == null)
                {
                    return (false, "Hồ sơ gửi lên không hợp lệ.", 0);
                }

                // 1. Chuẩn hóa dữ liệu đầu vào
                KhachRaVao khach = SaoChep(banNhap);
                khach.IdLichHen = idLichHen;

                if (!isDangChinhSua &&
                    khach.IdLichHen.HasValue &&
                    _danhSachKhach.Any(item => item.IdLichHen == khach.IdLichHen))
                {
                    return (false, "Lịch hẹn này đã được ghi nhận vào cổng trước đó.", 0);
                }

                ChuanHoaChuoiHoSo(khach);

                // 2. Kiểm tra điều kiện chỉnh sửa hoặc thêm mới
                if (isDangChinhSua)
                {
                    KhachRaVao? banCu = _danhSachKhach
                        .FirstOrDefault(item => item.IdKhachRaVao == khach.IdKhachRaVao);

                    if (banCu == null)
                    {
                        return (false, "Không tìm thấy hồ sơ để cập nhật.", 0);
                    }

                    khach.IdLichHen = banCu.IdLichHen;
                    if (khach.GioRa != banCu.GioRa || khach.HasTraThe != banCu.HasTraThe)
                    {
                        return (
                            false,
                            "Giờ ra và trả thẻ chỉ thay đổi qua thao tác Xác nhận ra cổng.",
                            0);
                    }
                }
                else if (khach.GioRa.HasValue || khach.HasTraThe == true)
                {
                    return (
                        false,
                        "Đăng ký vào cổng không được khai báo khách đã ra hoặc đã trả thẻ.",
                        0);
                }

                // 3. Kiểm tra tính hợp lệ của thông tin và thời gian
                string? loiHopLe = KiemTraThongTinVaThoiGian(khach);
                if (loiHopLe != null)
                {
                    return (false, loiHopLe, 0);
                }

                int viTriCu = -1;
                if (isDangChinhSua)
                {
                    viTriCu = _danhSachKhach
                        .FindIndex(item => item.IdKhachRaVao == khach.IdKhachRaVao);

                    if (viTriCu < 0)
                    {
                        return (
                            false,
                            "Không tìm thấy hồ sơ để cập nhật; hãy tải lại danh sách.",
                            0);
                    }
                }

                // 4. Kiểm tra trùng thẻ khách đang sử dụng
                if (KiemTraTrungTheDangSuDung(khach, isDangChinhSua))
                {
                    return (
                        false,
                        $"Thẻ {khach.MaTheKhach} đang được một khách khác sử dụng. Hãy chọn thẻ còn trống.",
                        0);
                }

                // 5. Cập nhật danh sách trong bộ nhớ
                khach.TrangThai = khach.GioRa.HasValue ? "Đã ra về" : "Đang ở trong";
                if (!isDangChinhSua)
                {
                    khach.HasTraThe = false;
                    int idLonNhat = _danhSachKhach
                        .Select(item => item.IdKhachRaVao)
                        .DefaultIfEmpty(0)
                        .Max();

                    khach.IdKhachRaVao = checked(idLonNhat + 1);
                }

                var danhSachCapNhat = _danhSachKhach.ToList();
                if (isDangChinhSua)
                {
                    danhSachCapNhat[viTriCu] = khach;
                }
                else
                {
                    danhSachCapNhat.Insert(0, khach);
                }

                _danhSachKhach = danhSachCapNhat;
                string thongBao = isDangChinhSua
                    ? "Đã cập nhật hồ sơ (tạm thời)."
                    : "Đã đăng ký khách (tạm thời).";

                return (true, thongBao, khach.IdKhachRaVao);
            }
        }

        private static void ChuanHoaChuoiHoSo(KhachRaVao khach)
        {
            khach.HoTen = khach.HoTen?.Trim();
            khach.SoCCCD = khach.SoCCCD?.Trim();
            khach.PhanLoaiKhach = khach.PhanLoaiKhach?.Trim();
            khach.NguoiTiepDon = khach.NguoiTiepDon?.Trim();
            khach.DonViTiepDon = khach.DonViTiepDon?.Trim();
            khach.MaTheKhach = khach.MaTheKhach?.Trim().ToUpperInvariant();
        }

        private static string? KiemTraThongTinVaThoiGian(KhachRaVao khach)
        {
            bool isThieuDinhDanh = string.IsNullOrWhiteSpace(khach.SoCCCD) &&
                (!khach.IdLichHen.HasValue || string.IsNullOrWhiteSpace(khach.SoDienThoai));

            if (string.IsNullOrWhiteSpace(khach.HoTen) ||
                isThieuDinhDanh ||
                string.IsNullOrWhiteSpace(khach.PhanLoaiKhach) ||
                string.IsNullOrWhiteSpace(khach.NguoiTiepDon) ||
                string.IsNullOrWhiteSpace(khach.DonViTiepDon))
            {
                return "Hãy nhập đủ họ tên, định danh, phân loại và thông tin tiếp đón.";
            }

            if (!khach.GioVao.HasValue)
            {
                return "Cần nhập thời gian vào cổng.";
            }

            DateTime gioiHanTuongLai = DateTime.Now.AddMinutes(SoPhutSaiSoChoPhep);
            if (khach.GioVao.Value > gioiHanTuongLai)
            {
                return "Giờ vào cổng không được nằm trong tương lai.";
            }

            if (khach.GioDuKienRa.HasValue && khach.GioDuKienRa.Value <= khach.GioVao.Value)
            {
                return "Giờ dự kiến ra phải sau giờ vào.";
            }

            if (khach.GioRa.HasValue && khach.GioRa.Value < khach.GioVao.Value)
            {
                return "Giờ ra thực tế không được trước giờ vào.";
            }

            if (khach.GioRa.HasValue && khach.GioRa.Value > gioiHanTuongLai)
            {
                return "Giờ ra thực tế không được nằm trong tương lai.";
            }

            int soNguoiDiCung = khach.SoNguoiDiCung ?? 0;
            if (soNguoiDiCung < 0 || soNguoiDiCung > SoNguoiDiCungToiDa)
            {
                return "Số người đi cùng phải từ 0 đến 100.";
            }

            return null;
        }

        private bool KiemTraTrungTheDangSuDung(KhachRaVao khach, bool isDangChinhSua)
        {
            if (khach.GioRa.HasValue || string.IsNullOrWhiteSpace(khach.MaTheKhach))
            {
                return false;
            }

            return _danhSachKhach.Any(item =>
                (!isDangChinhSua || item.IdKhachRaVao != khach.IdKhachRaVao) &&
                !item.GioRa.HasValue &&
                !string.IsNullOrWhiteSpace(item.MaTheKhach) &&
                string.Equals(
                    item.MaTheKhach.Trim(),
                    khach.MaTheKhach,
                    StringComparison.OrdinalIgnoreCase));
        }

        private void TaoDuLieuMau()
        {
            var danhSachPhanLoai = new[]
            {
                "Khách công tác",
                "Thân nhân học viên",
                "Nhà thầu / Bảo trì"
            };

            var danhSachHo = new[]
            {
                "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Phan", "Vũ", "Đặng",
                "Bùi", "Đỗ", "Đào", "Ngô", "Dương", "Đinh", "Mai", "Lương"
            };

            var danhSachDemNam = new[]
            {
                "Văn", "Minh", "Quốc", "Đức", "Anh", "Hữu", "Trọng", "Xuân", "Gia"
            };

            var danhSachDemNu = new[]
            {
                "Thị", "Ngọc", "Thu", "Thanh", "Phương", "Khánh", "Mai", "Bích", "Thùy"
            };

            var danhSachTenNam = new[]
            {
                "Nam", "Tuấn", "Hùng", "Bảo", "Long", "Dũng", "Kiên",
                "Cường", "Nghĩa", "Hải", "Phong", "Quân", "Sơn", "Thành"
            };

            var danhSachTenNu = new[]
            {
                "Lan", "Hà", "Linh", "Hương", "Trang", "Mai", "Thảo",
                "Nhung", "Ngân", "Yến", "Phương", "Anh", "Quỳnh", "Vy"
            };

            var dauSoDienThoai = new[]
            {
                "032", "033", "034", "035", "036", "037", "038", "039", "070",
                "076", "077", "078", "079", "081", "082", "083", "084", "085",
                "086", "090", "091", "093", "094", "096", "097", "098"
            };

            var danhSachBienSoDau = new[]
            {
                "29A", "30A", "30F", "31A", "18A", "36A", "15A", "99A"
            };

            var tienToThe = new[] { "CT", "TN", "KT" };

            var tinhHuongCongTac = new (string DonViKhach, string DonViTiepDon, string NguoiTiepDon, string MucDich)[]
            {
                ("Cục An ninh mạng (A05)", "Khoa An ninh thông tin", "Thượng úy Lê Minh Sơn", "Trao đổi chuyên môn về an ninh mạng"),
                ("Công an TP. Hà Nội", "Phòng Tham mưu", "Thượng tá Nguyễn Văn Hải", "Liên hệ công tác chuyên môn"),
                ("Công an TP. Hồ Chí Minh", "Khoa An ninh điều tra", "Thiếu tá Nguyễn Thu Hà", "Trao đổi nghiệp vụ điều tra"),
                ("Công an tỉnh Nam Định", "Phòng Chính trị", "Trung tá Phạm Quốc Bảo", "Trao đổi công tác đào tạo"),
                ("Công an phường Hoàn Kiếm", "Phòng Tham mưu", "Thượng tá Nguyễn Văn Hải", "Bàn giao hồ sơ, tài liệu"),
                ("Học viện Kỹ thuật Mật mã", "Khoa An ninh thông tin", "Thượng úy Lê Minh Sơn", "Họp trao đổi chuyên môn"),
                ("Học viện Kỹ thuật Mật mã", "Khoa Khoa học an ninh", "Trung tá Lê Quốc Dũng", "Họp nghiệm thu đề tài"),
                ("Tập đoàn Viettel", "Khoa An ninh thông tin", "Thượng úy Lê Minh Sơn", "Trao đổi hợp tác nghiên cứu"),
                ("Trường Đại học Phòng cháy chữa cháy", "Phòng Chính trị", "Trung tá Phạm Quốc Bảo", "Liên hệ công tác đào tạo"),
                ("Đại học Quốc gia Hà Nội", "Khoa Quốc tế", "Thiếu tá Vũ Ngọc Linh", "Trao đổi chương trình hợp tác học thuật"),
                ("Công an TP. Hà Nội", "Khoa An ninh điều tra", "Thiếu tá Nguyễn Thu Hà", "Họp chuyên đề nghiệp vụ"),
                ("Cục An ninh mạng (A05)", "Phòng Tham mưu", "Thượng tá Nguyễn Văn Hải", "Bàn giao hồ sơ chuyên môn")
            };

            var khoaHocVien = new[] { "D55", "D56", "D57", "D58" };
            var tiepDonThanNhan = new[]
            {
                "Đại úy Đỗ Hoàng Long",
                "Thượng úy Vũ Ngọc Hùng",
                "Trung úy Phạm Đức Nam",
                "Đại úy Lê Tiến Quốc",
                "Thiếu tá Nguyễn Nhật Minh"
            };

            var tinhHuongBaoTri = new (string DonViKhach, string MucDich)[]
            {
                ("Công ty Điện lạnh Bách Khoa", "Bảo trì hệ thống điều hòa"),
                ("Công ty Cơ điện Minh Phát", "Kiểm tra và bảo dưỡng máy phát điện"),
                ("Công ty Thang máy Hà Thành", "Kiểm tra an toàn thang máy"),
                ("Công ty Thiết bị Văn phòng An Phát", "Sửa chữa máy in và thiết bị văn phòng"),
                ("Công ty Cấp thoát nước Hà Nội", "Kiểm tra hệ thống cấp thoát nước"),
                ("Trung tâm Dịch vụ Kỹ thuật FPT", "Bảo dưỡng hệ thống máy tính"),
                ("Tổng công ty Điện lực miền Bắc (EVNNPC)", "Bảo dưỡng hệ thống điện"),
                ("Công ty Viễn thông Mobifone", "Bảo trì hệ thống mạng")
            };

            var tiepDonBaoTri = new[]
            {
                "Đại úy Trần Minh Hùng",
                "Thượng úy Lê Quang Minh",
                "Trung tá Võ Quốc Khánh",
                "Thiếu tá Nguyễn Minh Đức",
                "Đại úy Hà Văn Nam"
            };

            var taiSanCongTac = new[]
            {
                "Không", "01 Cặp tài liệu", "01 Laptop", "01 Laptop, 01 Cặp tài liệu", "01 Túi hồ sơ"
            };

            var taiSanThanNhan = new[]
            {
                "Không", "01 Túi đồ cá nhân", "01 Túi quà", "01 Gói đồ dùng sinh hoạt", "01 Túi thực phẩm"
            };

            var taiSanBaoTri = new[]
            {
                "01 Thùng đồ nghề", "01 Bộ dụng cụ sửa chữa", "01 Máy đo điện", "01 Laptop kỹ thuật", "01 Thùng thiết bị"
            };

            var ngauNhien = new Random(Random.Shared.Next() ^ HatGiongDuLieuMau);
            DateTime thoiDiemHienTai = DateTime.Now;
            var soCCCDDaDung = new HashSet<string>();
            var soDienThoaiDaDung = new HashSet<string>();
            var hoTenDaDung = new HashSet<string>();

            int soKhachDangTrong = thoiDiemHienTai.Hour >= 9 && thoiDiemHienTai.Hour < 17
                ? 22
                : thoiDiemHienTai.Hour >= 7 && thoiDiemHienTai.Hour < 21 ? 10 : 4;

            soKhachDangTrong = Math.Min(soKhachDangTrong, SoLuotKhachMau);
            bool[] trangThaiMau = Enumerable.Range(0, SoLuotKhachMau)
                .Select(viTri => viTri < soKhachDangTrong)
                .OrderBy(_ => ngauNhien.Next())
                .ToArray();

            var duLieuMau = new List<KhachRaVao>(SoLuotKhachMau);
            int soKhachQuaGioDaTao = 0;

            for (int soThuTu = 1; soThuTu <= SoLuotKhachMau; soThuTu++)
            {
                bool isDangTrong = trangThaiMau[soThuTu - 1];
                int tyLePhanLoai = ngauNhien.Next(100);
                int chiSoLoai = tyLePhanLoai < 50 ? 0 : tyLePhanLoai < 80 ? 1 : 2;

                if (isDangTrong && (thoiDiemHienTai.Hour >= 21 || thoiDiemHienTai.Hour < 6))
                {
                    chiSoLoai = ngauNhien.Next(100) < 100 ? 2 : 0;
                }

                string donViKhach;
                string donViTiepDon;
                string nguoiTiepDon;
                string mucDich;
                string taiSanMangTheo;
                int soNguoiDiCung;

                if (chiSoLoai == 0)
                {
                    var tinhHuong = tinhHuongCongTac[ngauNhien.Next(tinhHuongCongTac.Length)];
                    donViKhach = tinhHuong.DonViKhach;
                    donViTiepDon = tinhHuong.DonViTiepDon;
                    nguoiTiepDon = tinhHuong.NguoiTiepDon;
                    mucDich = tinhHuong.MucDich;
                    taiSanMangTheo = taiSanCongTac[ngauNhien.Next(taiSanCongTac.Length)];
                    soNguoiDiCung = ngauNhien.Next(100) < 100 ? 0 : ngauNhien.Next(1, 3);
                }
                else if (chiSoLoai == 1)
                {
                    string tenKhoa = khoaHocVien[ngauNhien.Next(khoaHocVien.Length)];
                    donViKhach = $"Thân nhân học viên Khóa {tenKhoa}";
                    donViTiepDon = "Phòng Quản lý học viên";
                    nguoiTiepDon = tiepDonThanNhan[ngauNhien.Next(tiepDonThanNhan.Length)];
                    mucDich = "Thăm thân nhân học viên";
                    taiSanMangTheo = taiSanThanNhan[ngauNhien.Next(taiSanThanNhan.Length)];
                    soNguoiDiCung = ngauNhien.Next(100) < 45 ? 0 : ngauNhien.Next(1, 4);
                }
                else
                {
                    var tinhHuong = tinhHuongBaoTri[ngauNhien.Next(tinhHuongBaoTri.Length)];
                    donViKhach = tinhHuong.DonViKhach;
                    donViTiepDon = "Phòng Hậu cần - Kỹ thuật";
                    nguoiTiepDon = tiepDonBaoTri[ngauNhien.Next(tiepDonBaoTri.Length)];
                    mucDich = tinhHuong.MucDich;
                    taiSanMangTheo = taiSanBaoTri[ngauNhien.Next(taiSanBaoTri.Length)];
                    soNguoiDiCung = ngauNhien.Next(100) < 30 ? 0 : ngauNhien.Next(1, 3);
                }

                bool isGioiTinhNam = ngauNhien.Next(2) == 0;
                string hoTen;
                do
                {
                    string ho = danhSachHo[ngauNhien.Next(danhSachHo.Length)];
                    string tenDemVaTen = isGioiTinhNam
                        ? $"{danhSachDemNam[ngauNhien.Next(danhSachDemNam.Length)]} {danhSachTenNam[ngauNhien.Next(danhSachTenNam.Length)]}"
                        : $"{danhSachDemNu[ngauNhien.Next(danhSachDemNu.Length)]} {danhSachTenNu[ngauNhien.Next(danhSachTenNu.Length)]}";

                    hoTen = $"{ho} {tenDemVaTen}";
                }
                while (!hoTenDaDung.Add(hoTen));

                // Dùng đầu số 999 để phân biệt dữ liệu mô phỏng với CCCD thật
                string soCCCD;
                do
                {
                    soCCCD = $"999{ngauNhien.NextInt64(0, 1_000_000_000):D9}";
                }
                while (!soCCCDDaDung.Add(soCCCD));

                string soDienThoai;
                do
                {
                    string dauSo = dauSoDienThoai[ngauNhien.Next(dauSoDienThoai.Length)];
                    soDienThoai = $"{dauSo}{ngauNhien.Next(0, 10_000_000):D7}";
                }
                while (!soDienThoaiDaDung.Add(soDienThoai));

                (DateTime gioVao, DateTime gioDuKienRa, DateTime? gioRa) = TinhThoiGianMau(
                    ngauNhien,
                    thoiDiemHienTai,
                    chiSoLoai,
                    isDangTrong,
                    ref soKhachQuaGioDaTao);

                int tyLeCoXe = chiSoLoai == 0 ? 60 : chiSoLoai == 1 ? 40 : 85;
                string bienSoXe = ngauNhien.Next(100) < tyLeCoXe
                    ? $"{danhSachBienSoDau[ngauNhien.Next(danhSachBienSoDau.Length)]}-{ngauNhien.Next(100, 1000)}.{ngauNhien.Next(10, 100)}"
                    : string.Empty;

                duLieuMau.Add(new KhachRaVao
                {
                    IdKhachRaVao = MocIdKhachMau + soThuTu,
                    HoTen = hoTen,
                    SoCCCD = soCCCD,
                    SoDienThoai = soDienThoai,
                    PhanLoaiKhach = danhSachPhanLoai[chiSoLoai],
                    DonViKhach = donViKhach,
                    NguoiTiepDon = nguoiTiepDon,
                    DonViTiepDon = donViTiepDon,
                    MucDich = mucDich,
                    SoNguoiDiCung = soNguoiDiCung,
                    GioVao = gioVao,
                    GioDuKienRa = gioDuKienRa,
                    GioRa = gioRa,
                    MaTheKhach = $"{tienToThe[chiSoLoai]}-{soThuTu:D3}",
                    HasTraThe = !isDangTrong,
                    TrangThai = isDangTrong ? "Đang ở trong" : "Đã ra về",
                    BienSoXe = bienSoXe,
                    TaiSanMangTheo = taiSanMangTheo
                });
            }

            _danhSachKhach.AddRange(duLieuMau);
            TaoLichHenMau(thoiDiemHienTai);
        }

        private static (DateTime GioVao, DateTime GioDuKienRa, DateTime? GioRa) TinhThoiGianMau(
            Random ngauNhien,
            DateTime thoiDiemHienTai,
            int chiSoLoai,
            bool isDangTrong,
            ref int soKhachQuaGioDaTao)
        {
            int phutDuKien = chiSoLoai switch
            {
                0 => ngauNhien.Next(60, 241),
                1 => ngauNhien.Next(30, 121),
                _ => ngauNhien.Next(60, 301)
            };

            if (isDangTrong)
            {
                bool isQuaGio = soKhachQuaGioDaTao < SoKhachQuaGioToiThieu ||
                    ngauNhien.Next(100) < 12;

                if (isQuaGio)
                {
                    soKhachQuaGioDaTao++;
                    int phutDaVao = ngauNhien.Next(100, 241);
                    return (
                        thoiDiemHienTai.AddMinutes(-phutDaVao),
                        thoiDiemHienTai.AddMinutes(-ngauNhien.Next(10, 76)),
                        null);
                }

                return (
                    thoiDiemHienTai.AddMinutes(-ngauNhien.Next(10, 121)),
                    thoiDiemHienTai.AddMinutes(ngauNhien.Next(20, 181)),
                    null);
            }

            DateTime ngayVao = thoiDiemHienTai.Date.AddDays(-ngauNhien.Next(0, SoNgayLichSuMau));
            if (chiSoLoai != 1 && ngayVao.DayOfWeek == DayOfWeek.Saturday)
            {
                ngayVao = ngayVao.AddDays(-1);
            }
            else if (chiSoLoai != 1 && ngayVao.DayOfWeek == DayOfWeek.Sunday)
            {
                ngayVao = ngayVao.AddDays(-2);
            }

            int gioBatDau = chiSoLoai == 1 ? 8 : 7;
            int gioKetThuc = chiSoLoai == 2 ? 17 : 16;
            DateTime gioVao = ngayVao
                .AddHours(ngauNhien.Next(gioBatDau, gioKetThuc))
                .AddMinutes(ngauNhien.Next(0, 12) * 5);

            DateTime gioDuKienRa = gioVao.AddMinutes(phutDuKien);
            DateTime gioRa = gioVao.AddMinutes(
                Math.Max(15, phutDuKien + ngauNhien.Next(-30, 61)));

            if (gioRa > thoiDiemHienTai)
            {
                gioVao = gioVao.AddDays(-1);
                gioDuKienRa = gioDuKienRa.AddDays(-1);
                gioRa = gioRa.AddDays(-1);
            }

            return (gioVao, gioDuKienRa, gioRa);
        }

        private void TaoLichHenMau(DateTime thoiDiemKhoiTao)
        {
            List<KhachRaVao> danhSachKhachMau = _danhSachKhach
                .Where(khach => khach.GioRa.HasValue)
                .DistinctBy(khach => khach.SoCCCD)
                .Take(SoLichHenMau)
                .ToList();

            var danhSachKhungHen = new[]
            {
                (BatDau: thoiDiemKhoiTao, KetThuc: thoiDiemKhoiTao.AddHours(2), TrangThai: "Đã duyệt"),
                (BatDau: thoiDiemKhoiTao.AddMinutes(15), KetThuc: thoiDiemKhoiTao.AddHours(3), TrangThai: "Chờ duyệt"),
                (BatDau: thoiDiemKhoiTao.Date.AddDays(1).AddHours(9), KetThuc: thoiDiemKhoiTao.Date.AddDays(1).AddHours(10), TrangThai: "Chờ duyệt"),
                (BatDau: thoiDiemKhoiTao.Date.AddDays(2).AddHours(14), KetThuc: thoiDiemKhoiTao.Date.AddDays(2).AddHours(15), TrangThai: "Đã duyệt")
            };

            lock (KhoLichHen.Khoa)
            {
                for (int viTri = 0; viTri < danhSachKhachMau.Count; viTri++)
                {
                    KhachRaVao khach = danhSachKhachMau[viTri];
                    var khungHen = danhSachKhungHen[viTri];

                    KhoLichHen.Kho.Add(new KhoLichHen.LichHen
                    {
                        Id = KhoLichHen.IdTiepTheo++,
                        HoTen = khach.HoTen ?? string.Empty,
                        CCCD = khach.SoCCCD ?? string.Empty,
                        SoDienThoai = khach.SoDienThoai ?? string.Empty,
                        DonViKhach = khach.DonViKhach ?? string.Empty,
                        SoNguoiDiCung = khach.SoNguoiDiCung ?? 0,
                        BienSoXe = khach.BienSoXe ?? string.Empty,
                        MaCanBo = $"CB-MAU-{viTri + 1:D2}",
                        NguoiTiepDon = khach.NguoiTiepDon ?? string.Empty,
                        PhongBan = khach.DonViTiepDon ?? string.Empty,
                        PhongHop = $"P{101 + viTri}",
                        MucDich = khach.MucDich ?? string.Empty,
                        BatDau = khungHen.BatDau,
                        KetThuc = khungHen.KetThuc,
                        TrangThai = khungHen.TrangThai
                    });
                }
            }
        }
    }
}