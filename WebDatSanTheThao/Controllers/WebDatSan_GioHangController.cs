using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;
using System.Net.Mail;
using System.Net;
using System.Text;

namespace WebDatSanTheThao.Controllers
{
    public class WebDatSan_GioHangController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        private DateTime GetVietnamTime()
        {
            // Định nghĩa múi giờ Việt Nam
            // Lưu ý: ID có thể khác nhau tùy hệ điều hành, nhưng "SE Asia Standard Time" thường hoạt động trên Windows/Server.
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            // Lấy thời gian UTC hiện tại
            DateTime utcNow = DateTime.UtcNow;
            // Chuyển đổi sang múi giờ Việt Nam
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // Lấy Giỏ hàng từ Session
        public List<GioHangItemViewModel> LayGioHang()
        {
            List<GioHangItemViewModel> lstGioHang = Session["GioHang"] as List<GioHangItemViewModel>;
            if (lstGioHang == null)
            {
                lstGioHang = new List<GioHangItemViewModel>();
                Session["GioHang"] = lstGioHang;
            }
            return lstGioHang;
        }

        // ===============================================================
        //  ACTION: THÊM SẢN PHẨM (Được gọi từ ChiTietSan.cshtml)
        // ===============================================================
        public ActionResult ThemGioHang(int maSP, string strURL, int? maSan)
        {
            if (Session["TaiKhoan"] == null)
            {
                TempData["ReturnUrl"] = strURL;
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            SanPham sp = db.SanPhams.SingleOrDefault(n => n.maSP == maSP);
            if (sp == null)
            {
                Response.StatusCode = 404;
                return null;
            }

            int slTon = sp.tonKho ?? 0;
            if (slTon <= 0) return Redirect(strURL);

            List<GioHangItemViewModel> lstGioHang = LayGioHang();

            //  XÁC ĐỊNH SÂN: Ưu tiên maSan truyền vào, nếu không có thì lấy sân đầu tiên của chủ
            int fieldId = 0;
            string fieldName = "Sản phẩm từ Chủ sân";

            if (maSan.HasValue && maSan.Value > 0)
            {
                var san = db.SanTheThaos.Find(maSan.Value);
                if (san != null)
                {
                    fieldId = san.maSan;
                    fieldName = san.tenSan;
                }
            }
            else
            {
                var sanDauTien = db.SanTheThaos.FirstOrDefault(s => s.maCS == sp.maCS);
                if (sanDauTien != null)
                {
                    fieldId = sanDauTien.maSan;
                    fieldName = sanDauTien.tenSan;
                }
            }

            // Kiểm tra xem sản phẩm này CỦA SÂN NÀY đã có trong giỏ chưa
            // (Nếu mua cùng 1 món nhưng ở 2 sân khác nhau thì nên tách dòng)
            GioHangItemViewModel sanPhamGH = lstGioHang.Find(n => n.MaSP == maSP && n.MaSan == fieldId);

            if (sanPhamGH == null)
            {
                sanPhamGH = new GioHangItemViewModel
                {
                    MaSP = maSP,
                    TenSP = sp.tenSP,
                    HinhAnh = sp.hinhAnh,
                    DonGia = sp.giaBan ?? 0,
                    SoLuong = 1,
                    TenSan = fieldName, // Lưu tên sân đúng
                    MaSan = fieldId,    // Lưu mã sân đúng
                    TonKho = slTon
                };
                lstGioHang.Add(sanPhamGH);
            }
            else
            {
                if (sanPhamGH.SoLuong < slTon)
                {
                    sanPhamGH.SoLuong++;
                }
            }

            return Redirect(strURL);
        }

        // ===============================================================
        //  ACTION MỚI: CẬP NHẬT SỐ LƯỢNG GIỎ HÀNG
        // ===============================================================
        public ActionResult CapNhatGioHang(int maSP, FormCollection f)
        {
            if (Session["TaiKhoan"] == null) return RedirectToAction("DangNhap", "WebDatSan_User");

            // Lấy lại thông tin SP từ DB để có tồn kho mới nhất
            SanPham sp = db.SanPhams.SingleOrDefault(n => n.maSP == maSP);
            if (sp == null) return RedirectToAction("GioHang");

            int slTon = sp.tonKho ?? 0;

            List<GioHangItemViewModel> lstGioHang = LayGioHang();
            GioHangItemViewModel sanPhamGH = lstGioHang.SingleOrDefault(n => n.MaSP == maSP);

            if (sanPhamGH != null)
            {
                try
                {
                    int soLuongMoi = int.Parse(f["txtSoLuong"].ToString());

                    if (soLuongMoi > 0)
                    {
                        //  LOGIC CHECK TỒN KHO
                        if (soLuongMoi <= slTon)
                        {
                            sanPhamGH.SoLuong = soLuongMoi;
                        }
                        else
                        {
                            // Nếu khách nhập quá số lượng tồn, gán về max tồn kho
                            sanPhamGH.SoLuong = slTon;
                            // Thông báo cho khách (Hiển thị ở View GioHang)
                            TempData["ThongBao"] = $"Sản phẩm '{sp.tenSP}' chỉ còn {slTon} cái trong kho. Số lượng đã được điều chỉnh về mức tối đa.";
                        }
                    }
                }
                catch { }
            }
            return RedirectToAction("GioHang");
        }

        // ===============================================================
        //  ACTION MỚI: XÓA SẢN PHẨM KHỎI GIỎ HÀNG
        // ===============================================================
        public ActionResult XoaGioHang(int maSP)
        {
            if (Session["TaiKhoan"] == null) return RedirectToAction("DangNhap", "WebDatSan_User");

            List<GioHangItemViewModel> lstGioHang = LayGioHang();
            GioHangItemViewModel sanPhamGH = lstGioHang.SingleOrDefault(n => n.MaSP == maSP);

            if (sanPhamGH != null)
            {
                lstGioHang.Remove(sanPhamGH);
            }
            return RedirectToAction("GioHang");
        }

        // ===============================================================
        //  ACTION: XEM GIỎ HÀNG (Hiển thị View)
        // ===============================================================
        public ActionResult GioHang()
        {
            List<GioHangItemViewModel> lstGioHang = LayGioHang();
            if (lstGioHang.Count == 0)
            {
                ViewBag.ThongBao = "Giỏ hàng của bạn đang trống!";
            }
            return View(lstGioHang);
        }

        // Partial View cho thanh Nav (nếu có icon giỏ hàng)
        public ActionResult GioHangPartial()
        {
            if (LayGioHang().Count == 0)
            {
                ViewBag.TongSoLuong = 0;
                ViewBag.TongTien = 0;
                return PartialView();
            }
            ViewBag.TongSoLuong = LayGioHang().Sum(n => n.SoLuong);
            ViewBag.TongTien = LayGioHang().Sum(n => n.ThanhTien);
            return PartialView();
        }





        // ===============================================================
        //  ACTION: ĐẶT HÀNG (CHECKOUT)
        // ===============================================================
        [HttpGet]
        public ActionResult DatHang()
        {
            // 1. CHECK GIỎ HÀNG
            if (LayGioHang().Count == 0)
            {
                return RedirectToAction("GioHang");
            }

            // 2. CHECK ĐĂNG NHẬP
            if (Session["TaiKhoan"] == null)
            {
                TempData["ReturnUrl"] = Url.Action("DatHang");
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            // 3. LẤY THÔNG TIN KHÁCH HÀNG
            var tk = (TaiKhoan)Session["TaiKhoan"];
            var khachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);

            // ViewModel cho trang đặt hàng (DatHangViewModel)
            var model = new DatHangViewModel
            {
                KhachHang = khachHang,
                GioHangItems = LayGioHang(),
                TongTien = LayGioHang().Sum(n => n.ThanhTien),
                // Mặc định hình thức TT, bạn có thể thêm form chọn sau
                PhuongThucTT = "Tiền mặt"
            };

            return View(model);
        }

        [HttpPost]
        public ActionResult DatHang(FormCollection collection)
        {
            var lstGioHang = LayGioHang();
            var tk = (TaiKhoan)Session["TaiKhoan"];
            var khachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);

            var groups = lstGioHang.GroupBy(x => x.MaSan);
            int lastMaDH = 0;


            DateTime vietnamTime = GetVietnamTime(); // Lấy thời gian chuẩn Việt Nam

            foreach (var group in groups)
            {
                int currentMaSan = group.Key;
                int maSP_DauTien = group.First().MaSP;
                var sanPham_DauTien = db.SanPhams.FirstOrDefault(sp => sp.maSP == maSP_DauTien);
                int? maCS_BanHang = sanPham_DauTien?.maCS;

                //  FIX LOGIC: Nếu maSan trong giỏ = 0 (do lỗi session cũ), tự tìm sân đầu tiên của chủ
                if (currentMaSan == 0 && maCS_BanHang.HasValue)
                {
                    var sanFallback = db.SanTheThaos.FirstOrDefault(s => s.maCS == maCS_BanHang);
                    if (sanFallback != null) currentMaSan = sanFallback.maSan;
                }

                DonHang dh = new DonHang();
                dh.ngayDat = vietnamTime;
                dh.tongTien = group.Sum(n => n.ThanhTien);
                dh.trangThai = "Đã đặt";
                dh.phuongThucTT = collection["PhuongThucTT"] ?? "Tiền mặt";
                dh.maNguoiMua = tk.maTK;
                dh.maNguoiBanCS = maCS_BanHang;

                //  Lưu maSan (đã được fix nếu = 0)
                if (currentMaSan > 0) dh.maSan = currentMaSan;

                db.DonHangs.Add(dh);
                db.SaveChanges();
                lastMaDH = dh.maDH;

                foreach (var item in group)
                {
                    ChiTietDonHang ctdh = new ChiTietDonHang();
                    ctdh.maDH = dh.maDH;
                    ctdh.maSP = item.MaSP;
                    ctdh.soLuong = item.SoLuong;
                    ctdh.donGia = item.DonGia;
                    db.ChiTietDonHangs.Add(ctdh);

                    var sp = db.SanPhams.SingleOrDefault(s => s.maSP == item.MaSP);
                    if (sp != null) sp.tonKho = sp.tonKho - item.SoLuong;
                }
                db.SaveChanges();
                SendEmailXacNhan(dh.maDH, khachHang.hoTen, tk.email, group.ToList());
            }

            Session["GioHang"] = null;
            return RedirectToAction("DatHangThanhCong", new { maDH = lastMaDH });
        }


