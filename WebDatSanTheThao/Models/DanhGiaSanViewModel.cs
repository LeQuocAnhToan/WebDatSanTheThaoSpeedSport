using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class DanhGiaSanViewModel
    {
        public int maDanhGia { get; set; }
        public int? maSan { get; set; }
        public int? maKH { get; set; }
        public int? diem { get; set; }
        public string noiDung { get; set; }
        public DateTime? ngayDanhGia { get; set; }
        public string tenNguoiDG { get; set; }
    }
}