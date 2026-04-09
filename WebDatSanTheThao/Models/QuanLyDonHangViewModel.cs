using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class QuanLyDonHangViewModel
    {
        public List<DatSanItem> ListDatSan { get; set; }
        public List<DonHangItem> ListDonHang { get; set; }
    }

    public class DatSanItem
    {
        public int MaDatSan { get; set; }
        public string TenSan { get; set; }
        public string TenKhachHang { get; set; }
        public string SDT { get; set; }
        public DateTime NgayDat { get; set; }
        public string KhungGio { get; set; }
        public decimal TongTien { get; set; }
        public decimal TienCoc { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; } // Quan trọng cho "Đặt sân theo yêu cầu"
        public string LoaiHinh { get; set; } // "Lịch sẵn" hoặc "Yêu cầu"
    }




    public class DonHangItem
    {
        public int MaDH { get; set; }
        public DateTime NgayDat { get; set; }
        public string TenKhachHang { get; set; }
        public string SDT { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
        public string PhuongThucTT { get; set; }

        // ✅ THÊM THUỘC TÍNH NÀY
        public string TenSan { get; set; }
    }
}