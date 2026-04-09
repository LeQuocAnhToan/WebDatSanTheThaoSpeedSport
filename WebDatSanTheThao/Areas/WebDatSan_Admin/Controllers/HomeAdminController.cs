using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_Admin.Controllers
{
    public class HomeAdminController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        private DateTime GetVietnamTime()
        {
            // Danh sách các tên múi giờ phổ biến cho GMT+7
            string[] vietnamTimeZoneIds = { "SE Asia Standard Time", "Asia/Bangkok" };
            TimeZoneInfo vietnamZone = null;

            // Tìm kiếm múi giờ khả dụng trong hệ thống
            foreach (var id in vietnamTimeZoneIds)
            {
                try
                {
                    vietnamZone = TimeZoneInfo.FindSystemTimeZoneById(id);
                    break; // Tìm thấy, thoát vòng lặp
                }
                catch (TimeZoneNotFoundException)
                {
                    continue; // Thử ID tiếp theo
                }
            }

            if (vietnamZone != null)
            {
                DateTime utcNow = DateTime.UtcNow;
                return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
            }
            else
            {
                // Fallback nếu không tìm thấy múi giờ nào (cực hiếm)
                return DateTime.UtcNow.AddHours(7);
            }
        }

        // Helper: Mã hóa MD5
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

        // GET: Admin/HomeAdmin/Login
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        // POST: Admin/HomeAdmin/Login
        [HttpPost]
        public ActionResult Login(string TenDN, string MatKhau)
        {
            if (string.IsNullOrEmpty(TenDN))
            {
                ViewData["Err1"] = "Vui lòng nhập tên đăng nhập";
                return View();
            }
            if (string.IsNullOrEmpty(MatKhau))
            {
                ViewData["Err2"] = "Vui lòng nhập mật khẩu";
                return View();
            }

            string hashPass = MaHoaMatKhau(MatKhau);

            // Tìm tài khoản có vai trò là "Quản trị viên" hoặc "Admin" (tùy vào dữ liệu DB của bạn)
            // Trong ảnh DB TaiKhoan bạn gửi, vaiTro là "Quản trị viên"
            var ad = db.TaiKhoans.SingleOrDefault(n => n.tenTaiKhoan == TenDN && n.matKhau == hashPass && n.vaiTro == "Quản trị viên");

            if (ad != null)
            {
                // Lưu Session Admin
                Session["AdminLogin"] = ad;

                // Lấy thông tin chi tiết Quản trị viên nếu cần
                var qtv = db.QuanTriViens.SingleOrDefault(q => q.maTK == ad.maTK);
                Session["ThongTinAdmin"] = qtv;

                return RedirectToAction("Index", "HomeAdmin");
            }
            else
            {
                ViewBag.ThongBao = "Tên đăng nhập hoặc mật khẩu không đúng, hoặc bạn không có quyền Admin.";
            }

            return View();
        }

        public ActionResult Logout()
        {
            Session["AdminLogin"] = null;
            Session["ThongTinAdmin"] = null;
            return RedirectToAction("Login", "HomeAdmin");
        }

        // GET: Admin/HomeAdmin/Index (Dashboard)
        public ActionResult Index()
        {
            // Kiểm tra quyền Admin
            if (Session["AdminLogin"] == null)
            {
                return RedirectToAction("Login");
            }

            ViewBag.ActiveMenu = "Dashboard";

            // Thống kê cơ bản cho Dashboard
            ViewBag.TongSoSan = db.SanTheThaos.Count();
            ViewBag.TongChuSan = db.ChuSans.Count();
            ViewBag.TongKhachHang = db.KhachHangs.Count();

            DateTime today = GetVietnamTime().Date;
            // Đếm số lượng đơn đặt sân có ngày đặt(ngayDat) bằng ngày hôm nay.
// Do Entity Framework (LINQ to Entities) không hỗ trợ trực tiếp d.ngayDat == today,
// ta dùng phương pháp so sánh năm, tháng, ngày để đảm bảo dịch sang SQL chính xác,
// đồng thời check NULL cho d.ngayDat (nếu cột này là Nullable trong DB)
ViewBag.DonDatSanMoi = db.DatSans.Count(d => d.ngayDat.HasValue &&
                                              d.ngayDat.Value.Year == today.Year &&
                                              d.ngayDat.Value.Month == today.Month &&
                                              d.ngayDat.Value.Day == today.Day);

            return View();
        }
    }
}