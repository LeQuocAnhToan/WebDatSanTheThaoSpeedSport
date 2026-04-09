using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers
{
    public class QuanLySanController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // ... (Các hàm GetMaCS, CapNhatSan[GET], CapNhatSan[POST] giữ nguyên) ...
        // Helper: Lấy maCS của Chủ sân hiện tại
        private int? GetMaCS()
        {
            var tk = Session["TaiKhoan"] as TaiKhoan;
            if (tk == null || tk.vaiTro != "Chủ sân") return null;
            return db.ChuSans.SingleOrDefault(cs => cs.maTK == tk.maTK)?.maCS;
        }

        // GET: /WebDatSan_ChuSan/QuanLySan/CapNhatSan
        public ActionResult CapNhatSan(int? id)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");

            ViewBag.ActiveMenu = "QuanLySan";

            // ✅ SỬA 2: Lấy danh sách TẤT CẢ sân của chủ này để hiển thị dropdown chọn sân
            var listSanCuaChu = db.SanTheThaos.Where(s => s.maCS == maCS).ToList();
            ViewBag.DanhSachSanCuaChu = listSanCuaChu;

            SanTheThao san = null;

            if (id.HasValue && id.Value > 0)
            {
                // Trường hợp Sửa: Lấy thông tin sân theo ID
                san = db.SanTheThaos.FirstOrDefault(s => s.maSan == id && s.maCS == maCS);
                if (san == null)
                {
                    // Nếu id không hợp lệ hoặc không thuộc chủ này, chuyển về sân đầu tiên hoặc tạo mới
                    san = listSanCuaChu.FirstOrDefault();
                }
            }
            else if (listSanCuaChu.Any() && !id.HasValue)
            {
                // Mặc định vào trang không có ID thì lấy sân đầu tiên (nếu có)
                san = listSanCuaChu.FirstOrDefault();
            }

            // Nếu vẫn null (tạo mới hoặc chưa có sân nào)
            if (san == null)
            {
                san = new SanTheThao { maCS = maCS.Value, loaiSan = "Bóng đá", soLuongSan = 1, giaThue = 0 };
            }

            if (san.maSan > 0)
            {
                ViewBag.ListAnhPhu = db.AnhSans.Where(a => a.maSan == san.maSan).ToList();
            }
            else
            {
                ViewBag.ListAnhPhu = new List<AnhSan>();
            }

            return View(san);
        }



        // POST: Xử lý lưu thông tin Sân
        [HttpPost]
        [ValidateInput(false)]
        //  SỬA 1: Thay đổi chữ ký hàm để nhận File
        public ActionResult CapNhatSan(SanTheThao model, HttpPostedFileBase fileAnhBia, string[] SelectedLoaiSan)
        {
            int? maCS = GetMaCS();
            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");



            //  SỬA 2: Xử lý gộp loại sân từ mảng thành chuỗi
            // Nếu người dùng có chọn loại sân từ checkbox
            if (SelectedLoaiSan != null && SelectedLoaiSan.Length > 0)
            {
                // Nếu cố tình hack chọn > 2, ta chỉ lấy 2 cái đầu
                if (SelectedLoaiSan.Length > 2)
                {
                    SelectedLoaiSan = SelectedLoaiSan.Take(2).ToArray();
                }

                // Gộp mảng thành chuỗi, ví dụ: "Bóng đá & Cầu lông"
                model.loaiSan = string.Join(" & ", SelectedLoaiSan);
            }
            else
            {
                // Trường hợp hy hữu không chọn gì (dù giao diện đã bắt buộc), giữ nguyên hoặc gán mặc định
                if (string.IsNullOrEmpty(model.loaiSan)) model.loaiSan = "Bóng đá";
            }




            model.maCS = maCS;
            model.trangThai = "Hoạt động";





            // 1. Xử lý Ảnh bìa: 
            //  SỬA 2: Thực hiện logic lưu file
            if (fileAnhBia != null && fileAnhBia.ContentLength > 0)
            {
                try
                {
                    string tenFile = Path.GetFileName(fileAnhBia.FileName);
                    string path = Path.Combine(Server.MapPath("~/Upload/Images"), tenFile);

                    // Đảm bảo thư mục tồn tại (Rất quan trọng)
                    if (!Directory.Exists(Server.MapPath("~/Upload/Images")))
                    {
                        Directory.CreateDirectory(Server.MapPath("~/Upload/Images"));
                    }

                    fileAnhBia.SaveAs(path); // Lưu file
                    model.hinhAnh = tenFile; // Lưu TÊN FILE vào DB
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "Lỗi khi lưu ảnh bìa: " + ex.Message;
                    return RedirectToAction("CapNhatSan", new { id = model.maSan });
                }
            }
            // else: Nếu fileAnhBia null, model.hinhAnh (giá trị cũ từ hidden field) sẽ được sử dụng.

            // ... Tiếp tục logic lưu vào DB ...

            if (model.maSan == 0)
            {
                model.maCS = maCS;
                model.trangThai = "Hoạt động";

                // Gán mặc định nếu người dùng không nhập
                if (model.GioMoCua == null) model.GioMoCua = 5;
                if (model.GioDongCua == null) model.GioDongCua = 22;
                if (model.ThoiGianSlot == null) model.ThoiGianSlot = 60;
                // ... (phần thêm mới giữ nguyên) ...
                db.SanTheThaos.Add(model);
                db.SaveChanges();
                TempData["SuccessMessage"] = "Đã tạo sân mới thành công! Bây giờ bạn có thể thêm ảnh phụ.";
                //  SỬA 4: Sau khi tạo mới, redirect đến trang sửa của chính sân đó
                return RedirectToAction("CapNhatSan", new { id = model.maSan });
            }
            else
            {
                var sanUpdate = db.SanTheThaos.Find(model.maSan);
                if (sanUpdate != null)
                {
                    if (sanUpdate.maCS != maCS) { return RedirectToAction("Index", "HomeChuSan"); }

                    sanUpdate.tenSan = model.tenSan;
                    sanUpdate.loaiSan = model.loaiSan;
                    sanUpdate.soLuongSan = model.soLuongSan;
                    sanUpdate.diaChi = model.diaChi;
                    sanUpdate.khuVuc = model.khuVuc;
                    sanUpdate.giaThue = model.giaThue;
                    sanUpdate.moTa = model.moTa;


                    sanUpdate.GioMoCua = model.GioMoCua ?? 5;
                    sanUpdate.GioDongCua = model.GioDongCua ?? 22;
                    sanUpdate.ThoiGianSlot = model.ThoiGianSlot ?? 60;
                    //  SỬA 3: Chỉ cập nhật hinhAnh nếu có file mới được upload (model.hinhAnh đã được gán tên file ở trên)
                    if (!string.IsNullOrEmpty(model.hinhAnh))
                    {
                        sanUpdate.hinhAnh = model.hinhAnh;
                    }

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Cập nhật thông tin sân thành công!";
                }
            }

            return RedirectToAction("CapNhatSan", new { id = model.maSan });
        }






        // ============================================================
        // AJAX ACTION: XỬ LÝ THƯ VIỆN ẢNH PHỤ
        // ============================================================

        [HttpPost]
        public ActionResult ThemAnhPhu(int maSan, HttpPostedFileBase fileAnhPhu) // SỬA 3: Nhận file thay vì urlAnh
        {
            if (maSan <= 0 || fileAnhPhu == null || fileAnhPhu.ContentLength == 0)
                return Json(new { success = false, message = "Dữ liệu hoặc file ảnh không hợp lệ" });

            try
            {
                string fileName = Path.GetFileName(fileAnhPhu.FileName);
                // Tạo tên file duy nhất
                string uniqueFileName = Guid.NewGuid().ToString() + "_" + fileName;

                //  BƯỚC KHẮC PHỤC LỖI QUAN TRỌNG NHẤT
                string folderPath = Server.MapPath("~/Upload/Images"); // Đường dẫn thư mục vật lý

                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath); // Tạo thư mục nếu nó chưa tồn tại
                }
                //  KẾT THÚC BƯỚC KHẮC PHỤC

                string path = Path.Combine(folderPath, uniqueFileName);

                fileAnhPhu.SaveAs(path); // Giờ đã có thể lưu file

                var anhMoi = new AnhSan
                {
                    maSan = maSan,
                    tenFileAnh = uniqueFileName // Lưu tên file duy nhất vào DB
                };
                db.AnhSans.Add(anhMoi);
                db.SaveChanges();

                string publicUrl = "/Upload/Images/" + uniqueFileName;
                return Json(new { success = true, maAnh = anhMoi.maAnh, tenFile = publicUrl });
            }
            catch (Exception ex)
            {
                // Quay lại CapNhatSan để hiển thị lỗi
                return Json(new { success = false, message = "Lỗi khi lưu file trên server: " + ex.Message });
            }
        }

        [HttpPost]
        public ActionResult XoaAnhPhu(int maAnh)
        {
            var anh = db.AnhSans.Find(maAnh);
            if (anh != null)
            {
                try
                {
                    // 1. Xóa file vật lý khỏi thư mục Upload/Images
                    string fullPath = Path.Combine(Server.MapPath("~/Upload/Images"), anh.tenFileAnh);
                    if (System.IO.File.Exists(fullPath))
                    {
                        System.IO.File.Delete(fullPath);
                    }

                    // 2. Xóa khỏi Database
                    db.AnhSans.Remove(anh);
                    db.SaveChanges();

                    return Json(new { success = true });
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Lỗi khi xóa ảnh và file vật lý: " + ex.Message });
                }
            }
            return Json(new { success = false, message = "Không tìm thấy ảnh" });
        }
    }
}