using EventTicket.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;

namespace EventTicket.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(AppDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var statistics = new StatisticsViewModel();

                statistics.TotalEvents = await _context.SuKien.CountAsync();

                statistics.TotalTicketsSold = await _context.Ve
                    .Where(v => v.TrangThaiVe != "Đã hủy")
                    .CountAsync();

                var totalRevenue = await _context.ThanhToan
                    .Where(t => t.TrangThaiThanhToan == "Thành công")
                    .SumAsync(t => (decimal?)t.SoTien) ?? 0;
                statistics.TotalRevenue = totalRevenue;

                try
                {
                    var showUpRates = await _context.V_TyLeThamDu_ShowUpRate.ToListAsync();
                    if (showUpRates.Count > 0)
                    {
                        statistics.AverageShowUpRate = showUpRates.Average(x => x.TyLeThamDuPhanTram ?? 0);
                    }
                }
                catch { /* View may not exist yet */ }

                return View(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in HomeController.Index");
                return View(new StatisticsViewModel());
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
