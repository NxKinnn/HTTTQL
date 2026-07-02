using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class EventsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<EventsController> _logger;

        public EventsController(AppDbContext context, ILogger<EventsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // List all events
        public async Task<IActionResult> Index()
        {
            try
            {
                var events = await _context.SuKien
                    .Include(e => e.MaDiaDiemNavigation)
                    .Where(e => e.TrangThai != "Hủy")
                    .OrderByDescending(e => e.ThoiGianBatDau)
                    .ToListAsync();

                return View(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EventsController.Index");
                return View(new List<SuKien>());
            }
        }

        // Event details with ticket types
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var @event = await _context.SuKien
                    .Include(e => e.MaDiaDiemNavigation)
                    .FirstOrDefaultAsync(e => e.MaSuKien == id);

                if (@event == null)
                {
                    return NotFound();
                }

                var ticketTypes = await _context.HangVe
                    .Where(h => h.MaSuKien == id)
                    .OrderBy(h => h.GiaVe)
                    .ToListAsync();

                var viewModel = new EventDetailViewModel
                {
                    Event = @event,
                    Location = @event.MaDiaDiemNavigation,
                    TicketTypes = ticketTypes
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EventsController.Details");
                return NotFound();
            }
        }
    }
}
