using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using QuanLyKhachSan.Models;

namespace QuanLyKhachSan.Services
{
    /// <summary>
    /// Ghi và đọc các bản ghi nhật ký hoạt động của hệ thống.
    /// </summary>
    public sealed class DichVuNhatKy
    {
        private const string TenThuMucDuLieu = "DuLieuRieng";
        private const string TenTepNhatKy = "nhat-ky.jsonl";
        private const int SoLuongMoiNhatMacDinh = 5;

        private readonly string _duongDan;
        private readonly ILogger<DichVuNhatKy> _logger;
        private readonly SemaphoreSlim _khoa = new(1, 1);

        /// <summary>
        /// Khởi tạo dịch vụ nhật ký với đường dẫn lưu trữ trong thư mục ứng dụng.
        /// </summary>
        /// <param name="moiTruong">Thông tin môi trường lưu trữ ứng dụng.</param>
        /// <param name="logger">Bộ ghi log hệ thống.</param>
        public DichVuNhatKy(IHostEnvironment moiTruong, ILogger<DichVuNhatKy> logger)
        {
            string thuMuc = Path.Combine(moiTruong.ContentRootPath, TenThuMucDuLieu);
            _logger = logger;
            _duongDan = Path.Combine(thuMuc, TenTepNhatKy);
        }

        /// <summary>
        /// Ghi một hoạt động mới vào tệp nhật ký.
        /// </summary>
        /// <param name="tieuDe">Tiêu đề sự kiện.</param>
        /// <param name="idKhach">Mã hồ sơ khách liên quan (nếu có).</param>
        /// <param name="moTa">Nội dung chi tiết của hoạt động.</param>
        /// <param name="taiKhoan">Tên tài khoản thực hiện.</param>
        /// <param name="isLuotRa">Đánh dấu sự kiện là lượt khách ra cổng.</param>
        public async Task GhiAsync(
            string tieuDe,
            int? idKhach,
            string moTa,
            string taiKhoan,
            bool isLuotRa = false)
        {
            var banGhi = new NhatKyHoatDong
            {
                TieuDe = tieuDe,
                IdKhachRaVao = idKhach,
                MoTa = moTa,
                TaiKhoan = taiKhoan,
                IsLuotRa = isLuotRa
            };

            string dongJson = JsonSerializer.Serialize(banGhi) + Environment.NewLine;

            await _khoa.WaitAsync();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_duongDan)!);
                await File.AppendAllTextAsync(_duongDan, dongJson, Encoding.UTF8);
            }
            finally
            {
                _khoa.Release();
            }
        }

        /// <summary>
        /// Ghi hoạt động xác thực và ghi log cảnh báo nếu gặp lỗi truy cập tệp.
        /// </summary>
        /// <param name="tieuDe">Tiêu đề hoạt động xác thực.</param>
        /// <param name="moTa">Mô tả chi tiết.</param>
        /// <param name="taiKhoan">Tài khoản thực hiện.</param>
        public async Task ThuGhiXacThucAsync(string tieuDe, string moTa, string taiKhoan)
        {
            try
            {
                await GhiAsync(tieuDe, null, moTa, taiKhoan);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Không thể ghi nhật ký xác thực {TieuDe}.", tieuDe);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Không đủ quyền ghi nhật ký xác thực {TieuDe}.", tieuDe);
            }
        }

        /// <summary>
        /// Đọc toàn bộ nhật ký và sắp xếp từ mới nhất đến cũ nhất.
        /// </summary>
        /// <returns>Danh sách các bản ghi nhật ký hoạt động.</returns>
        public async Task<List<NhatKyHoatDong>> LayTatCaAsync()
        {
            await _khoa.WaitAsync();
            try
            {
                if (!File.Exists(_duongDan))
                {
                    return new List<NhatKyHoatDong>();
                }

                var danhSachBanGhi = new List<NhatKyHoatDong>();
                int soDongLoi = 0;
                string[] danhSachDong = await File.ReadAllLinesAsync(_duongDan);

                foreach (string dong in danhSachDong)
                {
                    if (string.IsNullOrWhiteSpace(dong))
                    {
                        continue;
                    }

                    try
                    {
                        NhatKyHoatDong? banGhi = JsonSerializer.Deserialize<NhatKyHoatDong>(dong);
                        if (banGhi != null)
                        {
                            danhSachBanGhi.Add(banGhi);
                        }
                    }
                    catch (JsonException)
                    {
                        soDongLoi++;
                    }
                }

                if (soDongLoi > 0)
                {
                    _logger.LogWarning("Bỏ qua {SoDongLoi} dòng nhật ký sai định dạng.", soDongLoi);
                }

                return danhSachBanGhi
                    .OrderByDescending(banGhi => banGhi.ThoiGian)
                    .ToList();
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Không thể đọc tệp nhật ký.");
                return new List<NhatKyHoatDong>();
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Không đủ quyền đọc tệp nhật ký.");
                return new List<NhatKyHoatDong>();
            }
            finally
            {
                _khoa.Release();
            }
        }

        /// <summary>
        /// Đọc một số lượng giới hạn các bản ghi nhật ký mới nhất.
        /// </summary>
        /// <param name="soLuong">Số lượng bản ghi tối đa cần lấy.</param>
        /// <returns>Danh sách các bản ghi nhật ký mới nhất.</returns>
        public async Task<List<NhatKyHoatDong>> LayMoiNhatAsync(int soLuong = SoLuongMoiNhatMacDinh)
        {
            List<NhatKyHoatDong> danhSach = await LayTatCaAsync();
            return danhSach.Take(soLuong).ToList();
        }
    }
}