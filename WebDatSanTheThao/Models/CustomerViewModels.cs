using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace WebDatSanTheThao.Models
{
    // ViewModel cho Hồ Sơ Cá Nhân
    public class HoSoCaNhanViewModel
    {
        public int MaKH { get; set; }
        public string TenDangNhap { get; set; }
        public string Email { get; set; } // Readonly

        [Required(ErrorMessage = "Họ tên không được để trống")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        public string SoDienThoai { get; set; }

        public string DiaChi { get; set; }
    }


    // ViewModel cho Lịch Sử Đặt Sân
    public class LichSuDatSanViewModel
    {
        public int MaDatSan { get; set; }
        public string TenSan { get; set; }
        public DateTime NgayDat { get; set; }
        public string KhungGio { get; set; } // VD: 07:00 - 08:00
        public decimal TongTien { get; set; }
        public decimal TienCoc { get; set; }
        public string TrangThai { get; set; } // Đã đặt cọc, Hoàn thành, Đã hủy...
        public bool CoTheHuy { get; set; } // Kiểm tra điều kiện 24h
    }


    // ViewModel cho Lịch Sử Đơn Hàng
    public class LichSuDonHangViewModel
    {
        public int MaDH { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
        public string TenSan { get; set; }
        public List<ChiTietDonHangViewItem> ChiTiet { get; set; }
    }

    public class ChiTietDonHangViewItem
    {
        public string TenSP { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien { get { return SoLuong * DonGia; } }
    }

    // ViewModel cho Đổi Mật Khẩu (Bước 1: Xác thực)
    public class XacThucDoiMatKhauModel
    {
        public string Email { get; set; }
        public string SoDienThoai { get; set; }
    }

    // ViewModel cho Đổi Mật Khẩu (Bước 2: Nhập PIN và Pass mới)
    public class DoiMatKhauMoiModel
    {
        [Required]
        public string MaPIN { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = "Mật khẩu phải dài hơn 6 ký tự")]
        public string MatKhauMoi { get; set; }

        [Compare("MatKhauMoi", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string XacNhanMatKhau { get; set; }
    }



}