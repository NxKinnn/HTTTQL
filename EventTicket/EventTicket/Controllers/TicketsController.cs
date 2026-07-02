using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;
using EventTicket.Helpers;
using QRCoder;

namespace EventTicket.Controllers
{
    public class TicketsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<TicketsController> _logger;

        public TicketsController(AppDbContext context, ILogger<TicketsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // My tickets list
        public async Task<IActionResult> MyTickets()
        {
            var customerId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!customerId.HasValue || role != "Khách hàng")
            {
                if (!customerId.HasValue)
                    return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("MyTickets", "Tickets") });
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var tickets = await _context.V_VeCuaKhachHang
                    .Where(v => v.MaKhachHang == customerId.Value)
                    .OrderByDescending(v => v.NgayPhatHanh)
                    .ToListAsync();

                var suKiens = await _context.SuKien
                    .Include(s => s.MaDiaDiemNavigation)
                    .ToDictionaryAsync(s => s.MaSuKien);

                foreach (var item in tickets)
                {
                    if (suKiens.TryGetValue(item.MaSuKien, out var sk))
                    {
                        item.ThoiGianBatDau = sk.ThoiGianBatDau;
                        item.TenDiaDiem = sk.MaDiaDiemNavigation?.TenDiaDiem ?? "";
                        item.DiaChi = sk.MaDiaDiemNavigation?.DiaChi ?? "";
                    }
                    item.QrImageBase64 = QrCodeHelper.GenerateQrBase64(item.MaQR);
                }

                return View(tickets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TicketsController.MyTickets");
                return View(new List<VeCuaKhachHang>());
            }
        }

        // Generate QR code as image
        [HttpGet]
        public IActionResult GenerateQRCode(string qrData)
        {
            var customerId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (role == "Khách hàng" && customerId.HasValue)
            {
                var ownsTicket = _context.Ve.Include(v => v.MaDonHangNavigation).Any(v => v.MaQR == qrData && v.MaDonHangNavigation!.MaKhachHang == customerId.Value);
                if (!ownsTicket) return Unauthorized();
            }

            try
            {
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                {
                    QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q);
                    using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
                    {
                        byte[] qrCodeImage = qrCode.GetGraphic(20);
                        return File(qrCodeImage, "image/png");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating QR code");
                return NotFound();
            }
        }

        // Ticket details
        public async Task<IActionResult> Details(int id)
        {
            var customerId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!customerId.HasValue || (role != "Khách hàng" && role != "Quản trị viên"))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var ticket = await _context.V_VeCuaKhachHang.FirstOrDefaultAsync(v => v.MaVe == id);

                if (ticket == null)
                    return NotFound();

                if (role == "Khách hàng" && ticket.MaKhachHang != customerId.Value)
                {
                    return RedirectToAction("AccessDenied", "Account");
                }

                var sk = await _context.SuKien.Include(s => s.MaDiaDiemNavigation).FirstOrDefaultAsync(s => s.MaSuKien == ticket.MaSuKien);
                if (sk != null)
                {
                    ticket.ThoiGianBatDau = sk.ThoiGianBatDau;
                    ticket.TenDiaDiem = sk.MaDiaDiemNavigation?.TenDiaDiem ?? "";
                    ticket.DiaChi = sk.MaDiaDiemNavigation?.DiaChi ?? "";
                }
                ticket.QrImageBase64 = QrCodeHelper.GenerateQrBase64(ticket.MaQR);

                return View(ticket);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error in TicketsController.Details: {Msg}", msg);
                TempData["Error"] = msg;
                return RedirectToAction(nameof(MyTickets));
            }
        }

        // Cancel ticket
        [HttpPost]
        public async Task<IActionResult> CancelTicket(int id)
        {
            var customerId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!customerId.HasValue || role != "Khách hàng")
            {
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var ticket = await _context.Ve
                    .Include(v => v.MaDonHangNavigation)
                    .FirstOrDefaultAsync(v => v.MaVe == id);

                if (ticket == null)
                    return Json(new { success = false, message = "Vé không tồn tại" });

                if (ticket.MaDonHangNavigation?.MaKhachHang != customerId.Value)
                    return Json(new { success = false, message = "Vé này không thuộc sở hữu của bạn" });

                if (ticket.TrangThaiVe != "Chưa sử dụng")
                    return Json(new { success = false, message = "Chỉ có thể hủy vé chưa sử dụng" });

                ticket.TrangThaiVe = "Đã hủy";

                // Reduce ticket count
                var ticketType = await _context.HangVe.FindAsync(ticket.MaHangVe);
                if (ticketType != null)
                {
                    ticketType.SoLuongDaBan--;
                }

                // Free up the seat if one was assigned
                if (ticket.MaGhe.HasValue)
                {
                    var seat = await _context.Ghe.FindAsync(ticket.MaGhe.Value);
                    if (seat != null)
                    {
                        seat.TrangThaiGhe = "Trống";
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Vé đã được hủy thành công" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var msg = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error canceling ticket: {Msg}", msg);
                return Json(new { success = false, message = msg });
            }
        }
    }
}
