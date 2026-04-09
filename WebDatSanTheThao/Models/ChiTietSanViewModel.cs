using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class ChiTietSanViewModel
    {
        public SanTheThao San { get; set; }







        public string DiaChi { get; set; }
        public decimal? GiaThue { get; set; }
        public List<string> ListAnhPhu { get; set; } // List tên file ảnh từ bảng AnhSan

        public List<string> DanhSachNgay { get; set; }


        public string TrangThaiDatDo { get; set; }
        public Dictionary<string, List<KhungGioViewModel>> LichTheoNgay { get; set; }
        public List<SanPham> SanPhamCuaSan { get; set; }
        public List<DanhGiaSanViewModel> DanhGia { get; set; }
        public double DiemTrungBinh { get; set; }
    }

    public class KhungGioViewModel
    {
        public string GioBD { get; set; }
        public string GioKT { get; set; }
        public int SoLuongDaDat { get; set; }
        public int TongSoLuong { get; set; }
        public bool QuaHan { get; set; }
    }
}