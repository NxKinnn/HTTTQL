using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;

namespace EventTicket.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(AppDbContext context, ILogger<AdminController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private bool IsAdmin(out bool isLoggedIn)
        {
            var userId = HttpContext.Session.GetInt32("MaTaiKhoan");
            isLoggedIn = userId.HasValue;
            string role = HttpContext.Session.GetString("TenVaiTro") ?? "";
            return isLoggedIn && role == "Quản trị viên";
        }

        private IActionResult RedirectToAccessDenied(bool isLoggedIn)
        {
            if (!isLoggedIn)
                return RedirectToAction("Login", "Account");
            return RedirectToAction("AccessDenied", "Account");
        }

        // Quản lý tài khoản
        public async Task<IActionResult> Accounts()
        {
            if (!IsAdmin(out bool isLoggedIn)) return RedirectToAccessDenied(isLoggedIn);

            try
            {
                var accounts = await _context.TaiKhoan
                    .Include(a => a.VaiTroNavigation)
                    .OrderBy(a => a.MaTaiKhoan)
                    .ToListAsync();

                var roles = await _context.VaiTro.ToListAsync();

                var viewModel = new AdminAccountsViewModel
                {
                    Accounts = accounts,
                    Roles = roles
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AdminController.Accounts");
                return View(new AdminAccountsViewModel());
            }
        }

        // Tạo tài khoản mới (form)
        public async Task<IActionResult> CreateAccount()
        {
            if (!IsAdmin(out bool isLoggedIn)) return RedirectToAccessDenied(isLoggedIn);

            ViewBag.Roles = await _context.VaiTro.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAccount(TaiKhoan model)
        {
            if (!IsAdmin(out bool isLoggedIn)) return RedirectToAccessDenied(isLoggedIn);

            try
            {
                model.NgayTao = DateTime.Now;
                model.TrangThai = "Hoạt động";
                if (string.IsNullOrEmpty(model.TenDangNhap))
                {
                    model.TenDangNhap = model.Email.Split('@')[0];
                }
                if (string.IsNullOrEmpty(model.MatKhau))
                {
                    model.MatKhau = "123456"; // Mặc định
                }

                _context.TaiKhoan.Add(model);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Accounts));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating account");
                ViewBag.Roles = await _context.VaiTro.ToListAsync();
                return View(model);
            }
        }

        // Quản lý vai trò
        public async Task<IActionResult> Roles()
        {
            if (!IsAdmin(out bool isLoggedIn)) return RedirectToAccessDenied(isLoggedIn);

            try
            {
                var roles = await _context.VaiTro.ToListAsync();
                return View(roles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AdminController.Roles");
                return View(new List<VaiTro>());
            }
        }

        // Quản lý đơn vị tổ chức
        public async Task<IActionResult> Organizations()
        {
            if (!IsAdmin(out bool isLoggedIn)) return RedirectToAccessDenied(isLoggedIn);

            try
            {
                var organizers = await _context.TaiKhoan
                    .Where(a => a.MaVaiTro == 2) // 2 = Đơn vị tổ chức
                    .ToListAsync();

                var list = new List<OrganizationViewModel>();
                foreach (var org in organizers)
                {
                    int count = await _context.SuKien.CountAsync(s => s.MaDonViToChuc == org.MaTaiKhoan);
                    list.Add(new OrganizationViewModel
                    {
                        Account = org,
                        EventCount = count
                    });
                }

                return View(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AdminController.Organizations");
                return View(new List<OrganizationViewModel>());
            }
        }

        // Xem toàn bộ sự kiện trên hệ thống
        public async Task<IActionResult> AllEvents()
        {
            if (!IsAdmin(out bool isLoggedIn)) return RedirectToAccessDenied(isLoggedIn);

            try
            {
                var events = await _context.SuKien
                    .Include(s => s.MaDiaDiemNavigation)
                    .Include(s => s.DonViToChucNavigation)
                    .OrderByDescending(s => s.ThoiGianBatDau)
                    .ToListAsync();

                return View(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AdminController.AllEvents");
                return View(new List<SuKien>());
            }
        }

        // Toggle khóa tài khoản
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (!IsAdmin(out bool isLoggedIn)) return Json(new { success = false, message = "Không có quyền thực hiện" });

            try
            {
                var account = await _context.TaiKhoan.FindAsync(id);
                if (account == null)
                    return Json(new { success = false, message = "Tài khoản không tồn tại" });

                account.TrangThai = account.TrangThai == "Hoạt động" ? "Đã khóa" : "Hoạt động";
                _context.TaiKhoan.Update(account);
                await _context.SaveChangesAsync();

                return Json(new { success = true, newStatus = account.TrangThai });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling account status");
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
