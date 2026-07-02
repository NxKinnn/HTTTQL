using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class BookingController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<BookingController> _logger;

        public BookingController(AppDbContext context, ILogger<BookingController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /Booking or /Booking?eventId=1
        public async Task<IActionResult> Index(int? eventId)
        {
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (role != "Khách hàng")
            {
                if (!HttpContext.Session.GetInt32("MaTaiKhoan").HasValue)
                    return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Booking", new { eventId }) });
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var now = DateTime.Now;

                // Load danh sách sự kiện đang mở bán
                var events = await _context.SuKien
                    .Include(e => e.MaDiaDiemNavigation)
                    .Where(e => e.TrangThai != "Hủy" && e.TrangThai != "Kết thúc")
                    .OrderByDescending(e => e.ThoiGianBatDau)
                    .ToListAsync();

                var viewModel = new BookingSeatViewModel
                {
                    Events = events,
                    SelectedEventId = eventId
                };

                if (eventId.HasValue && eventId.Value > 0)
                {
                    var selectedEvent = events.FirstOrDefault(e => e.MaSuKien == eventId.Value);
                    if (selectedEvent == null)
                    {
                        selectedEvent = await _context.SuKien.Include(e => e.MaDiaDiemNavigation).FirstOrDefaultAsync(e => e.MaSuKien == eventId.Value);
                    }
                    viewModel.SelectedEvent = selectedEvent;

                    if (selectedEvent != null)
                    {
                        var allTicketTypes = await _context.HangVe
                            .Where(h => h.MaSuKien == eventId.Value)
                            .ToListAsync();

                        bool isEventOpen = selectedEvent.TrangThai == "Mở bán";

                        var sodo = await _context.V_SoDoGheDatVe
                            .Where(s => s.MaSuKien == eventId.Value)
                            .OrderBy(s => s.TenKhuVuc).ThenBy(s => s.HangGhe).ThenBy(s => s.SoGhe)
                            .ToListAsync();

                        if (sodo.Count > 0)
                        {
                            var groups = sodo.GroupBy(s => new { s.MaKhuVuc, s.TenKhuVuc, s.MoTaKhuVuc }).ToList();
                            foreach (var group in groups)
                            {
                                var first = group.FirstOrDefault();
                                int areaId = group.Key.MaKhuVuc;

                                var validTicketTypes = allTicketTypes
                                    .Where(t => t.MaKhuVuc == areaId && t.SoLuongDaBan < t.SoLuongGioiHan)
                                    .ToList();

                                var activeTicketType = validTicketTypes
                                    .Where(t => (!t.ThoiGianMoBan.HasValue || t.ThoiGianMoBan.Value <= now) &&
                                                (!t.ThoiGianKetThucBan.HasValue || t.ThoiGianKetThucBan.Value >= now))
                                    .OrderBy(t => t.GiaVe)
                                    .FirstOrDefault();

                                if (activeTicketType == null)
                                {
                                    activeTicketType = validTicketTypes.OrderBy(t => t.GiaVe).FirstOrDefault();
                                }

                                if (activeTicketType == null)
                                {
                                    activeTicketType = allTicketTypes
                                        .Where(t => (t.MaKhuVuc == null || t.MaKhuVuc == areaId) && t.SoLuongDaBan < t.SoLuongGioiHan)
                                        .OrderBy(t => t.GiaVe)
                                        .FirstOrDefault();
                                }

                                var areaVm = new SeatAreaBookingViewModel
                                {
                                    MaKhuVuc = areaId,
                                    TenKhuVuc = group.Key.TenKhuVuc,
                                    MoTa = group.Key.MoTaKhuVuc,
                                    TongSoGhe = group.Count(),
                                    SoGheTrong = group.Count(s => s.TrangThaiGhe == "Trống"),
                                    SoGheDaDat = group.Count(s => s.TrangThaiGhe == "Đã đặt"),
                                    SoGheKhoa = group.Count(s => s.TrangThaiGhe == "Khóa"),
                                    MaHangVe = activeTicketType?.MaHangVe ?? first?.MaHangVe,
                                    TenHangVe = activeTicketType?.TenHangVe ?? first?.TenHangVe ?? "Khu vực này chưa có hạng vé",
                                    GiaVe = activeTicketType?.GiaVe ?? first?.GiaVe,
                                    SoLuongConLai = activeTicketType != null ? (activeTicketType.SoLuongGioiHan - activeTicketType.SoLuongDaBan) : (first?.SoLuongConLai ?? 0)
                                };

                                foreach (var seat in group)
                                {
                                    bool coTheDat = isEventOpen && seat.TrangThaiGhe == "Trống" && areaVm.MaHangVe.HasValue && !string.IsNullOrEmpty(areaVm.TenHangVe) && areaVm.SoLuongConLai > 0;
                                    areaVm.Seats.Add(new SeatItemViewModel
                                    {
                                        MaGhe = seat.MaGhe,
                                        SoGhe = seat.SoGhe,
                                        TrangThaiGhe = seat.TrangThaiGhe,
                                        MaHangVe = areaVm.MaHangVe,
                                        TenHangVe = areaVm.TenHangVe,
                                        GiaVe = areaVm.GiaVe,
                                        CoTheDat = coTheDat
                                    });
                                }
                                viewModel.Areas.Add(areaVm);
                            }
                        }
                        else
                        {
                            // Load danh sách khu vực ghế của sự kiện
                            var areas = await _context.KhuVucGhe
                                .Where(a => a.MaSuKien == eventId.Value)
                                .OrderBy(a => a.TenKhuVuc)
                                .ToListAsync();

                            var areaIds = areas.Select(a => a.MaKhuVuc).ToList();
                            var allSeats = await _context.Ghe
                                .Where(g => areaIds.Contains(g.MaKhuVuc))
                                .OrderBy(g => g.HangGhe).ThenBy(g => g.SoGhe)
                                .ToListAsync();

                            foreach (var area in areas)
                            {
                                var areaSeats = allSeats.Where(s => s.MaKhuVuc == area.MaKhuVuc).ToList();
                                var validTicketTypes = allTicketTypes
                                    .Where(t => t.MaKhuVuc == area.MaKhuVuc && t.SoLuongDaBan < t.SoLuongGioiHan)
                                    .ToList();

                                var activeTicketType = validTicketTypes
                                    .Where(t => (!t.ThoiGianMoBan.HasValue || t.ThoiGianMoBan.Value <= now) &&
                                                (!t.ThoiGianKetThucBan.HasValue || t.ThoiGianKetThucBan.Value >= now))
                                    .OrderBy(t => t.GiaVe)
                                    .FirstOrDefault();

                                if (activeTicketType == null)
                                {
                                    activeTicketType = validTicketTypes.OrderBy(t => t.GiaVe).FirstOrDefault();
                                }

                                if (activeTicketType == null)
                                {
                                    activeTicketType = allTicketTypes
                                        .Where(t => (t.MaKhuVuc == null || t.MaKhuVuc == area.MaKhuVuc) && t.SoLuongDaBan < t.SoLuongGioiHan)
                                        .OrderBy(t => t.GiaVe)
                                        .FirstOrDefault();
                                }

                                var areaVm = new SeatAreaBookingViewModel
                                {
                                    MaKhuVuc = area.MaKhuVuc,
                                    TenKhuVuc = area.TenKhuVuc,
                                    MoTa = area.MoTa,
                                    TongSoGhe = area.SoLuongGhe,
                                    SoGheTrong = areaSeats.Count(s => s.TrangThaiGhe == "Trống"),
                                    SoGheDaDat = areaSeats.Count(s => s.TrangThaiGhe == "Đã đặt"),
                                    SoGheKhoa = areaSeats.Count(s => s.TrangThaiGhe == "Khóa"),
                                    MaHangVe = activeTicketType?.MaHangVe,
                                    TenHangVe = activeTicketType?.TenHangVe ?? "Khu vực này chưa có hạng vé",
                                    GiaVe = activeTicketType?.GiaVe,
                                    SoLuongConLai = activeTicketType != null ? (activeTicketType.SoLuongGioiHan - activeTicketType.SoLuongDaBan) : 0
                                };

                                foreach (var seat in areaSeats)
                                {
                                    bool coTheDat = isEventOpen && seat.TrangThaiGhe == "Trống" && activeTicketType != null && areaVm.SoLuongConLai > 0;
                                    areaVm.Seats.Add(new SeatItemViewModel
                                    {
                                        MaGhe = seat.MaGhe,
                                        SoGhe = seat.SoGhe,
                                        TrangThaiGhe = seat.TrangThaiGhe,
                                        MaHangVe = activeTicketType?.MaHangVe,
                                        TenHangVe = activeTicketType?.TenHangVe ?? "Khu vực này chưa có hạng vé",
                                        GiaVe = activeTicketType?.GiaVe,
                                        CoTheDat = coTheDat
                                    });
                                }

                                viewModel.Areas.Add(areaVm);
                            }
                        }

                        viewModel.Areas = viewModel.Areas
                            .OrderBy(a =>
                                a.TenKhuVuc.Contains("VIP") ? 1 :
                                a.TenKhuVuc.Contains("Couple") || a.TenKhuVuc.Contains("Sofa") ? 2 :
                                a.TenKhuVuc.Contains("Standard") || a.TenKhuVuc.Contains("Thường") ? 3 :
                                4)
                            .ToList();
                    }
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error in BookingController.Index: {Msg}", msg);
                TempData["Error"] = msg;
                return View(new BookingSeatViewModel());
            }
        }

        // POST: /Booking/BookSeat
        [HttpPost]
        public async Task<IActionResult> BookSeat(int eventId, int seatId)
        {
            var customerId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");

            if (!customerId.HasValue || role != "Khách hàng")
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập tài khoản Khách hàng để đặt vé." });
            }

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC SP_DatVeTheoGhe @p0, @p1, @p2, @p3",
                    customerId.Value,
                    eventId,
                    seatId,
                    "Thanh toán mô phỏng"
                );

                return Json(new
                {
                    success = true,
                    message = "Đặt vé thành công. Vé QR đã được phát hành.",
                    redirectUrl = Url.Action("MyTickets", "Tickets")
                });
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error in BookSeat: {Detail}", detail);
                return Json(new { success = false, message = detail });
            }
        }
    }
}
