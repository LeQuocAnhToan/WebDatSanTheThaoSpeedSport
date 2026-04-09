using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using PagedList;
using WebDatSanTheThao.Models;
using PagedList.Mvc;



namespace WebDatSanTheThao.Controllers
{
    public class WebDatSan_OnlineController : Controller
    {

        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        // WebDatSan_OnlineController.cs

        // ... (bên trong class WebDatSan_OnlineController)

        // HELPER QUAN TRỌNG: Lấy DateTime hiện tại theo múi giờ Việt Nam (GMT+7)
        private DateTime GetVietnamTime()
        {
            // Định nghĩa múi giờ Việt Nam
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            // Lấy thời gian UTC hiện tại
            DateTime utcNow = DateTime.UtcNow;
            // Chuyển đổi sang múi giờ Việt Nam
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // ...



        private string KiemTraDieuKienDatDo(int maSan, int? maKH)
        {
            if (!maKH.HasValue) return "NOT_LOGGED_IN";
            DateTime now = GetVietnamTime();

            // Lấy tất cả đơn của khách hàng này
            var datSans = db.DatSans.Where(d => d.maSan == maSan && d.maKH == maKH).ToList();

            if (!datSans.Any()) return "NOT_PLACED_YET";

            foreach (var ds in datSans)
            {
                string trangThai = ds.trangThai ?? "";
                DateTime? ngayDat = ds.ngayDat;
                TimeSpan? gioKetThuc = ds.gioKetThuc;

                // Bỏ qua các đơn bị khóa hoặc hủy
                if (trangThai == "Locked" || trangThai == "Đã hủy") continue;

                if (ngayDat.HasValue && gioKetThuc.HasValue)
                {
                    DateTime thoiDiemKetThuc = ngayDat.Value.Add(gioKetThuc.Value);
                    if (now < thoiDiemKetThuc)
                    {
                        if (trangThai == "Đã đặt cọc") return "CAN_ORDER";
                    }
                }
            }
            return "EXPIRED_OR_INCORRECT_STATUS";
        }





        // GET: WebDatSan_Online
        public ActionResult Index(string loaiSan, string search, string khuVuc, string danhGia, string mucGia, int? page)
        {
            int pageSize = 16;
            int pageNumber = page ?? 1;

            var sanQuery = db.SanTheThaos.AsQueryable();

            //  Lọc theo tên sân
            if (!string.IsNullOrEmpty(search))
            {
                sanQuery = sanQuery.Where(s => s.tenSan.Contains(search));
            }



            //  Lọc theo loại sân
            if (!string.IsNullOrEmpty(loaiSan) && loaiSan != "Tất cả")
            {
                sanQuery = sanQuery.Where(s => s.loaiSan.Contains(loaiSan));
            }


            // 📍 Lọc theo khu vực
            if (!string.IsNullOrEmpty(khuVuc) && khuVuc != "Tất cả")
            {
                sanQuery = sanQuery.Where(s => s.khuVuc == khuVuc);
            }

            // ⭐ Lọc theo đánh giá
            if (!string.IsNullOrEmpty(danhGia) && danhGia != "Tất cả")
            {
                double min = double.Parse(danhGia);
                sanQuery = sanQuery.Where(s => db.DanhGiaSans
                                    .Where(d => d.maSan == s.maSan)
                                    .Average(d => (double?)d.diem) >= min);
            }

            //  Lọc theo mức giá
            if (!string.IsNullOrEmpty(mucGia) && mucGia != "Tất cả")
            {
                switch (mucGia)
                {
                    case "Dưới 200k":
                        sanQuery = sanQuery.Where(s => s.giaThue < 200000);
                        break;
                    case "200k - 500k":
                        sanQuery = sanQuery.Where(s => s.giaThue >= 200000 && s.giaThue <= 500000);
                        break;
                    case "Trên 500k":
                        sanQuery = sanQuery.Where(s => s.giaThue > 500000);
                        break;
                }
            }

            var listSan = sanQuery
                .Select(s => new SanTheThaoViewModel
                {
                    maSan = s.maSan,
                    tenSan = s.tenSan,
                    khuVuc = s.khuVuc,
                    soLuongSan = s.soLuongSan ?? 0,
                    moTa = s.moTa,
                    hinhAnh = s.hinhAnh,
                    loaiSan = s.loaiSan,
                    trangThai = s.trangThai,
                    giaThue = s.giaThue ?? 0,
                    diemTB = db.DanhGiaSans
                                .Where(d => d.maSan == s.maSan)
                                .Average(d => (double?)d.diem) ?? 0
                })
                .OrderByDescending(s => s.diemTB)
                .ToPagedList(pageNumber, pageSize);



            ViewBag.DanhMucSan = new List<string>
            {
                "Tất cả",
                "Bóng đá",
                "Bóng rổ",
                "Cầu lông",
                "Tennis",
                "Pickleball",
                "Golf",
                "Bóng chuyền",
            };


            // Giữ lại các giá trị đã chọn trong ViewBag
            ViewBag.Search = search;
            ViewBag.loaiSan = loaiSan;
            ViewBag.KhuVuc = khuVuc;
            ViewBag.DanhGia = danhGia;
            ViewBag.MucGia = mucGia;

            return View(listSan);

            
        }

        public ActionResult SliderPartial()
        {
            return PartialView();
        }


        public ActionResult NavPartial()
        {
            return PartialView();
        }




        public ActionResult FooterPartial()
        {
            return PartialView();
        }





        //  TRANG DANH SÁCH TIN TỨC
        public ActionResult TinTuc()
        {
            var tinTucList = db.TinTucs
                .OrderByDescending(t => t.ngayDang)
                .ToList();

            return View(tinTucList);
        }

        //  TRANG CHI TIẾT TIN
        public ActionResult ChiTietTinTuc(int id)
        {
            var tin = db.TinTucs.FirstOrDefault(t => t.maTin == id);
            if (tin == null)
                return HttpNotFound();

            // ✅ Cập nhật lượt xem (nếu muốn sau này có thống kê hot)
            tin.luotXem = (tin.luotXem ?? 0) + 1;
            db.SaveChanges();

            return View(tin);
        }

        //  PARTIAL: Tin tức hot (trong 30 ngày)
        public ActionResult TinTucHotPartial()
        {
            DateTime now = GetVietnamTime();
            DateTime fromDate = now.AddDays(-30);

            // nếu chưa có lượt xem thì tạm lấy tin mới nhất
            var topTin = db.TinTucs
                .Where(t => t.ngayDang >= fromDate)
                .OrderByDescending(t => t.luotXem)
                .Take(5)
                .ToList();

            if (!topTin.Any())
            {
                topTin = db.TinTucs
                    .OrderByDescending(t => t.ngayDang)
                    .Take(5)
                    .ToList();
            }

            return PartialView(topTin);
        }








        public ActionResult ChiTietSan(int id)
        {
            var san = db.SanTheThaos.FirstOrDefault(s => s.maSan == id);
            if (san == null) return HttpNotFound();

            var tk = Session["TaiKhoan"] as TaiKhoan;
            int? maKH = null;
            if (tk != null)
            {
                var kh = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);
                maKH = kh?.maKH;
            }

            int soLuongSan = san.soLuongSan ?? 1;
            int startH = san.GioMoCua ?? 5;
            int endH = san.GioDongCua ?? 22;
            int dur = san.ThoiGianSlot ?? 60;


            //  SỬA 1: Lấy thời gian Việt Nam
            DateTime vietnamTime = GetVietnamTime();

            var ngayList = Enumerable.Range(0, 7).Select(i => vietnamTime.Date.AddDays(i)).ToList();
            var lich = new Dictionary<string, List<KhungGioViewModel>>();

            foreach (var ngay in ngayList)
            {
                var khungGioList = new List<KhungGioViewModel>();

                DateTime start = ngay.AddHours(startH);
                DateTime endLoop = (endH < startH) ? ngay.AddDays(1).AddHours(endH) : ngay.AddHours(endH);

                while (start < endLoop)
                {
                    TimeSpan duration = TimeSpan.FromMinutes(dur);
                    DateTime kt = start.Add(duration);
                    if (kt > endLoop) break;

                    // Lấy tất cả booking trong khung giờ này
                    var bookings = db.DatSans
                        .Where(d => d.maSan == id && d.ngayDat == ngay && d.gioBatDau == start.TimeOfDay && d.trangThai != "Đã hủy")
                        .ToList();

                    //  SỬA LOGIC ĐẾM SLOT:
                    // 1. Đếm số lượng khách đặt thật
                    int countBooked = bookings.Count(b => b.trangThai != "Locked");
                    // 2. Đếm số lượng chủ sân khóa (mỗi bản ghi Locked tính là 1 slot)
                    int countLocked = bookings.Count(b => b.trangThai == "Locked");

                    // Tổng số slot đã bị chiếm
                    int totalOccupied = countBooked + countLocked;

                    khungGioList.Add(new KhungGioViewModel
                    {
                        GioBD = start.ToString("HH:mm"),
                        GioKT = kt.ToString("HH:mm"),
                        SoLuongDaDat = totalOccupied, // Gán tổng số đã chiếm vào đây
                        TongSoLuong = soLuongSan,
                        QuaHan = (ngay == vietnamTime.Date && start <= vietnamTime)
                    });
                    start = kt;
                }
                lich.Add(ngay.ToString("dd/MM/yyyy dddd"), khungGioList);
            }

            // ... (Phần lấy sản phẩm, ảnh, đánh giá giữ nguyên) ...
            var sanPham = db.SanPhams.Where(p => p.maCS == san.maCS).ToList();
            var listAnh = db.AnhSans.Where(a => a.maSan == id).OrderBy(a => a.maAnh).Select(a => a.tenFileAnh).ToList();
            var danhGia = db.DanhGiaSans.Where(d => d.maSan == id)
               .Join(db.KhachHangs, dg => dg.maKH, k => k.maKH, (dg, k) => new DanhGiaSanViewModel
               {
                   maDanhGia = dg.maDanhGia,
                   maSan = dg.maSan,
                   maKH = dg.maKH,
                   diem = dg.diem,
                   noiDung = dg.noiDung,
                   ngayDanhGia = dg.ngayDanhGia,
                   tenNguoiDG = k.hoTen
               }).ToList();
            double diemTB = danhGia.Any() ? (double)danhGia.Average(d => d.diem) : 0;

            var model = new ChiTietSanViewModel
            {
                San = san,
                DanhSachNgay = lich.Keys.ToList(),
                LichTheoNgay = lich,
                SanPhamCuaSan = sanPham,
                DanhGia = danhGia,
                DiemTrungBinh = diemTB,
                DiaChi = san.diaChi,
                GiaThue = san.giaThue,
                ListAnhPhu = listAnh,
                TrangThaiDatDo = KiemTraDieuKienDatDo(id, maKH)
            };

            ViewBag.MinDate = GetVietnamTime().ToString("yyyy-MM-dd");

            return View(model);
        }