        // ===============================================================
        //  ACTION: HOÀN TẤT & GỬI EMAIL
        // ===============================================================

        public ActionResult DatHangThanhCong(int maDH)
        {
            ViewBag.MaDH = maDH;
            return View();
        }

        // Hàm gửi Email (Tái sử dụng logic từ WebDatSan_UserController)
        private void SendEmailXacNhan(int maDH, string tenKH, string emailKH, List<GioHangItemViewModel> items)
        {
            // Logic gửi mail (sử dụng appSettings)
            try
            {
                string smtpHost = System.Configuration.ConfigurationManager.AppSettings["SmtpHost"];
                int smtpPort = int.Parse(System.Configuration.ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
                bool enableSsl = bool.Parse(System.Configuration.ConfigurationManager.AppSettings["SmtpEnableSsl"] ?? "true");
                string smtpUser = System.Configuration.ConfigurationManager.AppSettings["SmtpUser"];
                string smtpPass = System.Configuration.ConfigurationManager.AppSettings["SmtpPass"];

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = enableSsl;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPass);

                    // Tạo nội dung chi tiết đơn hàng
                    StringBuilder sbBody = new StringBuilder();
                    sbBody.Append($"<p>Xin chào <strong>{HttpUtility.HtmlEncode(tenKH)}</strong>,</p>");
                    sbBody.Append($"<p>Cảm ơn bạn đã đặt hàng tại hệ thống chúng tôi. Dưới đây là chi tiết đơn hàng của bạn:</p>");
                    sbBody.Append($"<p><strong>Mã đơn hàng:</strong> #{maDH}</p>");
                    sbBody.Append($"<p><strong>Tổng tiền:</strong> {String.Format("{0:0,0}₫", items.Sum(i => i.ThanhTien))}</p>");
                    sbBody.Append("<br>");

                    sbBody.Append("<table border='1' style='width:100%; border-collapse:collapse;'>");
                    sbBody.Append("<tr><th>Sản phẩm</th><th>Số lượng</th><th>Đơn giá</th><th>Thành tiền</th></tr>");
                    foreach (var item in items)
                    {
                        sbBody.Append($"<tr><td>{item.TenSP}</td><td style='text-align:center;'>{item.SoLuong}</td><td style='text-align:right;'>{String.Format("{0:0,0}₫", item.DonGia)}</td><td style='text-align:right;'>{String.Format("{0:0,0}₫", item.ThanhTien)}</td></tr>");
                    }
                    sbBody.Append("</table>");

                    sbBody.Append("<br><p>Chúng tôi sẽ xử lý đơn hàng của bạn sớm nhất. Vui lòng theo dõi trạng thái đơn hàng trên website.</p>");
                    sbBody.Append("<p>Trân trọng,<br/>Hệ thống Đặt Sân Thể Thao</p>");


                    var msg = new MailMessage();
                    msg.From = new MailAddress(smtpUser, "Hệ thống Đặt Sân Thể Thao");
                    msg.To.Add(new MailAddress(emailKH, tenKH));
                    msg.Subject = $"Xác nhận Đơn hàng #{maDH} - Đặt đồ đi kèm";
                    msg.IsBodyHtml = true;
                    msg.Body = sbBody.ToString();

                    client.Send(msg);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SendEmailXacNhan error: " + ex.Message);
            }
        }




        
    }
}