using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers
{
    public class HomeChuSanController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();



        //  HELPER QUAN TRỌNG: Lấy DateTime hiện tại theo múi giờ Việt Nam (GMT+7)
        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // Helper: Mã hóa mật khẩu MD5 (tái sử dụng logic từ UserController)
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

        // GET: /WebDatSan_ChuSan/HomeChuSan/Index
        public ActionResult Index()
        {
            if (Session["TaiKhoan"] == null || (Session["TaiKhoan"] as TaiKhoan)?.vaiTro != "Chủ sân")
            {
                return RedirectToAction("DangNhap", "WebDatSan_User", new { area = "" });
            }

            var tk = Session["TaiKhoan"] as TaiKhoan;
            var chuSan = db.ChuSans.SingleOrDefault(cs => cs.maTK == tk.maTK);
            ViewBag.ChuSan = chuSan;

            if (chuSan != null)
            {
                //  SỬA LỖI: Tính tổng số sân của chủ sân này (DÙNG COUNT VÌ CÓ NHIỀU SÂN)
                // Trước đây dùng FirstOrDefault, giờ dùng Count() hoặc Sum(soLuongSan)
                // Nếu ý bạn là "Số địa điểm sân":
                int soDiaDiemSan = db.SanTheThaos.Count(s => s.maCS == chuSan.maCS);
                // Nếu ý bạn là "Tổng số lượng sân con (ví dụ 5 sân bóng, 3 sân cầu lông)":
                int tongSoSanCon = db.SanTheThaos.Where(s => s.maCS == chuSan.maCS).Sum(s => s.soLuongSan) ?? 0;

                // Ở Dashboard hiện tại có vẻ bạn muốn hiện tổng số sân con. 
                // Tuy nhiên để đơn giản và khớp logic "Quản lý nhiều sân", ta đếm số lượng bản ghi SanTheThao
                ViewBag.TongSoSan = soDiaDiemSan; // Hoặc tongSoSanCon tùy bạn chọn

                DateTime today = GetVietnamTime().Date; // ĐÃ SỬA: Dùng ngày Việt Nam

                int datSanHomNay = (from ds in db.DatSans
                                    join s in db.SanTheThaos on ds.maSan equals s.maSan
                                    where s.maCS == chuSan.maCS // Điều kiện này đã bao gồm tất cả sân của chủ
                                    && ds.ngayDat == today
                                    && ds.trangThai != "Locked"
                                    && ds.trangThai != "Đã hủy"
                                    select ds).Count();

                ViewBag.DatSanHomNay = datSanHomNay;

                // 3. Đơn hàng mới
                int donHangMoi = db.DonHangs.Count(d => d.maNguoiBanCS == chuSan.maCS && d.trangThai == "Đã đặt");
                ViewBag.DonHangMoi = donHangMoi;

                ViewBag.DaCapNhatSan = soDiaDiemSan > 0;
            }

            return View();
        }

        // GET: Hiển thị form đăng ký Chủ sân
        [HttpGet]
        public ActionResult DangKyChuSan()
        {
            return View(); // Views/HomeChuSan/DangKyChuSan.cshtml
        }

        // POST: Xử lý đăng ký Chủ sân mới
        [HttpPost]
        public ActionResult DangKyChuSan(FormCollection collection)
        {
            var sHoTen = collection["HoTen"];
            var sTenTK = collection["TenTK"];
            var sMatKhau = collection["MatKhau"];
            var sMatKhauNL = collection["MatKhauNL"];
            var sEmail = collection["Email"];
            var sDienThoai = collection["DienThoai"];
            var sDiaChi = collection["DiaChi"];

            // 1. KIỂM TRA ĐIỀU KIỆN
            if (string.IsNullOrEmpty(sTenTK) || string.IsNullOrEmpty(sMatKhau) || string.IsNullOrEmpty(sEmail))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Tên đăng nhập, Mật khẩu và Email.";
                return View();
            }

            // Kiểm tra mật khẩu nhập lại
            if (sMatKhau != sMatKhauNL)
            {
                ViewBag.Error = "Mật khẩu nhập lại không khớp.";
                return View();
            }

            if (db.TaiKhoans.Any(n => n.tenTaiKhoan == sTenTK))
            {
                ViewBag.Error = "Tên đăng nhập đã tồn tại.";
                return View();
            }
            if (db.TaiKhoans.Any(n => n.email == sEmail))
            {
                ViewBag.Error = "Email đã được sử dụng.";
                return View();
            }

            // 2. TẠO TÀI KHOẢN
            string matKhauDaMaHoa = MaHoaMatKhau(sMatKhau);

            var tk = new TaiKhoan
            {
                email = sEmail,
                matKhau = matKhauDaMaHoa,
                matKhauNL = matKhauDaMaHoa,
                vaiTro = "Chủ sân",
                // CẬP NHẬT QUAN TRỌNG: Đặt trạng thái mặc định là "ChoDuyet"
                trangThai = "ChoDuyet",
                tenTaiKhoan = sTenTK
            };

            db.TaiKhoans.Add(tk);
            db.SaveChanges();

            // 3. TẠO THÔNG TIN CHỦ SÂN
            var cs = new ChuSan
            {
                maTK = tk.maTK,
                hoTen = sHoTen,
                sdt = sDienThoai,
                diaChi = sDiaChi,
                ngayTao = GetVietnamTime() // ĐÃ SỬA: Lưu ngày tạo theo giờ Việt Nam
            };

            db.ChuSans.Add(cs);
            db.SaveChanges();

            // CẬP NHẬT: Không tự động đăng nhập, chuyển hướng về trang thông báo chờ duyệt
            TempData["SuccessMessage"] = "Đăng ký thành công! Tài khoản của bạn đang chờ Admin duyệt. Vui lòng đợi liên hệ.";
            return RedirectToAction("DangNhap", "WebDatSan_User", new { area = "" });
        }
    }
}