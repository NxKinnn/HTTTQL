using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicket.Data;
using EventTicket.Models;
using System.Threading.Tasks;

namespace EventTicket.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetInt32("MaTaiKhoan").HasValue)
            {
                var currentRole = HttpContext.Session.GetString("TenVaiTro");
                return RedirectAfterLogin(currentRole);
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.TaiKhoan
                .Include(t => t.VaiTroNavigation)
                .FirstOrDefaultAsync(t => t.TenDangNhap == model.TenDangNhap 
                                       && t.MatKhau == model.MatKhau 
                                       && t.TrangThai == "Hoạt động");

            if (user == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.");
                return View(model);
            }

            // Set Session
            HttpContext.Session.SetInt32("MaTaiKhoan", user.MaTaiKhoan);
            HttpContext.Session.SetString("HoTen", user.HoTen);
            HttpContext.Session.SetInt32("MaVaiTro", user.MaVaiTro);
            
            var roleName = user.VaiTroNavigation?.TenVaiTro ?? "";
            HttpContext.Session.SetString("TenVaiTro", roleName);

            if (!string.IsNullOrEmpty(user.TenToChuc))
            {
                HttpContext.Session.SetString("TenToChuc", user.TenToChuc);
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectAfterLogin(roleName);
        }

        private IActionResult RedirectAfterLogin(string? roleName)
        {
            return roleName switch
            {
                "Khách hàng" => RedirectToAction("Index", "Home"),
                "Đơn vị tổ chức" => RedirectToAction("Index", "EventManagement"),
                "Nhân viên soát vé" => RedirectToAction("Index", "CheckIn"),
                "Quản trị viên" => RedirectToAction("Index", "Dashboard"),
                _ => RedirectToAction("Index", "Home")
            };
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("MaTaiKhoan").HasValue)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new RegisterViewModel());
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check only Khách hàng or Đơn vị tổ chức allowed
            if (model.LoaiTaiKhoan != "Khách hàng" && model.LoaiTaiKhoan != "Đơn vị tổ chức")
            {
                ModelState.AddModelError("LoaiTaiKhoan", "Loại tài khoản không hợp lệ.");
                return View(model);
            }

            if (model.LoaiTaiKhoan == "Đơn vị tổ chức" && string.IsNullOrWhiteSpace(model.TenToChuc))
            {
                ModelState.AddModelError("TenToChuc", "Vui lòng nhập tên tổ chức.");
                return View(model);
            }

            // Check existing Email
            var emailExists = await _context.TaiKhoan.AnyAsync(t => t.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
                return View(model);
            }

            // Check existing Username
            var usernameExists = await _context.TaiKhoan.AnyAsync(t => t.TenDangNhap == model.TenDangNhap);
            if (usernameExists)
            {
                ModelState.AddModelError("TenDangNhap", "Tên đăng nhập đã tồn tại.");
                return View(model);
            }

            try
            {
                if (model.LoaiTaiKhoan == "Khách hàng")
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "EXEC SP_DangKyKhachHang @p0, @p1, @p2, @p3, @p4",
                        model.HoTen,
                        model.Email,
                        (object?)model.SoDienThoai ?? DBNull.Value,
                        model.TenDangNhap,
                        model.MatKhau
                    );
                }
                else
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "EXEC SP_DangKyDonViToChuc @p0, @p1, @p2, @p3, @p4, @p5",
                        model.HoTen,
                        (object?)model.TenToChuc ?? DBNull.Value,
                        model.Email,
                        (object?)model.SoDienThoai ?? DBNull.Value,
                        model.TenDangNhap,
                        model.MatKhau
                    );
                }

                TempData["SuccessMessage"] = "Đăng ký thành công, vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Lỗi khi đăng ký tài khoản: {ex.Message}");
                return View(model);
            }
        }

        // GET or POST: /Account/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }

        // GET: /Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
