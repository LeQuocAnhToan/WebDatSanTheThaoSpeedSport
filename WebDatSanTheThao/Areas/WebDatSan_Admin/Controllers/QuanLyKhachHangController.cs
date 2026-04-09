using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_Admin.Controllers
{
    public class QuanLyKhachHangController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();

        // Kiểm tra quyền Admin (tương tự QuanLyChuSan)
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (Session["AdminLogin"] == null)
            {
                // Chuyển hướng về trang đăng nhập Admin nếu chưa đăng nhập
                filterContext.Result = new RedirectResult("/WebDatSan_Admin/HomeAdmin/Login");
            }
            base.OnActionExecuting(filterContext);
        }

        // GET: Admin/QuanLyKhachHang
        public ActionResult Index(string searchString)
        {
            ViewBag.ActiveMenu = "QuanLyKhachHang";

            // Lấy danh sách khách hàng kèm thông tin tài khoản
            var listKhach = db.KhachHangs.Include("TaiKhoan").AsQueryable();

            // Xử lý tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                listKhach = listKhach.Where(k => k.hoTen.Contains(searchString) ||
                                                 k.sdt.Contains(searchString) ||
                                                 k.TaiKhoan.email.Contains(searchString));
            }

            // Sắp xếp theo ngày tạo mới nhất
            return View(listKhach.OrderByDescending(k => k.ngayTao).ToList());
        }

        // POST: Cập nhật trạng thái khóa/mở khóa (AJAX)
        [HttpPost]
        public ActionResult CapNhatTrangThai(int maTK, string trangThaiMoi)
        {
            var tk = db.TaiKhoans.Find(maTK);
            if (tk != null)
            {
                // Chỉ cho phép thao tác nếu tài khoản có vai trò là Khách hàng
                if (tk.vaiTro == "KhachHang" || tk.vaiTro == "Khách hàng")
                {
                    tk.trangThai = trangThaiMoi;
                    db.Configuration.ValidateOnSaveEnabled = false;
                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật trạng thái thành công!" });
                }
            }
            return Json(new { success = false, message = "Lỗi: Không tìm thấy tài khoản hoặc không đủ quyền." });
        }
    }
}