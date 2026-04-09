using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers
{
    public class QuanLySanPhamController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();

        // Helper: Lấy mã chủ sân hiện tại
        private int? GetMaCS()
        {
            var tk = Session["TaiKhoan"] as TaiKhoan;
            if (tk == null || tk.vaiTro != "Chủ sân") return null;
            return db.ChuSans.SingleOrDefault(cs => cs.maTK == tk.maTK)?.maCS;
        }

        // GET: Danh sách sản phẩm
        public ActionResult Index()
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            ViewBag.ActiveMenu = "QuanLySanPham";

            // Lấy danh sách sản phẩm của chủ sân này
            var listSP = db.SanPhams.Where(sp => sp.maCS == maCS).OrderByDescending(sp => sp.maSP).ToList();

            return View(listSP);
        }

        // GET: Thêm mới hoặc Sửa sản phẩm
        [HttpGet]
        public ActionResult CapNhatSanPham(int? id)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            ViewBag.ActiveMenu = "QuanLySanPham";

            // Load danh mục (Loại sản phẩm) để hiển thị dropdown
            ViewBag.ListLoai = db.LoaiSanPhams.ToList();

            SanPham sp = new SanPham();

            if (id.HasValue && id.Value > 0)
            {
                // Trường hợp Sửa: Lấy thông tin cũ
                sp = db.SanPhams.SingleOrDefault(s => s.maSP == id && s.maCS == maCS);
                if (sp == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy sản phẩm hoặc bạn không có quyền truy cập.";
                    return RedirectToAction("Index");
                }
                ViewBag.TitleAction = "Cập nhật sản phẩm";
            }
            else
            {
                // Trường hợp Thêm mới
                ViewBag.TitleAction = "Thêm mới sản phẩm";
                sp.tonKho = 100; // Mặc định tồn kho
                sp.giaBan = 10000; // Mặc định giá
            }

            return View(sp);
        }

        // POST: Xử lý Thêm/Sửa
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult CapNhatSanPham(SanPham model, HttpPostedFileBase fileAnh)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            if (ModelState.IsValid)
            {
                // 1. Xử lý upload ảnh
                if (fileAnh != null && fileAnh.ContentLength > 0)
                {
                    try
                    {
                        string tenFile = Path.GetFileName(fileAnh.FileName);
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + tenFile;
                        string path = Path.Combine(Server.MapPath("~/Upload/Images"), uniqueFileName);

                        // Kiểm tra thư mục tồn tại
                        if (!Directory.Exists(Server.MapPath("~/Upload/Images")))
                        {
                            Directory.CreateDirectory(Server.MapPath("~/Upload/Images"));
                        }

                        fileAnh.SaveAs(path);
                        model.hinhAnh = uniqueFileName; // Gán tên file mới
                    }
                    catch (Exception ex)
                    {
                        ViewBag.Error = "Lỗi upload ảnh: " + ex.Message;
                        ViewBag.ListLoai = db.LoaiSanPhams.ToList();
                        return View(model);
                    }
                }

                // 2. Lưu vào DB
                if (model.maSP == 0)
                {
                    // --- THÊM MỚI ---
                    model.maCS = maCS; // Gán sản phẩm cho chủ sân này
                                       // model.maNCC = ... (Nếu bạn có quản lý NCC, tạm thời để null hoặc fix cứng)

                    db.SanPhams.Add(model);
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Thêm sản phẩm mới thành công!";
                }
                else
                {
                    // --- CẬP NHẬT ---
                    var spUpdate = db.SanPhams.SingleOrDefault(s => s.maSP == model.maSP && s.maCS == maCS);
                    if (spUpdate != null)
                    {
                        spUpdate.tenSP = model.tenSP;
                        spUpdate.maLoai = model.maLoai;
                        spUpdate.giaBan = model.giaBan;
                        spUpdate.tonKho = model.tonKho;
                        spUpdate.moTa = model.moTa;

                        // Chỉ cập nhật ảnh nếu có upload ảnh mới
                        if (!string.IsNullOrEmpty(model.hinhAnh))
                        {
                            spUpdate.hinhAnh = model.hinhAnh;
                        }

                        db.SaveChanges();
                        TempData["SuccessMessage"] = "Cập nhật sản phẩm thành công!";
                    }
                }
                return RedirectToAction("Index");
            }

            ViewBag.ListLoai = db.LoaiSanPhams.ToList();
            return View(model);
        }

        // POST: Xóa sản phẩm
        [HttpPost]
        public ActionResult XoaSanPham(int id)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return Json(new { success = false, message = "Hết phiên đăng nhập" });

            var sp = db.SanPhams.SingleOrDefault(s => s.maSP == id && s.maCS == maCS);
            if (sp != null)
            {
                try
                {
                    // Kiểm tra ràng buộc khóa ngoại (Chi tiết đơn hàng)
                    bool daCoDonHang = db.ChiTietDonHangs.Any(ct => ct.maSP == id);
                    if (daCoDonHang)
                    {
                        // Nếu đã có đơn hàng thì không xóa hẳn mà chỉ nên ẩn đi hoặc set tồn kho = 0
                        // Ở đây ta set tồn kho = 0 và thông báo
                        sp.tonKho = 0;
                        db.SaveChanges();
                        return Json(new { success = true, message = "Sản phẩm đã có trong đơn hàng nên không thể xóa vĩnh viễn. Hệ thống đã đặt tồn kho về 0 để ngừng bán." });
                    }

                    // Xóa ảnh vật lý nếu cần (tùy chọn)
                    // ...

                    db.SanPhams.Remove(sp);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa sản phẩm thành công." });
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
                }
            }
            return Json(new { success = false, message = "Không tìm thấy sản phẩm." });
        }
    }
}