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
    public class WebDatSan_UserController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();

        //  HELPER QUAN TRỌNG: Lấy DateTime hiện tại theo múi giờ Việt Nam (GMT+7)
        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }





        // GET: WebDatSan_User
        [HttpGet]
        public ActionResult DangNhap()
        {
            return View();
        }


        [HttpPost]
        public ActionResult DangNhap(FormCollection collection)
        {
            var sTenDN = collection["TenDN"];
            var sMatKhau = collection["MatKhau"];
            if (string.IsNullOrEmpty(sTenDN))
            {
                ViewData["Err1"] = "Bạn chưa nhập tên đăng nhập";
            }
            else if (string.IsNullOrEmpty(sMatKhau))
            {
                ViewData["Err2"] = "Phải nhập mật khẩu";
            }
            else
            {
                string hashed = MaHoaMatKhau(sMatKhau);
                var kh = db.TaiKhoans.SingleOrDefault(n => n.tenTaiKhoan == sTenDN && n.matKhau == hashed);

                if (kh != null)
                {

                    // KIỂM TRA TRẠNG THÁI TÀI KHOẢN
                    if (kh.trangThai == "BiKhoa" || kh.trangThai == "Bị khóa")
                    {
                        ViewBag.ThongBao = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Admin.";
                        return View();
                    }

                    if (kh.trangThai == "ChoDuyet")
                    {
                        ViewBag.ThongBao = "Tài khoản của bạn đang chờ Admin duyệt. Vui lòng quay lại sau.";
                        return View();
                    }

                    ViewBag.ThongBao = "Chúc mừng đăng nhập thành công";
                    Session["TaiKhoan"] = kh;

                    // Xử lý cookie (Giữ nguyên logic cũ của bạn)
                    if (collection["remember"].Contains("true"))
                    {
                        Response.Cookies["TenDN"].Value = sTenDN;
                        Response.Cookies["MatKhau"].Value = sMatKhau;
                        Response.Cookies["TenDN"].Expires = GetVietnamTime().AddDays(1); // ✅ ĐÃ SỬA
                        Response.Cookies["MatKhau"].Expires = GetVietnamTime().AddDays(1); // ✅ ĐÃ SỬA
                    }
                    else
                    {
                        Response.Cookies["TenDN"].Expires = GetVietnamTime().AddDays(-1);
                        Response.Cookies["MatKhau"].Expires = GetVietnamTime().AddDays(-1);
                    }

                    //  SỬA LỖI CHUYỂN HƯỚNG TẠI ĐÂY
                    // Nếu là Chủ sân -> Chuyển sang Area WebDatSan_ChuSan
                    if (kh.vaiTro == "Chủ sân")
                    {
                        return RedirectToAction("Index", "HomeChuSan", new { area = "WebDatSan_ChuSan" });
                    }
                    // Nếu là Quản trị viên (ví dụ thêm sau này)
                    else if (kh.vaiTro == "Quản trị viên")
                    {
                        // return RedirectToAction("Index", "Admin", new { area = "Admin" });
                        return RedirectToAction("Index", "WebDatSan_Online"); // Tạm thời về trang chủ
                    }
                    else
                    {
                        // Mặc định (Khách hàng) -> Về trang chủ web hoặc ReturnUrl
                        string returnUrl = TempData["ReturnUrl"] as string;
                        if (!string.IsNullOrEmpty(returnUrl))
                        {
                            return Redirect(returnUrl);
                        }
                        return RedirectToAction("Index", "WebDatSan_Online");
                    }
                }
                else
                {
                    ViewBag.ThongBao = "Tên đăng nhập hoặc mật khẩu không đúng";
                }
            }
            return View();
        }


        public ActionResult DangXuat()
        {
            Session["taiKhoan"] = null;
            return RedirectToAction("Index", "WebDatSan_Online");
        }



        [HttpGet]
        public ActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        public ActionResult DangKy(FormCollection collection, KhachHang kh, TaiKhoan tk)
        {
            var sHoTen = collection["HoTen"];

            var sTenTK = collection["TenTK"];

            var sMatKhau = collection["MatKhau"];

            var sMatKhauNhapLai = collection["MatKhauNL"];

            var sDiaChi = collection["DiaChi"];

            var sEmail = collection["Email"];

            var sDienThoai = collection["DienThoai"];



            // Kiểm tra rỗng

            if (String.IsNullOrEmpty(sHoTen)) ViewData["err1"] = "Họ tên không được rỗng";

            else if (String.IsNullOrEmpty(sTenTK)) ViewData["err2"] = "Tên đăng nhập không được rỗng";

            else if (String.IsNullOrEmpty(sMatKhau)) ViewData["err3"] = "Phải nhập mật khẩu";

            else if (String.IsNullOrEmpty(sMatKhauNhapLai)) ViewData["err4"] = "Phải nhập lại mật khẩu";

            else if (sMatKhau != sMatKhauNhapLai) ViewData["err4"] = "Mật khẩu nhập lại không khớp";

            else if (String.IsNullOrEmpty(sEmail)) ViewData["err5"] = "Email không được rỗng";

            else if (String.IsNullOrEmpty(sDienThoai)) ViewData["err6"] = "Số điện thoại không được rỗng";

            else if (db.TaiKhoans.SingleOrDefault(n => n.tenTaiKhoan == sTenTK) != null)

            {

                ViewBag.ThongBao = "Tên đăng nhập đã tồn tại";

            }

            else if (db.TaiKhoans.SingleOrDefault(n => n.email == sEmail) != null)

            {

                ViewBag.ThongBao = "Email đã được sử dụng";

            }

            else

            {

                // Gán dữ liệu cho tài khoản

                tk.email = sEmail;

                var hashed = MaHoaMatKhau(sMatKhau);

                tk.matKhau = hashed;

                // để thuộc tính Compare không bị fail:

                tk.matKhauNL = hashed;

                tk.vaiTro = "KhachHang";

                tk.trangThai = "HoatDong";

                tk.tenTaiKhoan = sTenTK;



                // Lưu tài khoản trước để sinh mã

                db.TaiKhoans.Add(tk);

                db.SaveChanges();



                // Gán dữ liệu khách hàng

                kh.maTK = tk.maTK;

                kh.hoTen = sHoTen;

                kh.sdt = sDienThoai;

                kh.diaChi = sDiaChi;

                kh.ngayTao = GetVietnamTime();



                db.KhachHangs.Add(kh);

                db.SaveChanges();



                SendWelcomeEmail(tk.email, kh.hoTen);



                ViewBag.ThongBao = "Đăng ký thành công!";

                return RedirectToAction("DangNhap");

            }



            return View();
        }






        public string MaHoaMatKhau(string matKhau)
        {
            // Tạo một đối tượng MD5
            MD5 md5 = MD5.Create();

            // Chuyển chuỗi mật khẩu thành một mảng byte
            byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(matKhau);

            // Băm mảng byte
            byte[] hashBytes = md5.ComputeHash(inputBytes);

            // Chuyển mảng byte đã được băm thành một chuỗi thập lục phân
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < hashBytes.Length; i++)
            {
                sb.Append(hashBytes[i].ToString("X2"));
            }
            return sb.ToString();
        }


        private void SendWelcomeEmail(string toEmail, string toName)
        {
            try
            {
                string smtpHost = System.Configuration.ConfigurationManager.AppSettings["SmtpHost"]; // smtp.gmail.com
                int smtpPort = int.Parse(System.Configuration.ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
                bool enableSsl = bool.Parse(System.Configuration.ConfigurationManager.AppSettings["SmtpEnableSsl"] ?? "true");
                string smtpUser = System.Configuration.ConfigurationManager.AppSettings["SmtpUser"]; // your gmail
                string smtpPass = System.Configuration.ConfigurationManager.AppSettings["SmtpPass"]; // app password

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = enableSsl;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPass);

                    var msg = new MailMessage();
                    msg.From = new MailAddress(smtpUser, "Nhà sách ABC");
                    msg.To.Add(new MailAddress(toEmail, toName));
                    msg.Subject = "Cảm ơn bạn đã đăng ký";
                    msg.IsBodyHtml = true;
                    msg.Body = $@"
                <p>Xin chào <strong>{HttpUtility.HtmlEncode(toName)}</strong>,</p>
                <p>Cảm ơn bạn đã đăng ký tại <strong>Nhà sách ABC</strong>. Chúc bạn có trải nghiệm tốt!</p>
                <p>Email đăng ký: {HttpUtility.HtmlEncode(toEmail)}</p>
                <p>Trân trọng,<br/>Nhà sách ABC</p>";

                    client.Send(msg);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SendWelcomeEmail error: " + ex.Message);
            }
        }

    }
}