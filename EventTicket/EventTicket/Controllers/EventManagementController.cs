using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class EventManagementController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<EventManagementController> _logger;

        public EventManagementController(AppDbContext context, ILogger<EventManagementController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private bool IsAuthorized(out int userId, out string role)
        {
            userId = HttpContext.Session.GetInt32("MaTaiKhoan") ?? 0;
            role = HttpContext.Session.GetString("TenVaiTro") ?? "";
            return userId > 0 && (role == "Đơn vị tổ chức" || role == "Quản trị viên");
        }

        // List events
        public async Task<IActionResult> Index()
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                if (userId == 0) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "EventManagement") });
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                IQueryable<SuKien> query = _context.SuKien.Include(e => e.MaDiaDiemNavigation);

                // Organizer only sees their events, admin sees all
                if (role == "Đơn vị tổ chức")
                {
                    query = query.Where(e => e.MaDonViToChuc == userId);
                }

                var events = await query
                    .OrderByDescending(e => e.ThoiGianBatDau)
                    .ToListAsync();

                return View(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EventManagementController.Index");
                return View(new List<SuKien>());
            }
        }

        // Create event form
        public async Task<IActionResult> Create()
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                ViewBag.Locations = await _context.DiaDiem.ToListAsync();
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EventManagementController.Create");
                ViewBag.Locations = new List<DiaDiem>();
                return View();
            }
        }

        // Create event
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SuKien model, int SoGheVip = 10, int SoGheCouple = 10, int SoGheStandard = 20, decimal GiaVip = 500000, decimal GiaCouple = 600000, decimal GiaEarlyBird = 200000, decimal GiaStandard = 300000)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                bool duplicateExists = await _context.SuKien.AnyAsync(e => e.MaDonViToChuc == userId && e.TenSuKien == model.TenSuKien && e.ThoiGianBatDau == model.ThoiGianBatDau);
                if (duplicateExists)
                {
                    TempData["Error"] = "Sự kiện này đã tồn tại, vui lòng kiểm tra lại.";
                    ViewBag.Locations = await _context.DiaDiem.ToListAsync();
                    return View(model);
                }

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    model.MaDonViToChuc = userId;
                    model.TrangThai = "Mở bán";
                    model.NgayTao = DateTime.Now;

                    _context.SuKien.Add(model);
                    await _context.SaveChangesAsync();

                    // Create zones
                    var vipZone = new KhuVucGhe { MaSuKien = model.MaSuKien, TenKhuVuc = "Khu VIP", MoTa = "Khu vực ghế VIP", SoLuongGhe = SoGheVip };
                    var coupleZone = new KhuVucGhe { MaSuKien = model.MaSuKien, TenKhuVuc = "Khu Couple", MoTa = "Khu vực ghế đôi / sofa", SoLuongGhe = SoGheCouple };
                    var standardZone = new KhuVucGhe { MaSuKien = model.MaSuKien, TenKhuVuc = "Khu Standard", MoTa = "Khu vực ghế tiêu chuẩn", SoLuongGhe = SoGheStandard };
                    _context.KhuVucGhe.AddRange(vipZone, coupleZone, standardZone);
                    await _context.SaveChangesAsync();

                    // Create VIP seats
                    var seats = new List<Ghe>();
                    for (int i = 1; i <= SoGheVip; i++)
                    {
                        var soGhe = $"A{i:D2}";
                        seats.Add(new Ghe { MaKhuVuc = vipZone.MaKhuVuc, SoGhe = soGhe, HangGhe = "A", TrangThaiGhe = "Trống" });
                    }
                    // Create Couple seats
                    for (int i = 1; i <= SoGheCouple; i++)
                    {
                        var soGhe = $"C{i:D2}";
                        seats.Add(new Ghe { MaKhuVuc = coupleZone.MaKhuVuc, SoGhe = soGhe, HangGhe = "C", TrangThaiGhe = "Trống" });
                    }
                    // Create Standard seats
                    for (int i = 1; i <= SoGheStandard; i++)
                    {
                        var soGhe = $"B{i:D2}";
                        seats.Add(new Ghe { MaKhuVuc = standardZone.MaKhuVuc, SoGhe = soGhe, HangGhe = "B", TrangThaiGhe = "Trống" });
                    }
                    _context.Ghe.AddRange(seats);

                    // Create Ticket Types
                    var earlyBirdEnd = model.ThoiGianBatDau.AddDays(-7);
                    if (earlyBirdEnd <= DateTime.Now)
                    {
                        earlyBirdEnd = model.ThoiGianBatDau.AddDays(-1);
                        if (earlyBirdEnd <= DateTime.Now) earlyBirdEnd = model.ThoiGianBatDau;
                    }

                    var vipTicket = new HangVe
                    {
                        MaSuKien = model.MaSuKien,
                        MaKhuVuc = vipZone.MaKhuVuc,
                        TenHangVe = "VIP",
                        GiaVe = GiaVip,
                        SoLuongGioiHan = SoGheVip,
                        SoLuongDaBan = 0,
                        ThoiGianMoBan = DateTime.Now,
                        ThoiGianKetThucBan = model.ThoiGianKetThuc
                    };
                    var coupleTicket = new HangVe
                    {
                        MaSuKien = model.MaSuKien,
                        MaKhuVuc = coupleZone.MaKhuVuc,
                        TenHangVe = "Couple",
                        GiaVe = GiaCouple,
                        SoLuongGioiHan = SoGheCouple,
                        SoLuongDaBan = 0,
                        ThoiGianMoBan = DateTime.Now,
                        ThoiGianKetThucBan = model.ThoiGianKetThuc
                    };
                    var earlyBirdTicket = new HangVe
                    {
                        MaSuKien = model.MaSuKien,
                        MaKhuVuc = standardZone.MaKhuVuc,
                        TenHangVe = "Early Bird",
                        GiaVe = GiaEarlyBird,
                        SoLuongGioiHan = SoGheStandard,
                        SoLuongDaBan = 0,
                        ThoiGianMoBan = DateTime.Now,
                        ThoiGianKetThucBan = earlyBirdEnd
                    };
                    var standardTicket = new HangVe
                    {
                        MaSuKien = model.MaSuKien,
                        MaKhuVuc = standardZone.MaKhuVuc,
                        TenHangVe = "Standard",
                        GiaVe = GiaStandard,
                        SoLuongGioiHan = SoGheStandard,
                        SoLuongDaBan = 0,
                        ThoiGianMoBan = DateTime.Now,
                        ThoiGianKetThucBan = model.ThoiGianKetThuc
                    };
                    _context.HangVe.AddRange(vipTicket, coupleTicket, earlyBirdTicket, standardTicket);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                TempData["Success"] = "Tạo sự kiện và cấu hình sơ đồ ghế, hạng vé thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error creating event: {Msg}", msg);
                TempData["Error"] = msg;
                ViewBag.Locations = await _context.DiaDiem.ToListAsync();
                return View(model);
            }
        }

        // Edit event form
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var @event = await _context.SuKien.FindAsync(id);
                if (@event == null)
                    return NotFound();

                if (role == "Đơn vị tổ chức" && @event.MaDonViToChuc != userId)
                {
                    return RedirectToAction("AccessDenied", "Account");
                }

                ViewBag.Locations = await _context.DiaDiem.ToListAsync();
                return View(@event);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EventManagementController.Edit");
                return NotFound();
            }
        }

        // Edit event
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SuKien model)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                if (id != model.MaSuKien)
                    return NotFound();

                var @event = await _context.SuKien.FindAsync(id);
                if (@event == null)
                    return NotFound();

                if (role == "Đơn vị tổ chức" && @event.MaDonViToChuc != userId)
                {
                    return RedirectToAction("AccessDenied", "Account");
                }

                @event.TenSuKien = model.TenSuKien;
                @event.MoTa = model.MoTa;
                @event.MaDiaDiem = model.MaDiaDiem;
                @event.ThoiGianBatDau = model.ThoiGianBatDau;
                @event.ThoiGianKetThuc = model.ThoiGianKetThuc;
                @event.TrangThai = model.TrangThai;

                _context.SuKien.Update(@event);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Cập nhật sự kiện thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error editing event: {Msg}", msg);
                TempData["Error"] = msg;
                ViewBag.Locations = await _context.DiaDiem.ToListAsync();
                return View(model);
            }
        }

        // Delete event
        [HttpPost]
        public async Task<IActionResult> Delete(int id, bool forceDelete = false)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var @event = await _context.SuKien.FindAsync(id);
                if (@event == null)
                    return Json(new { success = false, message = "Sự kiện không tồn tại" });

                if (role == "Đơn vị tổ chức" && @event.MaDonViToChuc != userId)
                {
                    return Json(new { success = false, message = "Sự kiện này không thuộc quyền quản lý của bạn" });
                }

                var orders = await _context.DonHang.Where(d => d.MaSuKien == id).ToListAsync();
                if (orders.Any() && !forceDelete)
                {
                    return Json(new { success = false, requireForceConfirm = true, message = "Sự kiện này đã có đơn hàng/vé/thanh toán. Xóa hẳn sẽ xóa toàn bộ dữ liệu liên quan. Bạn chắc chắn muốn xóa?" });
                }

                if (orders.Any())
                {
                    var orderIds = orders.Select(o => o.MaDonHang).ToList();
                    var tickets = await _context.Ve.Where(v => orderIds.Contains(v.MaDonHang)).ToListAsync();
                    var ticketIds = tickets.Select(t => t.MaVe).ToList();

                    var checkins = await _context.SoatVe.Where(s => s.MaVe.HasValue && ticketIds.Contains(s.MaVe.Value)).ToListAsync();
                    _context.SoatVe.RemoveRange(checkins);

                    _context.Ve.RemoveRange(tickets);

                    var payments = await _context.ThanhToan.Where(t => orderIds.Contains(t.MaDonHang)).ToListAsync();
                    _context.ThanhToan.RemoveRange(payments);

                    var orderDetails = await _context.ChiTietDonHang.Where(c => orderIds.Contains(c.MaDonHang)).ToListAsync();
                    _context.ChiTietDonHang.RemoveRange(orderDetails);

                    _context.DonHang.RemoveRange(orders);
                }

                var zones = await _context.KhuVucGhe.Where(k => k.MaSuKien == id).ToListAsync();
                var zoneIds = zones.Select(z => z.MaKhuVuc).ToList();
                var seats = await _context.Ghe.Where(g => zoneIds.Contains(g.MaKhuVuc)).ToListAsync();
                _context.Ghe.RemoveRange(seats);

                var ticketTypes = await _context.HangVe.Where(h => h.MaSuKien == id).ToListAsync();
                _context.HangVe.RemoveRange(ticketTypes);

                _context.KhuVucGhe.RemoveRange(zones);

                var interests = await _context.LuotQuantamSuKien.Where(l => l.MaSuKien == id).ToListAsync();
                _context.LuotQuantamSuKien.RemoveRange(interests);

                _context.SuKien.Remove(@event);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Sự kiện đã được xóa hoàn toàn" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var msg = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error deleting event: {Msg}", msg);
                return Json(new { success = false, message = msg });
            }
        }
    }
}
