using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class CheckInController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<CheckInController> _logger;

        public CheckInController(AppDbContext context, ILogger<CheckInController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // QR code scanner page
        public IActionResult Index()
        {
            var staffId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!staffId.HasValue || (role != "Nhân viên soát vé" && role != "Quản trị viên"))
            {
                if (!staffId.HasValue)
                    return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "CheckIn") });
                return RedirectToAction("AccessDenied", "Account");
            }

            return View();
        }

        // Verify QR code
        [HttpPost]
        public async Task<IActionResult> VerifyQRCode(string qrCode)
        {
            var staffId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!staffId.HasValue || (role != "Nhân viên soát vé" && role != "Quản trị viên"))
            {
                return Json(new { success = false, message = "Bạn không có quyền soát vé", status = "error" });
            }

            try
            {
                if (string.IsNullOrWhiteSpace(qrCode))
                    return Json(new { success = false, message = "Vui lòng nhập mã QR", status = "empty" });

                var trimmedQR = qrCode.Trim();

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC SP_SoatVeBangQR @p0, @p1",
                    trimmedQR,
                    staffId.Value
                );

                var ticket = await _context.Ve
                    .Include(v => v.MaHangVeNavigation)
                        .ThenInclude(h => h!.MaSuKienNavigation)
                    .FirstOrDefaultAsync(v => v.MaQR == trimmedQR);

                return Json(new
                {
                    success = true,
                    message = "Vé hợp lệ - Cho phép vào cửa",
                    status = "valid",
                    eventName = ticket?.MaHangVeNavigation?.MaSuKienNavigation?.TenSuKien ?? "N/A",
                    ticketType = ticket?.MaHangVeNavigation?.TenHangVe ?? "N/A"
                });
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException?.Message ?? ex.Message;
                _logger.LogWarning("QR Verify failed: {Detail}", detail);

                string status = "invalid";
                if (detail.Contains("sử dụng", StringComparison.OrdinalIgnoreCase)) status = "used";
                else if (detail.Contains("hủy", StringComparison.OrdinalIgnoreCase)) status = "cancelled";

                return Json(new
                {
                    success = false,
                    message = detail,
                    status = status
                });
            }
        }

        // Get recent check-ins
        [HttpGet]
        public async Task<IActionResult> GetRecentCheckIns(int count = 10)
        {
            var staffId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!staffId.HasValue || (role != "Nhân viên soát vé" && role != "Quản trị viên"))
            {
                return Unauthorized();
            }

            try
            {
                var query = _context.SoatVe
                    .Include(s => s.MaVeNavigation)
                        .ThenInclude(v => v!.MaHangVeNavigation)
                            .ThenInclude(h => h!.MaSuKienNavigation)
                    .AsQueryable();

                if (role == "Nhân viên soát vé")
                {
                    query = query.Where(s => s.MaNhanVien == staffId.Value);
                }

                var checkIns = await query
                    .OrderByDescending(s => s.ThoiGianQuet)
                    .Take(count)
                    .Select(s => new
                    {
                        s.MaSoatVe,
                        MaQR = s.MaQRQuet,
                        EventName = s.MaVeNavigation != null && s.MaVeNavigation.MaHangVeNavigation != null && s.MaVeNavigation.MaHangVeNavigation.MaSuKienNavigation != null
                            ? s.MaVeNavigation.MaHangVeNavigation.MaSuKienNavigation.TenSuKien
                            : "N/A",
                        TicketType = s.MaVeNavigation != null && s.MaVeNavigation.MaHangVeNavigation != null
                            ? s.MaVeNavigation.MaHangVeNavigation.TenHangVe
                            : "N/A",
                        CheckInTime = s.ThoiGianQuet.ToString("dd/MM/yyyy HH:mm:ss"),
                        Result = s.KetQua,
                        s.GhiChu
                    })
                    .ToListAsync();

                return Json(checkIns);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent check-ins");
                return Json(new List<object>());
            }
        }
    }
}
