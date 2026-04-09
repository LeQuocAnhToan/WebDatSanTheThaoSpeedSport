using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_Admin.Controllers
{
    public class DuyetSanController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();

        // Kiểm tra quyền Admin
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (Session["AdminLogin"] == null)
            {
                filterContext.Result = new RedirectResult("/WebDatSan_Admin/HomeAdmin/Login");
            }
            base.OnActionExecuting(filterContext);
        }

        // GET: Admin/DuyetSan (Danh sách chờ duyệt)
        public ActionResult Index()
        {
            ViewBag.ActiveMenu = "DuyetSan";

            // Lấy danh sách Chủ sân có tài khoản trạng thái là "ChoDuyet"
            var listChoDuyet = db.ChuSans
                .Include("TaiKhoan")
                .Where(cs => cs.TaiKhoan.trangThai == "ChoDuyet")
                .OrderByDescending(cs => cs.ngayTao)
                .ToList();

            return View(listChoDuyet);
        }

        // POST: Duyệt tài khoản Chủ sân
        [HttpPost]
        public ActionResult DuyetTaiKhoan(int maTK)
        {
            var tk = db.TaiKhoans.Find(maTK);
            if (tk != null && tk.vaiTro == "Chủ sân")
            {
                tk.trangThai = "HoatDong"; // Chuyển sang trạng thái hoạt động

                // Tắt validate để tránh lỗi matKhauNL
                db.Configuration.ValidateOnSaveEnabled = false;
                db.SaveChanges();
                db.Configuration.ValidateOnSaveEnabled = true;

                return Json(new { success = true, message = "Đã duyệt tài khoản thành công! Chủ sân có thể đăng nhập ngay." });
            }
            return Json(new { success = false, message = "Lỗi: Không tìm thấy tài khoản." });
        }

        // POST: Từ chối/Hủy đăng ký
        [HttpPost]
        public ActionResult TuChoiTaiKhoan(int maTK)
        {
            var tk = db.TaiKhoans.Find(maTK);
            if (tk != null && tk.vaiTro == "Chủ sân")
            {
                // Xóa thông tin chủ sân trước (do ràng buộc khóa ngoại)
                var chuSan = db.ChuSans.FirstOrDefault(cs => cs.maTK == maTK);
                if (chuSan != null)
                {
                    db.ChuSans.Remove(chuSan);
                }

                // Sau đó xóa tài khoản
                db.TaiKhoans.Remove(tk);
                db.SaveChanges();

                return Json(new { success = true, message = "Đã từ chối và xóa hồ sơ đăng ký." });
            }
            return Json(new { success = false, message = "Lỗi: Không tìm thấy tài khoản." });
        }
    }
}