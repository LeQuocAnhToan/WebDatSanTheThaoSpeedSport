using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebDatSanTheThao.Models;

namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers
{
    public class QuanLyLichController : Controller
    {
        WebDatSan_OnlineEntities3 db = new WebDatSan_OnlineEntities3();


        // HELPER QUAN TRỌNG: Lấy DateTime hiện tại theo múi giờ Việt Nam (GMT+7)
        private DateTime GetVietnamTime()
        {
            TimeZoneInfo vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcNow = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, vietnamZone);
        }

        // Helper: Lấy maCS hiện tại
        private int? GetMaCS()
        {
            var tk = Session["TaiKhoan"] as TaiKhoan;
            if (tk == null || tk.vaiTro != "Chủ sân") return null;
            return db.ChuSans.SingleOrDefault(cs => cs.maTK == tk.maTK)?.maCS;
        }

        // GET: Trang quản lý lịch
        public ActionResult Index()
        {
            int? maCS = GetMaCS();

            if (!maCS.HasValue) return RedirectToAction("Index", "HomeChuSan");



            ViewBag.ActiveMenu = "QuanLyLich";



            // Lấy danh sách sân của chủ sân để hiển thị dropdown chọn sân

            var listSan = db.SanTheThaos.Where(s => s.maCS == maCS).ToList();

            ViewBag.ListSan = listSan;



            return View();
        }

        // AJAX: Lấy dữ liệu lịch cho một ngày cụ thể
        [HttpGet]
        public ActionResult GetLichTrinh(int maSan, string ngay)
        {
            var san = db.SanTheThaos.Find(maSan);
            if (san == null) return Json(new { success = false, message = "Sân không tồn tại" }, JsonRequestBehavior.AllowGet);

            DateTime dateView;
            if (!DateTime.TryParseExact(ngay, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out dateView))
            {
                dateView = GetVietnamTime().Date; // ĐÃ SỬA: Dùng ngày Việt Nam
            }

            int startHour = san.GioMoCua ?? 5;
            int endHour = san.GioDongCua ?? 22;
            int durationMinutes = san.ThoiGianSlot ?? 60;
            int soLuongSan = san.soLuongSan ?? 1;


            DateTime vietnamTime = GetVietnamTime();

            var listSlots = new List<object>();
            DateTime start = dateView.AddHours(startHour);
            DateTime endOfDay = (endHour < startHour) ? dateView.AddDays(1).AddHours(endHour) : dateView.AddHours(endHour);

            while (start < endOfDay)
            {
                TimeSpan duration = TimeSpan.FromMinutes(durationMinutes);
                DateTime end = start.Add(duration);
                if (end > endOfDay) break;

                // Lấy tất cả các đơn trong khung giờ này (trừ đơn hủy)
                var bookings = db.DatSans
                    .Where(d => d.maSan == maSan &&
                                d.ngayDat == dateView &&
                                d.gioBatDau == start.TimeOfDay &&
                                d.trangThai != "Đã hủy")
                    .ToList();

                // Đếm số lượng:
                // 1. Khách đặt thật (Trạng thái khác Locked)
                int countBooked = bookings.Count(b => b.trangThai != "Locked");

                // 2. Chủ sân khóa (Trạng thái là Locked)
                int countLocked = bookings.Count(b => b.trangThai == "Locked");

                // 3. Số lượng còn trống
                int countAvailable = soLuongSan - countBooked - countLocked;
                if (countAvailable < 0) countAvailable = 0; // Đề phòng âm




                listSlots.Add(new
                {
                    timeStart = start.ToString("HH:mm"),
                    timeEnd = end.ToString("HH:mm"),
                    total = soLuongSan,
                    booked = countBooked,
                    locked = countLocked, // Số lượng đang khóa
                    available = countAvailable,
                    isFull = (countAvailable == 0),
                    isPast = (start < vietnamTime)
                });

                start = end;
            }

            return Json(new { success = true, data = listSlots }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult AdjustSlot(int maSan, string ngay, string gioBatDau, int delta)
        {
            int? maCS = GetMaCS(); if (!maCS.HasValue) return Json(new { success = false, message = "Hết phiên" });
            var san = db.SanTheThaos.Find(maSan); if (san == null) return Json(new { success = false, message = "Lỗi" });

            DateTime dateVal = DateTime.Parse(ngay);
            TimeSpan timeVal = TimeSpan.Parse(gioBatDau);
            int duration = san.ThoiGianSlot ?? 60;
            int totalSlots = san.soLuongSan ?? 1;

            // Tính giờ kết thúc và FIX lỗi 24:00
            TimeSpan timeEnd = timeVal.Add(TimeSpan.FromMinutes(duration));
            if (timeEnd.TotalDays >= 1) timeEnd = new TimeSpan(23, 59, 59); // ✅ FIX LỖI SQL

            var currentBookings = db.DatSans.Where(d => d.maSan == maSan && d.ngayDat == dateVal && d.gioBatDau == timeVal && d.trangThai != "Đã hủy").ToList();
            int currentBooked = currentBookings.Count(d => d.trangThai != "Locked");
            int currentLocked = currentBookings.Count(d => d.trangThai == "Locked");

            try
            {
                if (delta > 0) // KHÓA THÊM
                {
                    if ((currentBooked + currentLocked) < totalSlots)
                    {
                        var block = new DatSan
                        {
                            maSan = maSan,
                            maKH = null,
                            ngayDat = dateVal,
                            gioBatDau = timeVal,
                            gioKetThuc = timeEnd, // ✅ Đã fix
                            trangThai = "Locked",
                            ghiChu = "Chủ sân khóa",
                            hinhThucThanhToan = "None"
                        };
                        db.DatSans.Add(block); db.SaveChanges();
                        return Json(new { success = true });
                    }
                    else return Json(new { success = false, message = "Hết slot!" });
                }
                else // MỞ KHÓA
                {
                    if (currentLocked > 0)
                    {
                        var lockToRemove = db.DatSans.FirstOrDefault(d => d.maSan == maSan && d.ngayDat == dateVal && d.gioBatDau == timeVal && d.trangThai == "Locked");
                        if (lockToRemove != null) { db.DatSans.Remove(lockToRemove); db.SaveChanges(); return Json(new { success = true }); }
                    }
                    else return Json(new { success = false, message = "Không có khóa!" });
                }
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
            return Json(new { success = false });
        }
        

        // AJAX: Đóng/Mở cả ngày
        [HttpPost]
        public ActionResult ToggleDay(int maSan, string ngay, bool khoa)
        {
            int? maCS = GetMaCS(); if (!maCS.HasValue) return Json(new { success = false });
            var san = db.SanTheThaos.Find(maSan);
            DateTime dateVal; if (!DateTime.TryParse(ngay, out dateVal)) return Json(new { success = false });
            // ĐÃ SỬA: Kiểm tra ngày quá khứ bằng giờ Việt Nam
            if (dateVal.Date < GetVietnamTime().Date) return Json(new { success = false, message = "Ngày quá khứ." });

            int startHour = san.GioMoCua ?? 5; int endHour = san.GioDongCua ?? 22; int durationMinutes = san.ThoiGianSlot ?? 60; int totalSlots = san.soLuongSan ?? 1;
            try
            {
                if (khoa)
                { // KHÓA CẢ NGÀY
                    DateTime start = dateVal.AddHours(startHour);
                    DateTime endOfDay = (endHour < startHour) ? dateVal.AddDays(1).AddHours(endHour) : dateVal.AddHours(endHour);
                    while (start < endOfDay)
                    {
                        TimeSpan duration = TimeSpan.FromMinutes(durationMinutes);
                        DateTime end = start.Add(duration);
                        if (end > endOfDay) break;

                        // FIX LỖI SQL 24:00 cho ToggleDay luôn
                        TimeSpan timeEnd = end.TimeOfDay;
                        if (end.TimeOfDay < start.TimeOfDay || end.Day > start.Day) timeEnd = new TimeSpan(23, 59, 59);

                        TimeSpan currentTime = start.TimeOfDay;
                        var bookings = db.DatSans.Where(d => d.maSan == maSan && d.ngayDat == dateVal && d.gioBatDau == currentTime && d.trangThai != "Đã hủy").ToList();
                        int booked = bookings.Count(d => d.trangThai != "Locked");
                        int locked = bookings.Count(d => d.trangThai == "Locked");
                        int needToLock = totalSlots - booked - locked;
                        for (int i = 0; i < needToLock; i++)
                        {
                            db.DatSans.Add(new DatSan { maSan = maSan, maKH = null, ngayDat = dateVal, gioBatDau = currentTime, gioKetThuc = timeEnd, trangThai = "Locked", ghiChu = "Đóng cả ngày", hinhThucThanhToan = "None" });
                        }
                        start = end;
                    }
                }
                else
                { // MỞ CẢ NGÀY
                    var allLocks = db.DatSans.Where(d => d.maSan == maSan && d.ngayDat == dateVal && d.trangThai == "Locked").ToList();
                    if (allLocks.Any()) db.DatSans.RemoveRange(allLocks);
                }
                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }
    }
}