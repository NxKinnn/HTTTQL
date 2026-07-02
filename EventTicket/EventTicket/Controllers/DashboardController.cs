using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(AppDbContext context, ILogger<DashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private async Task<List<int>> GetAllowedEventIdsAsync(int? userId, string? role)
        {
            if (role == "Quản trị viên") return new List<int>(); // Empty means all allowed
            if (!userId.HasValue) return new List<int> { -1 }; // None

            return await _context.SuKien
                .Where(e => e.MaDonViToChuc == userId.Value)
                .Select(e => e.MaSuKien)
                .ToListAsync();
        }

        // MIS Dashboard
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!userId.HasValue || (role != "Đơn vị tổ chức" && role != "Quản trị viên"))
            {
                if (!userId.HasValue) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Dashboard") });
                return RedirectToAction("AccessDenied", "Account");
            }

            try
            {
                var viewModel = new DashboardViewModel();
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                bool filter = role == "Đơn vị tổ chức";

                try 
                { 
                    var query = _context.V_BaoCaoDoanhThuTongHop.AsQueryable();
                    if (filter) query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                    viewModel.DoanhThuTongHop = await query.ToListAsync(); 
                } catch { }

                try 
                { 
                    var query = _context.V_TocDoBanVeTheoGio.AsQueryable();
                    if (filter) query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                    viewModel.TocDoBanVeData = await query.OrderBy(x => x.MocThoiGian).ToListAsync(); 
                } catch { }

                try 
                { 
                    var query = _context.V_TyLeThamDu_ShowUpRate.AsQueryable();
                    if (filter) query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                    viewModel.ShowUpRateData = await query.ToListAsync(); 
                } catch { }

                try 
                { 
                    var query = _context.V_TyLeChuyenDoi.AsQueryable();
                    if (filter) query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                    viewModel.ConversionRateData = await query.ToListAsync(); 
                } catch { }

                if (filter)
                {
                    viewModel.TongSoSuKien = allowedIds.Count;
                    viewModel.TongSoVeDaBan = await _context.Ve
                        .Include(v => v.MaHangVeNavigation)
                        .Where(v => v.TrangThaiVe != "Đã hủy" && v.MaHangVeNavigation != null && allowedIds.Contains(v.MaHangVeNavigation.MaSuKien))
                        .CountAsync();
                    viewModel.TongDoanhThu = await _context.DonHang
                        .Where(d => d.TrangThaiDon == "Đã thanh toán" && allowedIds.Contains(d.MaSuKien))
                        .SumAsync(d => (decimal?)d.TongTien) ?? 0;
                }
                else
                {
                    viewModel.TongSoSuKien = await _context.SuKien.CountAsync();
                    viewModel.TongSoVeDaBan = await _context.Ve
                        .Where(v => v.TrangThaiVe != "Đã hủy")
                        .CountAsync();
                    viewModel.TongDoanhThu = await _context.ThanhToan
                        .Where(t => t.TrangThaiThanhToan == "Thành công")
                        .SumAsync(t => (decimal?)t.SoTien) ?? 0;
                }

                if (viewModel.ShowUpRateData.Count > 0)
                {
                    viewModel.TyLeThamDuTrungBinh = viewModel.ShowUpRateData.Average(x => x.TyLeThamDuPhanTram ?? 0);
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DashboardController.Index");
                return View(new DashboardViewModel());
            }
        }

        // Revenue report API
        [HttpGet]
        public async Task<IActionResult> GetRevenueReport()
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!userId.HasValue || (role != "Đơn vị tổ chức" && role != "Quản trị viên")) return Unauthorized();

            try
            {
                var query = _context.V_BaoCaoDoanhThuTongHop.AsQueryable();
                if (role == "Đơn vị tổ chức")
                {
                    var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                    query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                }
                var data = await query.ToListAsync();
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetRevenueReport");
                return Json(new { error = ex.Message });
            }
        }

        // Sales velocity API
        [HttpGet]
        public async Task<IActionResult> GetSalesVelocity()
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!userId.HasValue || (role != "Đơn vị tổ chức" && role != "Quản trị viên")) return Unauthorized();

            try
            {
                var query = _context.V_TocDoBanVeTheoGio.AsQueryable();
                if (role == "Đơn vị tổ chức")
                {
                    var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                    query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                }
                var data = await query.OrderBy(x => x.MocThoiGian).ToListAsync();

                var result = new
                {
                    labels = data.Select(x => x.MocThoiGian?.ToString("HH:mm") ?? "").ToList(),
                    values = data.Select(x => x.SoVeBanRa ?? 0).ToList()
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetSalesVelocity");
                return Json(new { labels = new List<string>(), values = new List<int>() });
            }
        }

        // Conversion rate API
        [HttpGet]
        public async Task<IActionResult> GetConversionRate()
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!userId.HasValue || (role != "Đơn vị tổ chức" && role != "Quản trị viên")) return Unauthorized();

            try
            {
                var query = _context.V_TyLeChuyenDoi.AsQueryable();
                if (role == "Đơn vị tổ chức")
                {
                    var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                    query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                }
                var data = await query.ToListAsync();

                var totalInterested = data.Sum(x => x.SoNguoiQuanTam);
                var totalBuyers = data.Sum(x => x.SoKhachMua);
                var conversionRate = totalInterested > 0 ? (totalBuyers * 100.0 / totalInterested) : 0;

                var result = new
                {
                    interested = totalInterested,
                    buyers = totalBuyers,
                    rate = Math.Round(conversionRate, 2),
                    notConverted = totalInterested - totalBuyers
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetConversionRate");
                return Json(new { interested = 0, buyers = 0, rate = 0, notConverted = 0 });
            }
        }

        // Show-up rate API
        [HttpGet]
        public async Task<IActionResult> GetShowUpRate()
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!userId.HasValue || (role != "Đơn vị tổ chức" && role != "Quản trị viên")) return Unauthorized();

            try
            {
                var query = _context.V_TyLeThamDu_ShowUpRate.AsQueryable();
                if (role == "Đơn vị tổ chức")
                {
                    var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                    query = query.Where(x => allowedIds.Contains(x.MaSuKien));
                }
                var data = await query.ToListAsync();

                var totalTickets = data.Sum(x => x.SoVeDaBan);
                var totalUsed = data.Sum(x => x.SoVeDaSuDung);
                var showUpRate = totalTickets > 0 ? (totalUsed * 100.0 / totalTickets) : 0;

                var result = new
                {
                    totalTickets = totalTickets,
                    usedTickets = totalUsed,
                    rate = Math.Round(showUpRate, 2),
                    noShowTickets = totalTickets - totalUsed
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetShowUpRate");
                return Json(new { totalTickets = 0, usedTickets = 0, rate = 0, noShowTickets = 0 });
            }
        }

        // Statistics API
        [HttpGet]
        public async Task<IActionResult> GetStatistics()
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            var role = HttpContext.Session.GetString("TenVaiTro");
            if (!userId.HasValue || (role != "Đơn vị tổ chức" && role != "Quản trị viên")) return Unauthorized();

            try
            {
                var allowedIds = await GetAllowedEventIdsAsync(userId, role);
                bool filter = role == "Đơn vị tổ chức";

                int totalEvents = filter ? allowedIds.Count : await _context.SuKien.CountAsync();
                int totalTicketsSold = 0;
                decimal totalRevenue = 0;

                if (filter)
                {
                    totalTicketsSold = await _context.Ve
                        .Include(v => v.MaHangVeNavigation)
                        .Where(v => v.TrangThaiVe != "Đã hủy" && v.MaHangVeNavigation != null && allowedIds.Contains(v.MaHangVeNavigation.MaSuKien))
                        .CountAsync();
                    totalRevenue = await _context.DonHang
                        .Where(d => d.TrangThaiDon == "Đã thanh toán" && allowedIds.Contains(d.MaSuKien))
                        .SumAsync(d => (decimal?)d.TongTien) ?? 0;
                }
                else
                {
                    totalTicketsSold = await _context.Ve
                        .Where(v => v.TrangThaiVe != "Đã hủy")
                        .CountAsync();
                    totalRevenue = await _context.ThanhToan
                        .Where(t => t.TrangThaiThanhToan == "Thành công")
                        .SumAsync(t => (decimal?)t.SoTien) ?? 0;
                }

                var stats = new
                {
                    totalEvents = totalEvents,
                    totalTicketsSold = totalTicketsSold,
                    totalRevenue = totalRevenue
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetStatistics");
                return Json(new { error = ex.Message });
            }
        }
    }
}
