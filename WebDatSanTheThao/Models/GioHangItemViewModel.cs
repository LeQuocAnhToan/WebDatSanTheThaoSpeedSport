using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class GioHangItemViewModel
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string HinhAnh { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }
        public decimal ThanhTien
        {
            get { return DonGia * SoLuong; }
        }


        public string TenSan { get; set; }
        public int MaSan { get; set; } // Để dùng cho link quay lại sân nếu cần

        public int TonKho { get; set; }
    }
}