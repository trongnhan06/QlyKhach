using System;
using System.Text.Json.Serialization;

namespace QuanLyKhachSan.Models
{
    /// <summary>
    /// Một bản ghi nhật ký hoạt động của hệ thống.
    /// </summary>
    public class NhatKyHoatDong
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public DateTimeOffset ThoiGian { get; set; } = DateTimeOffset.Now;

        public string TieuDe { get; set; } = string.Empty;

        public string MoTa { get; set; } = string.Empty;

        public string TaiKhoan { get; set; } = string.Empty;

        public int? IdKhachRaVao { get; set; }

        [JsonPropertyName("LaLuotRa")]
        public bool IsLuotRa { get; set; }
    }
}