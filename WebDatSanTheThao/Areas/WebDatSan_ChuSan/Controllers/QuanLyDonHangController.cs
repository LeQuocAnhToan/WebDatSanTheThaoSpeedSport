using System;

using System.Collections.Generic;

using System.Linq;

using System.Web;

using System.Web.Mvc;

using WebDatSanTheThao.Models;



namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers

{

    public class QuanLyDonHangController : Controller

    {

        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        // HELPER QUAN TRỌNG: Lấy DateTime hiện tại theo múi giờ Việt Nam (GMT+7)
        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }



        private int? GetMaCS()

        {

            var tk = Session["TaiKhoan"] as TaiKhoan;

            if (tk == null || tk.vaiTro != "Chủ sân") return null;

            return db.ChuSans.SingleOrDefault(cs => cs.maTK == tk.maTK)?.maCS;

        }



        // GET: WebDatSan_ChuSan/QuanLyDonHang

        public ActionResult Index()

        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            ViewBag.ActiveMenu = "QuanLyDonHang";

            // 1. DANH SÁCH ĐẶT SÂN
            // Hiển thị tất cả đơn đặt của tất cả các sân thuộc về chủ sân này
            var listDatSanRaw = (from ds in db.DatSans
                                 join s in db.SanTheThaos on ds.maSan equals s.maSan
                                 join k in db.KhachHangs on ds.maKH equals k.maKH
                                 where s.maCS == maCS // Lấy tất cả sân của chủ
                                 && ds.trangThai != "Locked"
                                 orderby ds.ngayDat descending, ds.gioBatDau descending
                                 select new { ds, s, k }).ToList();

            var listDatSan = listDatSanRaw.Select(x => new DatSanItem
            {
                MaDatSan = x.ds.maDatSan,
                TenSan = x.s.tenSan, // Đã hiển thị tên sân
                TenKhachHang = x.k.hoTen,
                SDT = x.k.sdt,
                NgayDat = x.ds.ngayDat ?? GetVietnamTime(),
                KhungGio = string.Format("{0:hh\\:mm} - {1:hh\\:mm}", x.ds.gioBatDau, x.ds.gioKetThuc),
                TongTien = x.ds.tongTien ?? 0,
                TienCoc = x.ds.tienCoc ?? 0,
                TrangThai = x.ds.trangThai,
                GhiChu = x.ds.ghiChu,
                LoaiHinh = !string.IsNullOrEmpty(x.ds.ghiChu) ? "Yêu cầu/Ghi chú" : "Lịch sẵn"
            }).ToList();

            // 2. DANH SÁCH ĐƠN HÀNG (MUA ĐỒ)
            // Hiển thị tất cả đơn hàng của chủ sân này, kèm tên sân (từ cột maSan mới thêm)
            var listDonHangRaw = (from dh in db.DonHangs
                                  join k in db.KhachHangs on dh.maNguoiMua equals k.maTK
                                  // Join với bảng SanTheThao để lấy tên sân từ cột maSan
                                  join s in db.SanTheThaos on dh.maSan equals s.maSan into sanGroup
                                  from s in sanGroup.DefaultIfEmpty() // Left join phòng trường hợp đơn cũ chưa có maSan
                                  where dh.maNguoiBanCS == maCS // Lấy tất cả đơn của chủ
                                  orderby dh.ngayDat descending
                                  select new { dh, k, TenSan = (s != null ? s.tenSan : "Chưa xác định") }).ToList();

            var listDonHang = listDonHangRaw.Select(x => new DonHangItem
            {
                MaDH = x.dh.maDH,
                NgayDat = x.dh.ngayDat,
                TenKhachHang = x.k.hoTen,
                SDT = x.k.sdt,
                TongTien = x.dh.tongTien,
                TrangThai = x.dh.trangThai,
                PhuongThucTT = x.dh.phuongThucTT,
                TenSan = x.TenSan // Gán tên sân vào ViewModel
            }).ToList();

            var model = new QuanLyDonHangViewModel
            {
                ListDatSan = listDatSan,
                ListDonHang = listDonHang
            };

            return View(model);

        }



        // AJAX: Cập nhật trạng thái Đặt Sân

        [HttpPost]

        public ActionResult CapNhatTrangThaiDatSan(int maDatSan, string trangThai)

        {

            var ds = db.DatSans.Find(maDatSan);

            if (ds != null)

            {

                ds.trangThai = trangThai;

                db.SaveChanges();

                return Json(new { success = true });

            }

            return Json(new { success = false, message = "Không tìm thấy đơn đặt sân." });

        }



        // AJAX: Cập nhật trạng thái Đơn Hàng

        [HttpPost]

        public ActionResult CapNhatTrangThaiDonHang(int maDH, string trangThai)

        {

            var dh = db.DonHangs.Find(maDH);

            if (dh != null)

            {

                dh.trangThai = trangThai;

                db.SaveChanges();

                return Json(new { success = true });

            }

            return Json(new { success = false, message = "Không tìm thấy đơn hàng." });

        }



        // AJAX: Xem chi tiết đơn hàng (Sản phẩm)

        [HttpGet]

        public ActionResult GetChiTietDonHang(int maDH)

        {

            var chiTiet = (from ct in db.ChiTietDonHangs

                           join sp in db.SanPhams on ct.maSP equals sp.maSP

                           where ct.maDH == maDH

                           select new

                           {

                               TenSP = sp.tenSP,

                               HinhAnh = sp.hinhAnh,

                               SoLuong = ct.soLuong,

                               DonGia = ct.donGia,

                               ThanhTien = ct.soLuong * ct.donGia

                           }).ToList();



            return Json(new { success = true, data = chiTiet }, JsonRequestBehavior.AllowGet);

        }

    }

}