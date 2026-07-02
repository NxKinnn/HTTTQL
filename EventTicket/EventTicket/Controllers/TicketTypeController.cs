using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class TicketTypeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<TicketTypeController> _logger;

        public TicketTypeController(AppDbContext context, ILogger<TicketTypeController> logger)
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

        private async Task<List<int>> GetAllowedEventIdsAsync(int userId, string role)
        {
            if (role == "Quản trị viên") return await _context.SuKien.Select(e => e.MaSuKien).ToListAsync();
            return await _context.SuKien.Where(e => e.MaDonViToChuc == userId).Select(e => e.MaSuKien).ToListAsync();
        }

        // List ticket types
        public async Task<IActionResult> Index(int eventId = 0)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                if (userId == 0) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "TicketType") });
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                IQueryable<HangVe> query = _context.HangVe.Include(h => h.MaSuKienNavigation).Where(h => allowedIds.Contains(h.MaSuKien));

                if (eventId > 0 && allowedIds.Contains(eventId))
                {
                    query = query.Where(h => h.MaSuKien == eventId);
                }

                var ticketTypes = await query
                    .OrderBy(h => h.GiaVe)
                    .ToListAsync();

                var events = await _context.SuKien.Where(e => allowedIds.Contains(e.MaSuKien)).ToListAsync();

                var viewModel = new TicketTypeIndexViewModel
                {
                    TicketTypes = ticketTypes,
                    Events = events,
                    SelectedEventId = eventId
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TicketTypeController.Index");
                return View(new TicketTypeIndexViewModel());
            }
        }

        // Create ticket type form
        public async Task<IActionResult> Create(int eventId = 0)
        {
            if (!IsAuthorized(out int userId, out string role)) return RedirectToAction("AccessDenied", "Account");

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                ViewBag.Events = await _context.SuKien.Where(e => allowedIds.Contains(e.MaSuKien)).ToListAsync();
                ViewBag.SelectedEventId = eventId;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TicketTypeController.Create");
                ViewBag.Events = new List<SuKien>();
                return View();
            }
        }

        // Create ticket type
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HangVe model)
        {
            if (!IsAuthorized(out int userId, out string role)) return RedirectToAction("AccessDenied", "Account");

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                if (!allowedIds.Contains(model.MaSuKien)) return RedirectToAction("AccessDenied", "Account");

                model.SoLuongDaBan = 0;

                _context.HangVe.Add(model);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { eventId = model.MaSuKien });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating ticket type");
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                ViewBag.Events = await _context.SuKien.Where(e => allowedIds.Contains(e.MaSuKien)).ToListAsync();
                return View(model);
            }
        }

        // Edit ticket type form
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsAuthorized(out int userId, out string role)) return RedirectToAction("AccessDenied", "Account");

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var ticketType = await _context.HangVe
                    .Include(h => h.MaSuKienNavigation)
                    .FirstOrDefaultAsync(h => h.MaHangVe == id);
                if (ticketType == null)
                    return NotFound();

                if (!allowedIds.Contains(ticketType.MaSuKien)) return RedirectToAction("AccessDenied", "Account");

                ViewBag.Events = await _context.SuKien.Where(e => allowedIds.Contains(e.MaSuKien)).ToListAsync();
                return View(ticketType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TicketTypeController.Edit");
                return NotFound();
            }
        }

        // Edit ticket type
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, HangVe model)
        {
            if (!IsAuthorized(out int userId, out string role)) return RedirectToAction("AccessDenied", "Account");

            try
            {
                if (id != model.MaHangVe)
                    return NotFound();

                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var ticketType = await _context.HangVe.FindAsync(id);
                if (ticketType == null)
                    return NotFound();

                if (!allowedIds.Contains(ticketType.MaSuKien) || !allowedIds.Contains(model.MaSuKien)) return RedirectToAction("AccessDenied", "Account");

                ticketType.TenHangVe = model.TenHangVe;
                ticketType.GiaVe = model.GiaVe;
                ticketType.SoLuongGioiHan = model.SoLuongGioiHan;
                ticketType.ThoiGianMoBan = model.ThoiGianMoBan;
                ticketType.ThoiGianKetThucBan = model.ThoiGianKetThucBan;
                ticketType.MoTa = model.MoTa;

                _context.HangVe.Update(ticketType);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { eventId = ticketType.MaSuKien });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing ticket type");
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                ViewBag.Events = await _context.SuKien.Where(e => allowedIds.Contains(e.MaSuKien)).ToListAsync();
                return View(model);
            }
        }

        // Delete ticket type
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });
            }

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var ticketType = await _context.HangVe.FindAsync(id);
                if (ticketType == null)
                    return Json(new { success = false, message = "Hạng vé không tồn tại" });

                if (!allowedIds.Contains(ticketType.MaSuKien))
                    return Json(new { success = false, message = "Hạng vé này không thuộc sự kiện của bạn" });

                _context.HangVe.Remove(ticketType);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Hạng vé đã được xóa" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting ticket type");
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
