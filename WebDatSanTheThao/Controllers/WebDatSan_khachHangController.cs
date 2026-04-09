using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Controllers
{
    public class WebDatSan_khachHangController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        //  HELPER QUAN TRỌNG: Lấy DateTime hiện tại theo múi giờ Việt Nam (GMT+7)
        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // Helper: Lấy Khách hàng hiện tại
        private KhachHang GetCurrentKhachHang()
        {
            if (Session["TaiKhoan"] == null) return null;
            var tk = Session["TaiKhoan"] as TaiKhoan;
            return db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);
        }

        // Helper: Mã hóa mật khẩu (MD5) - Giống bên UserController
        public string MaHoaMatKhau(string matKhau)
        {
            MD5 md5 = MD5.Create();
            byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(matKhau);
            byte[] hashBytes = md5.ComputeHash(inputBytes);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < hashBytes.Length; i++)
            {
                sb.Append(hashBytes[i].ToString("X2"));
            }
            return sb.ToString();
        }

        // ========================================================
        // 1. TRANG CHÍNH THÔNG TIN CÁ NHÂN (Chứa các Tab)
        // ========================================================
        public ActionResult ThongTinCaNhan(string activeTab = "hoso")
        {
            var kh = GetCurrentKhachHang();
            if (kh == null) return RedirectToAction("DangNhap", "WebDatSan_User");

            ViewBag.ActiveTab = activeTab;

            // --- DATA TAB 1: HỒ SƠ ---
            var tk = db.TaiKhoans.Find(kh.maTK);
            var modelHoSo = new HoSoCaNhanViewModel
            {
                MaKH = kh.maKH,
                HoTen = kh.hoTen,
                SoDienThoai = kh.sdt,
                DiaChi = kh.diaChi,
                Email = tk.email, // Readonly
                TenDangNhap = tk.tenTaiKhoan
            };
            ViewBag.ModelHoSo = modelHoSo;

            // --- DATA TAB 2: LỊCH SỬ ĐẶT SÂN ---
            // Logic trạng thái: Nếu chưa hủy và ngày < now => Hoàn thành (giả định), ngược lại là Đã đặt cọc
            var listDatSan = db.DatSans.Where(d => d.maKH == kh.maKH).OrderByDescending(d => d.ngayDat).ToList();
            var listHistorySan = new List<LichSuDatSanViewModel>();

            foreach (var item in listDatSan)
            {
                var san = db.SanTheThaos.Find(item.maSan);
                DateTime startDateTime = item.ngayDat.Value.Add(item.gioBatDau.Value);
                DateTime endDateTime = startDateTime.AddMinutes(item.thoiLuong ?? 60);

                string trangThaiDB = item.trangThai;
                string trangThaiHienThi = trangThaiDB;

                DateTime vietnamTime = GetVietnamTime();

                // LOGIC CẬP NHẬT TRẠNG THÁI HIỂN THỊ
                if (trangThaiDB != "Đã hủy" && trangThaiDB != "Không hoàn thành" && trangThaiDB != "Đã hoàn thành")
                {
                    if (vietnamTime >= endDateTime)
                    {
                        // Nếu đã quá giờ kết thúc
                        trangThaiHienThi = "Đã hoàn thành";
                    }
                    else
                    {
                        trangThaiHienThi = "Đã đặt cọc";
                    }
                }

                // ✅ LOGIC QUAN TRỌNG: ĐIỀU KIỆN HỦY (Từ thời điểm đặt đến giờ bắt đầu)
                // Chỉ cho phép hủy nếu: Giờ bắt đầu còn trong tương lai VÀ Trạng thái là Đã đặt cọc
                bool coTheHuy = (startDateTime > vietnamTime)
                                && (trangThaiDB == "Đã đặt cọc");


                listHistorySan.Add(new LichSuDatSanViewModel
                {
                    MaDatSan = item.maDatSan,
                    TenSan = san?.tenSan ?? "Sân không tồn tại",
                    NgayDat = item.ngayDat.Value,
                    KhungGio = $"{item.gioBatDau} - {item.gioKetThuc}",
                    TongTien = item.tongTien ?? 0,
                    TienCoc = item.tienCoc ?? 0,
                    TrangThai = trangThaiHienThi,
                    CoTheHuy = coTheHuy // ✅ Gán điều kiện hủy mới
                });
            }
            ViewBag.ModelLichSuSan = listHistorySan;

            // --- DATA TAB 3: LỊCH SỬ ĐƠN HÀNG ---
            // --- DATA TAB 3: LỊCH SỬ ĐƠN HÀNG ---
            var listDonHang = db.DonHangs.Where(d => d.maNguoiMua == tk.maTK).OrderByDescending(d => d.ngayDat).ToList();
            var listHistoryDon = new List<LichSuDonHangViewModel>();

            foreach (var item in listDonHang)
            {
                var chiTiet = db.ChiTietDonHangs.Where(c => c.maDH == item.maDH).ToList();

                //  SỬA LOGIC LẤY TÊN SÂN: 
                string tenSan = "Hệ thống SpeedSport";

                // 1. Ưu tiên lấy từ maSan trong đơn hàng (nếu có)
                if (item.maSan.HasValue)
                {
                    var sanDB = db.SanTheThaos.Find(item.maSan);
                    if (sanDB != null) tenSan = sanDB.tenSan;
                }
                // 2. Fallback logic cũ (cho đơn hàng cũ chưa có maSan)
                else if (chiTiet.Any())
                {
                    var spDauTien = db.SanPhams.Find(chiTiet.First().maSP);
                    if (spDauTien != null && spDauTien.maCS != null)
                    {
                        var sanDauTien = db.SanTheThaos.FirstOrDefault(s => s.maCS == spDauTien.maCS);
                        if (sanDauTien != null) tenSan = sanDauTien.tenSan;
                    }
                }

                // ... (Phần map chi tiết giữ nguyên) ...
                var chiTietView = chiTiet.Select(c => new ChiTietDonHangViewItem
                {
                    TenSP = c.SanPham.tenSP,
                    SoLuong = c.soLuong ?? 0,
                    DonGia = c.donGia ?? 0
                }).ToList();

                listHistoryDon.Add(new LichSuDonHangViewModel
                {
                    MaDH = item.maDH,
                    NgayDat = item.ngayDat,
                    TongTien = item.tongTien,
                    TrangThai = item.trangThai,
                    TenSan = tenSan, //  Tên sân giờ đã chính xác
                    ChiTiet = chiTietView
                });
            }
            ViewBag.ModelLichSuDon = listHistoryDon;

            return View();
        }

        // ========================================================
        // CÁC ACTION XỬ LÝ (POST)
        // ========================================================

        [HttpPost]
        public ActionResult CapNhatHoSo(HoSoCaNhanViewModel model)
        {
            var kh = GetCurrentKhachHang();
            if (kh != null)
            {
                kh.hoTen = model.HoTen;
                kh.sdt = model.SoDienThoai;
                kh.diaChi = model.DiaChi;
                db.SaveChanges();
                TempData["SuccessMessage"] = "Cập nhật hồ sơ thành công!";
            }
            return RedirectToAction("ThongTinCaNhan", new { activeTab = "hoso" });
        }

        [HttpPost]
        public ActionResult HuyDatSan(int maDatSan)
        {
            var ds = db.DatSans.Find(maDatSan);
            if (ds != null)
            {
                // Logic kiểm tra thời gian: Ví dụ phải hủy trước 24h khi đá
                DateTime startDateTime = ds.ngayDat.Value.Add(ds.gioBatDau.Value);
                if (startDateTime > GetVietnamTime())
                {
                    ds.trangThai = "Đã hủy";
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Đã hủy lịch đặt sân thành công. Tiền cọc sẽ được hoàn lại sau.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Không thể hủy sân vì đã quá hạn.";
                }
            }
            return RedirectToAction("ThongTinCaNhan", new { activeTab = "lichsusan" });
        }


        //  CẬP NHẬT LOGIC HỦY ĐƠN HÀNG
        [HttpPost]
        public ActionResult HuyDonHang(int maDH)
        {
            var dh = db.DonHangs.Find(maDH);

            // Chỉ cho phép hủy khi trạng thái là "Đã đặt"
            if (dh != null && dh.trangThai == "Đã đặt")
            {
                dh.trangThai = "Đã hủy";

                // Hoàn lại tồn kho
                var chiTiet = db.ChiTietDonHangs.Where(c => c.maDH == maDH).ToList();
                foreach (var item in chiTiet)
                {
                    var sp = db.SanPhams.Find(item.maSP);
                    if (sp != null) sp.tonKho += item.soLuong;
                }

                db.SaveChanges();
                TempData["SuccessMessage"] = "Đã hủy đơn hàng thành công.";
            }
            else
            {
                // Nếu Chủ sân đã cập nhật sang trạng thái khác (Đã thanh toán/Hoàn thành), thì hủy thất bại
                TempData["ErrorMessage"] = "Đơn hàng không thể hủy (Đã hoàn tất thanh toán hoặc đã bị hủy trước đó).";
            }
            return RedirectToAction("ThongTinCaNhan", new { activeTab = "lichsudon" });
        }
        // ========================================================
        // LOGIC ĐỔI MẬT KHẨU QUA PIN
        // ========================================================

        [HttpPost]
        public ActionResult GuiMaPIN(string email, string sdt)
        {
            // Check Email & SDT khớp nhau
            var tk = Session["TaiKhoan"] as TaiKhoan;
            var kh = GetCurrentKhachHang();

            if (tk.email == email && kh.sdt == sdt)
            {
                // Tạo mã PIN ngẫu nhiên 6 số
                Random rand = new Random();
                string pinCode = rand.Next(100000, 999999).ToString();

                // Lưu PIN vào Session (hoặc DB nếu muốn bảo mật hơn)
                Session["ResetPIN"] = pinCode;
                Session["ResetPIN_Time"] = GetVietnamTime().AddMinutes(5);

                // Gửi Email
                GuiEmailPIN(email, pinCode);

                TempData["PinSent"] = "true"; // Đánh dấu đã gửi
                TempData["SuccessMessage"] = "Mã PIN đã được gửi đến email của bạn.";
            }
            else
            {
                TempData["ErrorMessage"] = "Email hoặc Số điện thoại không khớp với hồ sơ.";
            }
            return RedirectToAction("ThongTinCaNhan", new { activeTab = "doimatkhau" });
        }

        [HttpPost]
        public ActionResult XacNhanDoiMatKhau(string maPIN, string matKhauMoi, string xacNhanMatKhau)
        {
            string savedPin = Session["ResetPIN"] as string;
            DateTime? timeOut = Session["ResetPIN_Time"] as DateTime?;

            if (string.IsNullOrEmpty(savedPin) || timeOut == null || GetVietnamTime() > timeOut)
            {
                TempData["ErrorMessage"] = "Mã PIN không tồn tại hoặc đã hết hạn.";
                TempData["PinSent"] = "true"; // Giữ form nhập PIN
                return RedirectToAction("ThongTinCaNhan", new { activeTab = "doimatkhau" });
            }

            if (maPIN == savedPin)
            {
                if (matKhauMoi == xacNhanMatKhau)
                {
                    // Đổi mật khẩu
                    var tk = Session["TaiKhoan"] as TaiKhoan;
                    var tkDB = db.TaiKhoans.Find(tk.maTK);


                    // 1. Hash MẬT KHẨU MỚI do người dùng nhập (matKhauMoi)
                    var hashedNewPassword = MaHoaMatKhau(matKhauMoi);

                    // 2. Gán MẬT KHẨU MỚI đã hash vào đối tượng trong DB
                    tkDB.matKhau = hashedNewPassword;

                    // 3. (Tùy chọn nhưng nên làm) Gán giá trị hợp lệ cho matKhauNL để tránh lỗi Validation Model (DbEntityValidationException) 
                    // do ràng buộc [Compare("matKhau")] trong TaiKhoan.cs, mặc dù có thể không cần thiết nếu bạn đã tắt Model Validation cho entity.
                    tkDB.matKhauNL = hashedNewPassword;
                    db.SaveChanges();

                    // Xóa session PIN
                    Session["ResetPIN"] = null;
                    Session["ResetPIN_Time"] = null; // Nên xóa cả thời gian

                    TempData["SuccessMessage"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                    return RedirectToAction("DangXuat", "WebDatSan_User"); // Bắt đăng nhập lại
                }
                else
                {
                    TempData["ErrorMessage"] = "Mật khẩu xác nhận không khớp.";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Mã PIN không đúng.";
            }

            TempData["PinSent"] = "true";
            return RedirectToAction("ThongTinCaNhan", new { activeTab = "doimatkhau" });
        }

        private void GuiEmailPIN(string toEmail, string pinCode)
        {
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
                    var msg = new MailMessage();
                    msg.From = new MailAddress(smtpUser, "SpeedSport Security");
                    msg.To.Add(new MailAddress(toEmail));
                    msg.Subject = "Mã xác thực đổi mật khẩu";
                    msg.Body = $"Mã PIN xác thực của bạn là: <b>{pinCode}</b>. Mã có hiệu lực trong 5 phút.";
                    msg.IsBodyHtml = true;
                    client.Send(msg);
                }
            }
            catch { }
        }
    }
}