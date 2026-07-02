using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class SeatController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<SeatController> _logger;

        public SeatController(AppDbContext context, ILogger<SeatController> logger)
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

        // Seating chart for event
        public async Task<IActionResult> Index(int eventId = 0)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                if (userId == 0) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Seat") });
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var events = await _context.SuKien.Where(e => allowedIds.Contains(e.MaSuKien)).OrderByDescending(e => e.ThoiGianBatDau).ToListAsync();
                ViewBag.Events = events;
                ViewBag.SelectedEventId = eventId;

                if (eventId == 0 || !allowedIds.Contains(eventId))
                {
                    return View(new SeatMapViewModel());
                }

                var @event = await _context.SuKien.FindAsync(eventId);
                if (@event == null)
                    return View(new SeatMapViewModel());

                var areas = await _context.KhuVucGhe
                    .Where(k => k.MaSuKien == eventId)
                    .ToListAsync();

                areas = areas
                    .OrderBy(a =>
                        a.TenKhuVuc.Contains("VIP") ? 1 :
                        a.TenKhuVuc.Contains("Couple") || a.TenKhuVuc.Contains("Sofa") ? 2 :
                        a.TenKhuVuc.Contains("Standard") || a.TenKhuVuc.Contains("Thường") ? 3 :
                        4)
                    .ToList();

                ViewBag.TicketTypes = await _context.HangVe.Where(h => h.MaSuKien == eventId).ToListAsync();

                var viewModel = new SeatMapViewModel
                {
                    MaSuKien = eventId,
                    SuKien = @event,
                    Areas = areas,
                    SeatsByArea = new Dictionary<int, List<Ghe>>()
                };

                foreach (var area in areas)
                {
                    var seats = await _context.Ghe
                        .Where(g => g.MaKhuVuc == area.MaKhuVuc)
                        .OrderBy(g => g.HangGhe).ThenBy(g => g.SoGhe)
                        .ToListAsync();

                    viewModel.SeatsByArea[area.MaKhuVuc] = seats;
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SeatController.Index");
                return View(new SeatMapViewModel());
            }
        }

        // Get seats for area as grid
        [HttpGet]
        public async Task<IActionResult> GetSeatGrid(int areaId)
        {
            if (!IsAuthorized(out int userId, out string role)) return Unauthorized();

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var area = await _context.KhuVucGhe.FindAsync(areaId);
                if (area == null || !allowedIds.Contains(area.MaSuKien)) return Unauthorized();

                var seats = await _context.Ghe
                    .Where(g => g.MaKhuVuc == areaId)
                    .OrderBy(g => g.HangGhe).ThenBy(g => g.SoGhe)
                    .Select(g => new
                    {
                        g.MaGhe,
                        g.SoGhe,
                        g.HangGhe,
                        g.TrangThaiGhe
                    })
                    .ToListAsync();

                return Json(seats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetSeatGrid");
                return Json(new { error = ex.Message });
            }
        }

        // Update seat status
        [HttpPost]
        public async Task<IActionResult> UpdateSeatStatus(int seatId, string status)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });
            }

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var seat = await _context.Ghe.Include(g => g.KhuVucGheNavigation).FirstOrDefaultAsync(g => g.MaGhe == seatId);
                if (seat == null)
                    return Json(new { success = false, message = "Ghế không tồn tại" });

                if (seat.KhuVucGheNavigation == null || !allowedIds.Contains(seat.KhuVucGheNavigation.MaSuKien))
                    return Json(new { success = false, message = "Ghế này không thuộc sự kiện của bạn" });

                var validStatuses = new[] { "Trống", "Đã đặt", "Khóa" };
                if (!validStatuses.Contains(status))
                    return Json(new { success = false, message = "Trạng thái không hợp lệ" });

                seat.TrangThaiGhe = status;
                _context.Ghe.Update(seat);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating seat status");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Add seat zone
        [HttpPost]
        public async Task<IActionResult> AddZone(int eventId, string tenKhuVuc, string? moTa, int soLuongGhe, string? tienToGhe, decimal giaVe = 300000, string? tenHangVe = null)
        {
            if (!IsAuthorized(out int userId, out string role))
            {
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });
            }

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                if (!allowedIds.Contains(eventId)) return Json(new { success = false, message = "Sự kiện không thuộc quyền quản lý của bạn" });

                var zone = new KhuVucGhe
                {
                    MaSuKien = eventId,
                    TenKhuVuc = tenKhuVuc,
                    MoTa = moTa,
                    SoLuongGhe = soLuongGhe
                };

                _context.KhuVucGhe.Add(zone);
                await _context.SaveChangesAsync();

                string prefix = !string.IsNullOrWhiteSpace(tienToGhe) ? tienToGhe.Trim().ToUpper() :
                    (tenKhuVuc.Contains("VIP") ? "A" : tenKhuVuc.Contains("Couple") || tenKhuVuc.Contains("Sofa") ? "C" : "B");

                // Create seats for the zone
                for (int i = 1; i <= soLuongGhe; i++)
                {
                    string soGhe = $"{prefix}{i:D2}";
                    var seat = new Ghe
                    {
                        MaKhuVuc = zone.MaKhuVuc,
                        SoGhe = soGhe,
                        HangGhe = prefix,
                        TrangThaiGhe = "Trống"
                    };
                    _context.Ghe.Add(seat);
                }

                var evt = await _context.SuKien.FindAsync(eventId);
                var ticketType = new HangVe
                {
                    MaSuKien = eventId,
                    MaKhuVuc = zone.MaKhuVuc,
                    TenHangVe = !string.IsNullOrWhiteSpace(tenHangVe) ? tenHangVe : tenKhuVuc,
                    GiaVe = giaVe > 0 ? giaVe : 300000,
                    SoLuongGioiHan = soLuongGhe,
                    SoLuongDaBan = 0,
                    ThoiGianMoBan = DateTime.Now.AddDays(-1),
                    ThoiGianKetThucBan = evt?.ThoiGianKetThuc
                };
                _context.HangVe.Add(ticketType);

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Đã thêm khu vực \"{tenKhuVuc}\" với {soLuongGhe} ghế và hạng vé tương ứng" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding zone");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Seat statistics
        [HttpGet]
        public async Task<IActionResult> GetStatistics(int eventId)
        {
            if (!IsAuthorized(out int userId, out string role)) return Unauthorized();

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                if (!allowedIds.Contains(eventId)) return Unauthorized();

                var areas = await _context.KhuVucGhe
                    .Where(k => k.MaSuKien == eventId)
                    .Select(k => k.MaKhuVuc)
                    .ToListAsync();

                var seats = await _context.Ghe
                    .Where(g => areas.Contains(g.MaKhuVuc))
                    .GroupBy(g => g.TrangThaiGhe)
                    .Select(g => new
                    {
                        status = g.Key,
                        count = g.Count()
                    })
                    .ToListAsync();

                var result = new
                {
                    totalSeats = seats.Sum(s => s.count),
                    empty = seats.FirstOrDefault(s => s.status == "Trống")?.count ?? 0,
                    booked = seats.FirstOrDefault(s => s.status == "Đã đặt")?.count ?? 0,
                    locked = seats.FirstOrDefault(s => s.status == "Khóa")?.count ?? 0
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetStatistics");
                return Json(new { error = ex.Message });
            }
        }

        // 1. Xóa từng ghế
        [HttpPost]
        public async Task<IActionResult> DeleteSeat(int id, int? seatId = null)
        {
            if (!IsAuthorized(out int userId, out string role))
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });

            int targetId = id > 0 ? id : (seatId ?? 0);
            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var seat = await _context.Ghe.Include(g => g.KhuVucGheNavigation).FirstOrDefaultAsync(g => g.MaGhe == targetId);
                if (seat == null)
                    return Json(new { success = false, message = "Ghế không tồn tại" });

                if (seat.KhuVucGheNavigation == null || !allowedIds.Contains(seat.KhuVucGheNavigation.MaSuKien))
                    return Json(new { success = false, message = "Ghế này không thuộc sự kiện của bạn" });

                if (seat.TrangThaiGhe == "Đã đặt")
                    return Json(new { success = false, message = "Ghế đã được đặt, không thể xóa." });

                bool hasVe = await _context.Ve.AnyAsync(v => v.MaGhe == targetId);
                bool hasCtdh = await _context.ChiTietDonHang.AnyAsync(c => c.MaGhe == targetId);
                if (hasVe || hasCtdh)
                    return Json(new { success = false, message = "Ghế này đã phát sinh vé/đơn hàng, không thể xóa. Bạn có thể khóa ghế thay thế." });

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    int areaId = seat.MaKhuVuc;
                    _context.Ghe.Remove(seat);
                    await _context.SaveChangesAsync();

                    var area = await _context.KhuVucGhe.FindAsync(areaId);
                    if (area != null && area.SoLuongGhe > 0)
                    {
                        area.SoLuongGhe -= 1;
                        _context.KhuVucGhe.Update(area);
                    }

                    var tickets = await _context.HangVe.Where(h => h.MaKhuVuc == areaId).ToListAsync();
                    foreach (var t in tickets)
                    {
                        if (t.SoLuongGioiHan > t.SoLuongDaBan)
                        {
                            t.SoLuongGioiHan -= 1;
                            _context.HangVe.Update(t);
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Json(new { success = true, message = $"Đã xóa ghế {seat.SoGhe} thành công" });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error deleting seat");
                return Json(new { success = false, message });
            }
        }

        // 2. Xóa khu vực / hàng ghế
        [HttpPost]
        public async Task<IActionResult> DeleteArea(int id, int? areaId = null)
        {
            if (!IsAuthorized(out int userId, out string role))
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });

            int targetId = id > 0 ? id : (areaId ?? 0);
            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var area = await _context.KhuVucGhe.FindAsync(targetId);
                if (area == null)
                    return Json(new { success = false, message = "Khu vực không tồn tại" });

                if (!allowedIds.Contains(area.MaSuKien))
                    return Json(new { success = false, message = "Khu vực này không thuộc sự kiện của bạn" });

                var seatIds = await _context.Ghe.Where(g => g.MaKhuVuc == targetId).Select(g => g.MaGhe).ToListAsync();

                bool hasBookedSeat = await _context.Ghe.AnyAsync(g => g.MaKhuVuc == targetId && g.TrangThaiGhe == "Đã đặt");
                bool hasVe = await _context.Ve.AnyAsync(v => v.MaGhe.HasValue && seatIds.Contains(v.MaGhe.Value));
                bool hasCtdh = await _context.ChiTietDonHang.AnyAsync(c => c.MaGhe.HasValue && seatIds.Contains(c.MaGhe.Value));
                bool hasSoldTicketType = await _context.HangVe.AnyAsync(h => h.MaKhuVuc == targetId && h.SoLuongDaBan > 0);

                if (hasBookedSeat || hasVe || hasCtdh || hasSoldTicketType)
                {
                    return Json(new { success = false, message = "Khu vực này đã phát sinh vé/đơn hàng, không thể xóa. Bạn có thể khóa toàn bộ khu vực thay thế." });
                }

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var seats = await _context.Ghe.Where(g => g.MaKhuVuc == targetId).ToListAsync();
                    _context.Ghe.RemoveRange(seats);

                    var ticketTypes = await _context.HangVe.Where(h => h.MaKhuVuc == targetId).ToListAsync();
                    _context.HangVe.RemoveRange(ticketTypes);

                    _context.KhuVucGhe.Remove(area);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Json(new { success = true, message = $"Đã xóa toàn bộ khu vực \"{area.TenKhuVuc}\" thành công" });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error deleting area");
                return Json(new { success = false, message });
            }
        }

        // 3. Khóa ghế
        [HttpPost]
        public async Task<IActionResult> LockSeat(int id, int? seatId = null)
        {
            int targetId = id > 0 ? id : (seatId ?? 0);
            return await ChangeSeatStatusInternal(targetId, "Khóa", "Trống", "Chỉ có thể khóa ghế đang ở trạng thái Trống.");
        }

        // 4. Mở khóa ghế
        [HttpPost]
        public async Task<IActionResult> UnlockSeat(int id, int? seatId = null)
        {
            int targetId = id > 0 ? id : (seatId ?? 0);
            return await ChangeSeatStatusInternal(targetId, "Trống", "Khóa", "Chỉ có thể mở khóa ghế đang ở trạng thái Khóa.");
        }

        // 5. Khóa toàn bộ khu
        [HttpPost]
        public async Task<IActionResult> LockArea(int id, int? areaId = null)
        {
            if (!IsAuthorized(out int userId, out string role))
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });

            int targetId = id > 0 ? id : (areaId ?? 0);
            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var area = await _context.KhuVucGhe.FindAsync(targetId);
                if (area == null || !allowedIds.Contains(area.MaSuKien))
                    return Json(new { success = false, message = "Khu vực không hợp lệ hoặc không thuộc sự kiện của bạn" });

                var seats = await _context.Ghe.Where(g => g.MaKhuVuc == targetId && g.TrangThaiGhe == "Trống").ToListAsync();
                foreach (var s in seats)
                {
                    s.TrangThaiGhe = "Khóa";
                }
                _context.Ghe.UpdateRange(seats);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Đã khóa {seats.Count} ghế trống trong khu vực \"{area.TenKhuVuc}\"" });
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error locking area");
                return Json(new { success = false, message });
            }
        }

        // 6. Mở khóa toàn bộ khu
        [HttpPost]
        public async Task<IActionResult> UnlockArea(int id, int? areaId = null)
        {
            if (!IsAuthorized(out int userId, out string role))
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });

            int targetId = id > 0 ? id : (areaId ?? 0);
            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var area = await _context.KhuVucGhe.FindAsync(targetId);
                if (area == null || !allowedIds.Contains(area.MaSuKien))
                    return Json(new { success = false, message = "Khu vực không hợp lệ hoặc không thuộc sự kiện của bạn" });

                var seats = await _context.Ghe.Where(g => g.MaKhuVuc == targetId && g.TrangThaiGhe == "Khóa").ToListAsync();
                foreach (var s in seats)
                {
                    s.TrangThaiGhe = "Trống";
                }
                _context.Ghe.UpdateRange(seats);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Đã mở khóa {seats.Count} ghế trong khu vực \"{area.TenKhuVuc}\"" });
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error unlocking area");
                return Json(new { success = false, message });
            }
        }

        // 7. Thêm ghế vào khu vực
        [HttpPost]
        public async Task<IActionResult> AddSeatsToArea(int areaId, int count, string? prefix)
        {
            if (!IsAuthorized(out int userId, out string role))
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });

            try
            {
                if (count <= 0 || count > 100)
                    return Json(new { success = false, message = "Số lượng ghế thêm mới từ 1 đến 100" });

                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var area = await _context.KhuVucGhe.FindAsync(areaId);
                if (area == null || !allowedIds.Contains(area.MaSuKien))
                    return Json(new { success = false, message = "Khu vực không hợp lệ hoặc không thuộc sự kiện của bạn" });

                var existingSeats = await _context.Ghe.Where(g => g.MaKhuVuc == areaId).ToListAsync();
                string seatPrefix = !string.IsNullOrWhiteSpace(prefix) ? prefix.Trim().ToUpper() : 
                                    (existingSeats.FirstOrDefault()?.HangGhe ?? (area.TenKhuVuc.Contains("VIP") ? "A" : area.TenKhuVuc.Contains("Couple") ? "C" : "B"));

                int maxNum = 0;
                foreach (var s in existingSeats)
                {
                    if (s.SoGhe.StartsWith(seatPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        string numPart = s.SoGhe.Substring(seatPrefix.Length);
                        if (int.TryParse(numPart, out int n) && n > maxNum)
                        {
                            maxNum = n;
                        }
                    }
                }

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var newSeats = new List<Ghe>();
                    for (int i = 1; i <= count; i++)
                    {
                        int nextNum = maxNum + i;
                        string soGhe = $"{seatPrefix}{nextNum:D2}";
                        newSeats.Add(new Ghe
                        {
                            MaKhuVuc = areaId,
                            SoGhe = soGhe,
                            HangGhe = seatPrefix,
                            TrangThaiGhe = "Trống"
                        });
                    }
                    _context.Ghe.AddRange(newSeats);

                    area.SoLuongGhe += count;
                    _context.KhuVucGhe.Update(area);

                    var tickets = await _context.HangVe.Where(h => h.MaKhuVuc == areaId).ToListAsync();
                    foreach (var t in tickets)
                    {
                        t.SoLuongGioiHan += count;
                        _context.HangVe.Update(t);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Json(new { success = true, message = $"Đã thêm {count} ghế mới ({seatPrefix}{maxNum + 1:D2} - {seatPrefix}{maxNum + count:D2}) vào khu vực \"{area.TenKhuVuc}\"" });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error adding seats to area");
                return Json(new { success = false, message });
            }
        }

        private async Task<IActionResult> ChangeSeatStatusInternal(int seatId, string targetStatus, string? requiredCurrentStatus = null, string? errorMsg = null)
        {
            if (!IsAuthorized(out int userId, out string role))
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này" });

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                var seat = await _context.Ghe.Include(g => g.KhuVucGheNavigation).FirstOrDefaultAsync(g => g.MaGhe == seatId);
                if (seat == null)
                    return Json(new { success = false, message = "Ghế không tồn tại" });

                if (seat.KhuVucGheNavigation == null || !allowedIds.Contains(seat.KhuVucGheNavigation.MaSuKien))
                    return Json(new { success = false, message = "Ghế này không thuộc sự kiện của bạn" });

                if (requiredCurrentStatus != null && seat.TrangThaiGhe != requiredCurrentStatus)
                    return Json(new { success = false, message = errorMsg ?? $"Trạng thái hiện tại không phải {requiredCurrentStatus}" });

                seat.TrangThaiGhe = targetStatus;
                _context.Ghe.Update(seat);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật thành công" });
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                _logger.LogError(ex, "Error changing seat status");
                return Json(new { success = false, message });
            }
        }
    }
}
