using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers
{
    public class QuanLyTinTucController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // Helper: Lấy mã chủ sân
        private int? GetMaCS()
        {
            var tk = Session["TaiKhoan"] as TaiKhoan;
            if (tk == null || tk.vaiTro != "Chủ sân") return null;
            return db.ChuSans.SingleOrDefault(cs => cs.maTK == tk.maTK)?.maCS;
        }

        // GET: Danh sách tin tức của Chủ sân
        public ActionResult Index()
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            ViewBag.ActiveMenu = "QuanLyTinTuc";
            var listTin = db.TinTucs.Where(t => t.maCS == maCS).OrderByDescending(t => t.ngayDang).ToList();
            return View(listTin);
        }

        // GET: Thêm mới hoặc Sửa tin tức
        [HttpGet]
        public ActionResult CapNhatTinTuc(int? id)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            ViewBag.ActiveMenu = "QuanLyTinTuc";
            TinTuc tin = new TinTuc();

            if (id.HasValue && id.Value > 0)
            {
                tin = db.TinTucs.SingleOrDefault(t => t.maTin == id && t.maCS == maCS);
                if (tin == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy bài viết.";
                    return RedirectToAction("Index");
                }
                ViewBag.TitleAction = "Cập nhật bài viết";
            }
            else
            {
                ViewBag.TitleAction = "Viết bài mới";
                tin.ngayDang = GetVietnamTime(); // ĐÃ SỬA: Gán ngày đăng mặc định theo giờ Việt Nam
                tin.luotXem = 0;
            }
            return View(tin);
        }

        // POST: Xử lý lưu tin tức
        [HttpPost]
        [ValidateInput(false)] // Cho phép nhập HTML
        public ActionResult CapNhatTinTuc(TinTuc model, HttpPostedFileBase fileAnh)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            if (ModelState.IsValid)
            {
                // 1. Xử lý upload ảnh bìa (Avatar bài viết)
                if (fileAnh != null && fileAnh.ContentLength > 0)
                {
                    try
                    {
                        string tenFile = Path.GetFileName(fileAnh.FileName);
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + tenFile;
                        string path = Path.Combine(Server.MapPath("~/Upload/Images"), uniqueFileName);

                        if (!Directory.Exists(Server.MapPath("~/Upload/Images")))
                        {
                            Directory.CreateDirectory(Server.MapPath("~/Upload/Images"));
                        }
                        fileAnh.SaveAs(path);
                        model.hinhAnh = uniqueFileName;
                    }
                    catch (Exception ex)
                    {
                        ViewBag.Error = "Lỗi upload ảnh: " + ex.Message;
                        return View(model);
                    }
                }

                // 2. Lưu dữ liệu
                if (model.maTin == 0)
                {
                    model.maCS = maCS;
                    model.ngayDang = GetVietnamTime();
                    model.luotXem = 0;
                    db.TinTucs.Add(model);
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Đăng bài viết thành công!";
                }
                else
                {
                    var tinUpdate = db.TinTucs.SingleOrDefault(t => t.maTin == model.maTin && t.maCS == maCS);
                    if (tinUpdate != null)
                    {
                        tinUpdate.tieuDe = model.tieuDe;
                        tinUpdate.noiDung = model.noiDung; // Nội dung này giờ sẽ chứa cả HTML ảnh
                        if (!string.IsNullOrEmpty(model.hinhAnh)) tinUpdate.hinhAnh = model.hinhAnh;
                        db.SaveChanges();
                        TempData["SuccessMessage"] = "Cập nhật bài viết thành công!";
                    }
                }
                return RedirectToAction("Index");
            }
            return View(model);
        }

        // ACTION MỚI: Xử lý upload ảnh từ CKEditor (trong nội dung bài viết)
        [HttpPost]
        public ActionResult ProcessUpload(HttpPostedFileBase upload, string CKEditorFuncNum)
        {
            if (upload != null)
            {
                string fileName = Path.GetFileName(upload.FileName);
                string uniqueFileName = Guid.NewGuid().ToString() + "_" + fileName;
                string path = Path.Combine(Server.MapPath("~/Upload/Images"), uniqueFileName);

                if (!Directory.Exists(Server.MapPath("~/Upload/Images")))
                {
                    Directory.CreateDirectory(Server.MapPath("~/Upload/Images"));
                }

                upload.SaveAs(path);

                string url = "/Upload/Images/" + uniqueFileName;
                string message = "Tải ảnh thành công!";

                // Trả về script để CKEditor xử lý
                string script = "<script type='text/javascript'>window.parent.CKEDITOR.tools.callFunction(" + CKEditorFuncNum + ", '" + url + "', '" + message + "');</script>";

                // Sử dụng Content() để trả về HTML/Script thay vì Response.Write
                return Content(script, "text/html");
            }
            else
            {
                // Trường hợp lỗi
                string script = "<script type='text/javascript'>alert('Vui lòng chọn ảnh để tải lên!');</script>";
                return Content(script, "text/html");
            }
        }

        [HttpPost]
        public ActionResult XoaTinTuc(int id)
        {
            // (Code giữ nguyên)
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return Json(new { success = false, message = "Hết phiên đăng nhập" });
            var tin = db.TinTucs.SingleOrDefault(t => t.maTin == id && t.maCS == maCS);
            if (tin != null)
            {
                try
                {
                    var binhLuans = db.BinhLuanTinTucs.Where(b => b.maTin == id).ToList();
                    if (binhLuans.Any()) db.BinhLuanTinTucs.RemoveRange(binhLuans);
                    if (!string.IsNullOrEmpty(tin.hinhAnh))
                    {
                        string fullPath = Path.Combine(Server.MapPath("~/Upload/Images"), tin.hinhAnh);
                        if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
                    }
                    db.TinTucs.Remove(tin);
                    db.SaveChanges();
                    return Json(new { success = true });
                }
                catch (Exception ex) { return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
            }
            return Json(new { success = false, message = "Không tìm thấy bài viết." });
        }


        // ACTION MỚI: Lấy danh sách bình luận của 1 bài tin (trả về JSON cho Modal)
        [HttpGet]
        public ActionResult GetBinhLuan(int maTin)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return Json(new { success = false, message = "Hết phiên đăng nhập" }, JsonRequestBehavior.AllowGet);

            // Kiểm tra bài tin có thuộc chủ sân này không
            var tin = db.TinTucs.FirstOrDefault(t => t.maTin == maTin && t.maCS == maCS);
            if (tin == null) return Json(new { success = false, message = "Không có quyền truy cập" }, JsonRequestBehavior.AllowGet);

            // Lấy danh sách bình luận và chọn các trường cần thiết
            var listBL = db.BinhLuanTinTucs.Where(b => b.maTin == maTin)
                .OrderByDescending(b => b.ngayBinhLuan)
                .ToList() // Thực thi query SQL trước
                .Select(b => new {
                    MaBL = b.maBL,
                    TenKH = b.KhachHang != null ? b.KhachHang.hoTen : "Ẩn danh",
                    NoiDung = b.noiDung,
                    NgayBL = b.ngayBinhLuan.HasValue ? b.ngayBinhLuan.Value.ToString("dd/MM/yyyy HH:mm") : ""
                }).ToList();

            return Json(new { success = true, data = listBL }, JsonRequestBehavior.AllowGet);
        }

        // ACTION MỚI: Xóa bình luận
        [HttpPost]
        public ActionResult XoaBinhLuan(int maBL)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return Json(new { success = false, message = "Hết phiên đăng nhập" });

            var bl = db.BinhLuanTinTucs.Find(maBL);
            if (bl != null)
            {
                // Kiểm tra xem bình luận này có thuộc bài viết của chủ sân này không
                var tin = db.TinTucs.FirstOrDefault(t => t.maTin == bl.maTin && t.maCS == maCS);
                if (tin != null)
                {
                    db.BinhLuanTinTucs.Remove(bl);
                    db.SaveChanges();
                    return Json(new { success = true });
                }
            }
            return Json(new { success = false, message = "Không thể xóa bình luận này." });
        }
    }
}