        // WebDatSan_OnlineController.cs (Thêm các Action mới)

        // ... (các action hiện tại giữ nguyên)

        // ===============================================================
        //  LUỒNG 1: ĐẶT SÂN THEO LỊCH SẴN (Click Đặt ngay ở Khung giờ)
        // ===============================================================

        [HttpGet]
        public ActionResult DatSan(int id, string ngay, string gioBD)
        {
            // 1. CHECK ĐĂNG NHẬP
            if (Session["TaiKhoan"] == null)
            {
                TempData["ReturnUrl"] = Url.Action("DatSan", new { id = id, ngay = ngay, gioBD = gioBD });
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            var san = db.SanTheThaos.Find(id);
            if (san == null) return HttpNotFound();

            // 2. LẤY THÔNG TIN KHÁCH HÀNG
            var tk = (TaiKhoan)Session["TaiKhoan"];
            var khachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);

            DateTime ngayDat;

            // ✅ SỬA LỖI PARSING NGÀY
            // Chuỗi 'ngay' có định dạng "dd/MM/yyyy dddd" (ví dụ: 24/11/2025 Monday)
            // Cần sử dụng định dạng parse chính xác
            bool success = DateTime.TryParseExact(
                ngay,
                "dd/MM/yyyy dddd", // Định dạng chuỗi ngày được truyền vào
                new System.Globalization.CultureInfo("vi-VN"),
                System.Globalization.DateTimeStyles.None,
                out ngayDat
            );

            if (!success)
            {
                // Nếu parsing thất bại (chuỗi có thể chỉ là dd/MM/yyyy), thử định dạng ngắn hơn
                if (!DateTime.TryParseExact(ngay.Split(' ')[0], "dd/MM/yyyy",
                                           System.Globalization.CultureInfo.InvariantCulture,
                                           System.Globalization.DateTimeStyles.None, out ngayDat))
                {
                    // Nếu vẫn thất bại, gán giá trị hôm nay
                    ngayDat = GetVietnamTime().Date;
                }
            }


            // 3. TÍNH TOÁN GIÁ (Thời lượng mặc định theo loại sân)
            int thoiGianMacDinh = san.loaiSan.Contains("Bóng đá") ? 90 : 60;
            decimal giaThue = san.giaThue ?? 0;

            decimal tongTien = giaThue;
            decimal tienCoc = tongTien * 0.40M; // 40% tiền cọc

            var model = new DatSanViewModel
            {
                MaSan = san.maSan,
                TenSan = san.tenSan,
                GiaKhungGio = giaThue,
                LoaiSan = san.loaiSan,
                NgayDat = ngayDat, //  NgayDat đã được sửa
                GioBatDau = gioBD,
                ThoiGianThuePhut = thoiGianMacDinh,
                TongTien = tongTien,
                Tiencoc = tienCoc,
                KhachHang = khachHang,
                LoaiDatSan = "LichSan"
            };

            return View("DatSan", model);
        }

