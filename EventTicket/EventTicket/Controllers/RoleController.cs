using Microsoft.AspNetCore.Mvc;

namespace EventTicket.Controllers
{
    public class RoleController : Controller
    {
        [HttpPost]
        public IActionResult Switch(int roleId)
        {
            // Simulation is disabled in real authentication mode
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult GetCurrentRole()
        {
            int roleId = HttpContext.Session.GetInt32("MaVaiTro") ?? 0;
            string roleName = HttpContext.Session.GetString("TenVaiTro") ?? "Khách (chưa đăng nhập)";
            return Json(new { roleId = roleId, roleName = roleName });
        }
    }
}
