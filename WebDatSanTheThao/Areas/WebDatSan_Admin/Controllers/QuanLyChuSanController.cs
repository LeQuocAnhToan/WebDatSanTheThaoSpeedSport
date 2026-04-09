using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_Admin.Controllers
{
    public class QuanLyChuSanController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();

        // Kiểm tra quyền Admin
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (Session["AdminLogin"] == null)
            {
                // SỬA LỖI: Trỏ đúng về Area WebDatSan_Admin
                filterContext.Result = new RedirectResult("/WebDatSan_Admin/HomeAdmin/Login");
            }
            base.OnActionExecuting(filterContext);
        }

        // GET: Admin/QuanLyChuSan
        public ActionResult Index(string searchString)
        {
            ViewBag.ActiveMenu = "QuanLyChuSan";

            var listChuSan = db.ChuSans.Include("TaiKhoan").AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                listChuSan = listChuSan.Where(cs => cs.hoTen.Contains(searchString) || cs.sdt.Contains(searchString) || cs.TaiKhoan.tenTaiKhoan.Contains(searchString));
            }

            return View(listChuSan.OrderByDescending(cs => cs.ngayTao).ToList());
        }

        // GET: Admin/QuanLyChuSan/ChiTiet/5
        public ActionResult ChiTiet(int id)
        {
            ViewBag.ActiveMenu = "QuanLyChuSan";
            var chuSan = db.ChuSans.Find(id);
            if (chuSan == null)
            {
                return HttpNotFound();
            }

            // Lấy danh sách sân của chủ sân này
            ViewBag.ListSan = db.SanTheThaos.Where(s => s.maCS == id).ToList();

            return View(chuSan);
        }

        // POST: Admin/QuanLyChuSan/CapNhatTrangThai
        [HttpPost]
        public ActionResult CapNhatTrangThai(int maTK, string trangThaiMoi)
        {
            var tk = db.TaiKhoans.Find(maTK);
            if (tk != null)
            {
                if (tk.vaiTro == "Chủ sân")
                {
                    tk.trangThai = trangThaiMoi;
                    db.Configuration.ValidateOnSaveEnabled = false;
                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật trạng thái thành công!" });
                }
            }
            return Json(new { success = false, message = "Lỗi: Không tìm thấy tài khoản hoặc không đủ quyền." });
        }

        // (Action Xoa giữ nguyên)
        [HttpPost]
        public ActionResult Xoa(int id)
        {
            return Json(new { success = false, message = "Chức năng xóa vĩnh viễn đang bị khóa để bảo vệ dữ liệu. Vui lòng sử dụng chức năng Khóa tài khoản." });
        }
    }
}