        // Action xử lý Form xác nhận (Bước 2: Xác nhận và Chuyển sang thanh toán)
        [HttpPost]
        public ActionResult DatSan(DatSanViewModel model)
        {
            // Logic này sẽ redirect sang trang Thanh toán cọc (ThanhToanCoc)
            if (ModelState.IsValid)
            {
                // ... (Bạn có thể thực hiện kiểm tra cuối cùng tại đây)

                // Lưu dữ liệu vào TempData để chuyển sang bước thanh toán
                TempData["DatSanModel"] = model;

                return RedirectToAction("ThanhToanCoc");
            }

            // Nếu có lỗi validation, quay lại form
            var tk = (TaiKhoan)Session["TaiKhoan"];
            model.KhachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);
            return View("DatSan", model);
        }


        // ===============================================================
        //  LUỒNG 2: ĐẶT SÂN THEO YÊU CẦU (Form trên ChiTietSan)
        // ===============================================================

        [HttpPost]
        public ActionResult DatSanYeuCau(int maSan, DateTime ngayDat, string gioBatDau, int thoiGian, string ghiChu)
        {
            // 1. CHECK ĐĂNG NHẬP
            if (Session["TaiKhoan"] == null)
            {
                // Lưu dữ liệu form lại để sau khi đăng nhập sẽ tự điền lại
                TempData["YeuCauDatSan"] = new { maSan, ngayDat, gioBatDau, thoiGian, ghiChu };
                TempData["ReturnUrl"] = Url.Action("ChiTietSan", new { id = maSan });
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            var san = db.SanTheThaos.Find(maSan);
            if (san == null) return HttpNotFound();

            // 2. CHECK LOGIC TỐI THIỂU
            int thoiGianKhungGioChuan = san.loaiSan.Contains("Bóng đá") ? 90 : 60;
            if (thoiGian < thoiGianKhungGioChuan)
            {
                ViewBag.Error = $"Thời gian đặt tối thiểu phải là {thoiGianKhungGioChuan} phút.";
                return RedirectToAction("ChiTietSan", new { id = maSan }); // Quay lại trang chi tiết
            }

            // 3. TÍNH TOÁN GIÁ (Theo phút)
            decimal giaThueKhungGio = san.giaThue ?? 0; // Giá cho khung giờ chuẩn (60/90 phút)
            decimal giaMoiPhut = giaThueKhungGio / thoiGianKhungGioChuan;

            decimal tongTien = giaMoiPhut * thoiGian;
            decimal tienCoc = tongTien * 0.40M; // 40% tiền cọc

            // 4. LẤY THÔNG TIN KHÁCH HÀNG
            var tk = (TaiKhoan)Session["TaiKhoan"];
            var khachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);

            var model = new DatSanViewModel
            {
                MaSan = san.maSan,
                TenSan = san.tenSan,
                GiaKhungGio = giaThueKhungGio,
                LoaiSan = san.loaiSan,
                NgayDat = ngayDat,
                GioBatDau = gioBatDau,
                ThoiGianThuePhut = thoiGian,
                TongTien = tongTien,
                Tiencoc = tienCoc,
                KhachHang = khachHang,
                GhiChu = ghiChu,
                LoaiDatSan = "YeuCau"
            };

            return View("DatSan", model);
        }

