using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_Admin.Controllers
{
    public class QuanLyTinTucController : Controller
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

        // GET: Admin/QuanLyTinTuc
        public ActionResult Index(string searchString)
        {
            ViewBag.ActiveMenu = "QuanLyTinTuc";

            var listTin = db.TinTucs.Include("ChuSan").AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                listTin = listTin.Where(t => t.tieuDe.Contains(searchString) || (t.ChuSan != null && t.ChuSan.hoTen.Contains(searchString)));
            }

            // Sắp xếp tin mới nhất lên đầu
            return View(listTin.OrderByDescending(t => t.ngayDang).ToList());
        }

        // GET: Xem chi tiết tin (để duyệt nội dung)
        public ActionResult ChiTiet(int id)
        {
            ViewBag.ActiveMenu = "QuanLyTinTuc";
            var tin = db.TinTucs.Find(id);
            if (tin == null) return HttpNotFound();
            return View(tin);
        }

        // POST: Xóa tin tức vi phạm
        [HttpPost]
        public ActionResult XoaTin(int id)
        {
            var tin = db.TinTucs.Find(id);
            if (tin != null)
            {
                try
                {
                    // Xóa các bình luận liên quan trước
                    var binhLuans = db.BinhLuanTinTucs.Where(b => b.maTin == id).ToList();
                    if (binhLuans.Any())
                    {
                        db.BinhLuanTinTucs.RemoveRange(binhLuans);
                    }

                    // Xóa file ảnh trên server nếu có
                    if (!string.IsNullOrEmpty(tin.hinhAnh))
                    {
                        string fullPath = Server.MapPath("~/Upload/Images/" + tin.hinhAnh);
                        if (System.IO.File.Exists(fullPath))
                        {
                            System.IO.File.Delete(fullPath);
                        }
                    }

                    db.TinTucs.Remove(tin);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa bài viết vi phạm." });
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Lỗi khi xóa: " + ex.Message });
                }
            }
            return Json(new { success = false, message = "Không tìm thấy bài viết." });
        }

        // (Optional) Nếu bạn thêm cột DaDuyet vào DB, hãy dùng hàm này:
        /*
        [HttpPost]
        public ActionResult DuyetTin(int id)
        {
            var tin = db.TinTucs.Find(id);
            if(tin != null) {
                tin.daDuyet = true; // Cần thêm cột này trong DB
                tin.maQTV = (Session["AdminLogin"] as TaiKhoan).maTK; // Ghi nhận người duyệt
                db.SaveChanges();
                return Json(new { success = true, message = "Đã duyệt bài viết." });
            }
            return Json(new { success = false });
        }
        */
    }
}