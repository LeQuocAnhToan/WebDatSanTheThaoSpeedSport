using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace WebDatSanTheThao.Models
{
    public class DatHangViewModel
    {
        public KhachHang KhachHang { get; set; }
        public List<GioHangItemViewModel> GioHangItems { get; set; }
        public decimal TongTien { get; set; }

        // Form fields
        [Required(ErrorMessage = "Phương thức thanh toán không được để trống")]
        public string PhuongThucTT { get; set; }
    }
}