        // ===============================================================
        //  BƯỚC 3: XỬ LÝ THANH TOÁN (Dùng cho cả 2 luồng)
        // ===============================================================

        [HttpGet]
        public ActionResult ThanhToanCoc()
        {
            // Lấy dữ liệu đặt sân từ TempData
            var model = TempData["DatSanModel"] as DatSanViewModel;

            if (model == null)
            {
                return RedirectToAction("Index"); // Quay về trang chủ nếu không có dữ liệu
            }

            // TẠO TRANG THANH TOÁN (Mô phỏng tích hợp Cổng Thanh toán)
            // Thực tế: Redirect khách hàng đến cổng thanh toán (VNPay, Momo,...)
            // Trong môi trường mô phỏng, ta sẽ hiển thị trang xác nhận thanh toán.

            return View(model);
        }

        // Action xử lý sau khi thanh toán thành công
        [HttpPost]
        public ActionResult ThanhToanCoc(DatSanViewModel model)
        {
            var tk = (TaiKhoan)Session["TaiKhoan"];
            var khachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);

            if (khachHang == null || model.MaSan == 0) return RedirectToAction("Index");

            try
            {
                TimeSpan gioBD = TimeSpan.Parse(model.GioBatDau);
                TimeSpan thoiLuong = TimeSpan.FromMinutes(model.ThoiGianThuePhut);
                TimeSpan gioKT = gioBD.Add(thoiLuong);

                // FIX LỖI 24:00: Nếu giờ kết thúc >= 24h (1 ngày), ép về 23:59:59 để lưu được vào SQL 'time'
                if (gioKT.TotalDays >= 1)
                {
                    gioKT = new TimeSpan(23, 59, 59);
                }

                string trangThaiDB = "Đã đặt cọc";
                string thongBao = $"Đơn đặt sân **{model.TenSan}** của bạn (Mã sân: {model.MaSan}, Ngày: {model.NgayDat:dd/MM}) đã được ghi nhận.";

                if (model.LoaiDatSan == "YeuCau")
                {
                    trangThaiDB = "Đã đặt cọc";
                    thongBao += " **Lưu ý:** Yêu cầu này cần Chủ sân xem xét để sắp xếp.";
                }

                var datSan = new DatSan
                {
                    maSan = model.MaSan,
                    maKH = khachHang.maKH,
                    ngayDat = model.NgayDat,
                    gioBatDau = gioBD,
                    gioKetThuc = gioKT, // ✅ Đã fix
                    hinhThucThanhToan = "Chuyển Khoản Đặt Cọc",
                    trangThai = trangThaiDB,
                    thoiLuong = model.ThoiGianThuePhut,
                    tongTien = model.TongTien,
                    tienCoc = model.Tiencoc,
                    ghiChu = model.GhiChu
                };

                db.DatSans.Add(datSan);
                db.SaveChanges();

                TempData["SuccessMessage"] = thongBao;
                TempData["SuccessMaSan"] = model.MaSan;
                return RedirectToAction("DatSanThanhCong");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LỖI LƯU DATSAN: " + ex.Message);
                // Có thể thêm ViewBag.Error để hiện lỗi ra View nếu cần
                model.KhachHang = khachHang;
                return View(model);
            }
        }

        // Trang hoàn tất
        public ActionResult DatSanThanhCong()
        {
            ViewBag.Message = TempData["SuccessMessage"] ?? "Yêu cầu đặt sân của bạn đã được ghi nhận.";
            ViewBag.MaSan = TempData["SuccessMaSan"];
            return View();
        }





        [HttpGet]
        public ActionResult ThemDanhGia(int maSan)
        {
            // 1. CHECK ĐĂNG NHẬP
            if (Session["TaiKhoan"] == null)
            {
                TempData["ReturnUrl"] = Url.Action("ChiTietSan", new { id = maSan });
                // Chuyển hướng đến trang đăng nhập/đăng ký
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            // Nếu đã đăng nhập, chuyển hướng lại trang ChiTietSan để hiển thị form đánh giá
            return RedirectToAction("ChiTietSan", new { id = maSan });
        }


        [HttpPost]
        public ActionResult ThemDanhGia(int maSan, string tenNguoiDG, int diem, string noiDung)
        {
            // 1. CHECK ĐĂNG NHẬP
            if (Session["TaiKhoan"] == null)
            {
                // Điều này hiếm xảy ra do GET đã bắt, nhưng vẫn nên check.
                TempData["ReturnUrl"] = Url.Action("ChiTietSan", new { id = maSan });
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            var tk = (TaiKhoan)Session["TaiKhoan"];
            var khachHang = db.KhachHangs.SingleOrDefault(k => k.maTK == tk.maTK);

            if (khachHang == null)
            {
                ViewBag.ErrorDG = "Lỗi xác thực người dùng.";
                return RedirectToAction("ChiTietSan", new { id = maSan });
            }

            try
            {
                // 2. LƯU ĐÁNH GIÁ MỚI VÀO DB
                var danhGiaMoi = new DanhGiaSan
                {
                    maSan = maSan,
                    maKH = khachHang.maKH,
                    diem = diem,
                    noiDung = noiDung,
                    ngayDanhGia = GetVietnamTime()
                };
                db.DanhGiaSans.Add(danhGiaMoi);
                db.SaveChanges();

                // 3. TÍNH TOÁN LẠI ĐIỂM TRUNG BÌNH CỦA SÂN
                // (Logic tính toán này đã được đảm bảo hoạt động trong các action ChiTietSan và Index)

                // Cập nhật tên người đánh giá trong KhachHang nếu họ dùng tên khác
                if (khachHang.hoTen != tenNguoiDG)
                {
                    khachHang.hoTen = tenNguoiDG;
                    db.SaveChanges();
                }

                TempData["SuccessDG"] = "Gửi đánh giá thành công! Điểm trung bình sẽ được cập nhật.";

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LỖI ĐÁNH GIÁ: " + ex.Message);
                TempData["ErrorDG"] = "Lỗi hệ thống khi lưu đánh giá. Vui lòng thử lại.";
            }

            // 4. CHUYỂN HƯỚNG VỀ TRANG CHI TIẾT SÂN
            return RedirectToAction("ChiTietSan", new { id = maSan });
        }


        [HttpPost]
        public ActionResult ThemBinhLuan(int maTin, string noiDung)
        {
            // 1. Kiểm tra đăng nhập
            if (Session["TaiKhoan"] == null)
            {
                // Lưu URL hiện tại để redirect về sau khi login
                TempData["ReturnUrl"] = Url.Action("ChiTietTinTuc", new { id = maTin });
                return RedirectToAction("DangNhap", "WebDatSan_User");
            }

            // 2. Kiểm tra nội dung
            if (string.IsNullOrWhiteSpace(noiDung))
            {
                TempData["ErrorBL"] = "Nội dung bình luận không được để trống.";
                return RedirectToAction("ChiTietTinTuc", new { id = maTin });
            }

            // 3. Lấy thông tin khách hàng
            var tk = Session["TaiKhoan"] as TaiKhoan;
            var kh = db.KhachHangs.FirstOrDefault(k => k.maTK == tk.maTK);

            if (kh != null)
            {
                try
                {
                    var binhLuan = new BinhLuanTinTuc
                    {
                        maTin = maTin,
                        maKH = kh.maKH,
                        noiDung = noiDung,
                        ngayBinhLuan = GetVietnamTime()
                    };

                    db.BinhLuanTinTucs.Add(binhLuan);
                    db.SaveChanges();
                    TempData["SuccessBL"] = "Đã gửi bình luận.";
                }
                catch
                {
                    TempData["ErrorBL"] = "Lỗi khi gửi bình luận.";
                }
            }

            // Quay lại trang chi tiết tin
            return RedirectToAction("ChiTietTinTuc", new { id = maTin });
        }


    }
}