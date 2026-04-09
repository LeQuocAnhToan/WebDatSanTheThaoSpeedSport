using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class DatSanViewModel
    {

        public int MaSan { get; set; }
        public string TenSan { get; set; }
        public decimal? GiaKhungGio { get; set; }

        // Thông tin đặt
        public string LoaiSan { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn ngày.")]
        public DateTime NgayDat { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu.")]
        public string GioBatDau { get; set; } // Giờ bắt đầu, VD: "06:00"
        public int ThoiGianThuePhut { get; set; } // Thời gian thuê (phút)

        // Tính toán thanh toán
        public decimal TongTien { get; set; }
        public decimal Tiencoc { get; set; }
        public string LoaiDatSan { get; set; } // "LichSan" hoặc "YeuCau"

        // Thông tin khách hàng (tự động điền nếu đăng nhập)
        public KhachHang KhachHang { get; set; }
        public TaiKhoan TaiKhoan { get; set; }

        // Thêm ghi chú cho Đặt sân theo yêu cầu
        public string GhiChu { get; set; }
    }
}