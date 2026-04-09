using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class SanTheThaoViewModel
    {

        public int maSan { get; set; }
        public string tenSan { get; set; }
        public string khuVuc { get; set; }
        public int soLuongSan { get; set; }
        public string moTa { get; set; }
        public string hinhAnh { get; set; }
        public string loaiSan { get; set; }
        public string trangThai { get; set; }
        public decimal giaThue { get; set; }
        public double diemTB { get; set; }
    }
}