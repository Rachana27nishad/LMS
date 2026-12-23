
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LMS.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class SuperAdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public SuperAdminController(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // SuperAdmin Dashboard with Search, Filter and Statistics
        public async Task<IActionResult> Index()
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            var students = await _userManager.GetUsersInRoleAsync("Student");

            var adminList = new List<ApplicationUser>();

            foreach (var admin in admins)
            {
                if (!await _userManager.IsInRoleAsync(admin, "SuperAdmin"))
                {
                    adminList.Add(admin);
                }
            }

            // Total Admin Count
            int totalAdmins = adminList.Count;

            // Active Admin Count
            int activeAdmins = adminList.Count(a =>
                !a.LockoutEnd.HasValue ||
                a.LockoutEnd.Value <= DateTimeOffset.UtcNow
            );

            // Deactivated Admin Count
            int deactivatedAdmins = adminList.Count(a =>
                a.LockoutEnd.HasValue &&
                a.LockoutEnd.Value > DateTimeOffset.UtcNow
            );

            // Search Admin by Name or Email
            string search = Request.Query["search"].ToString();

            if (!string.IsNullOrWhiteSpace(search))
            {
                adminList = adminList.Where(a =>
                    (!string.IsNullOrEmpty(a.FullName) &&
                     a.FullName.Contains(search, StringComparison.OrdinalIgnoreCase))
                    ||
                    (!string.IsNullOrEmpty(a.Email) &&
                     a.Email.Contains(search, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            // Filter Admin by Account Status
            string status = Request.Query["status"].ToString();

            if (status == "Active")
            {
                adminList = adminList.Where(a =>
                    !a.LockoutEnd.HasValue ||
                    a.LockoutEnd.Value <= DateTimeOffset.UtcNow
                ).ToList();
            }
            else if (status == "Deactivated")
            {
                adminList = adminList.Where(a =>
                    a.LockoutEnd.HasValue &&
                    a.LockoutEnd.Value > DateTimeOffset.UtcNow
                ).ToList();
            }

            // Dashboard Statistics
            ViewBag.TotalAdmins = totalAdmins;
            ViewBag.ActiveAdmins = activeAdmins;
            ViewBag.DeactivatedAdmins = deactivatedAdmins;
            ViewBag.TotalStudents = students.Count;

            ViewBag.SuperAdminName = User.Identity?.Name;
            ViewBag.AdminList = adminList;
            ViewBag.SearchTerm = search;
            ViewBag.StatusFilter = status;

            return View();
        }

        // View Admin Details
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var admin = await _userManager.FindByIdAsync(id);

            if (admin == null)
                return NotFound();

            var isAdmin = await _userManager.IsInRoleAsync(admin, "Admin");
            var isSuperAdmin = await _userManager.IsInRoleAsync(admin, "SuperAdmin");

            if (!isAdmin || isSuperAdmin)
                return Forbid();

            return View(admin);
        }

        // Activate / Deactivate Admin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAdminStatus(string id, bool activate)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var admin = await _userManager.FindByIdAsync(id);

            if (admin == null)
                return NotFound();

            var isAdmin = await _userManager.IsInRoleAsync(admin, "Admin");
            var isSuperAdmin = await _userManager.IsInRoleAsync(admin, "SuperAdmin");

            if (!isAdmin || isSuperAdmin)
                return Forbid();

            await _userManager.SetLockoutEnabledAsync(admin, true);

            if (activate)
            {
                await _userManager.SetLockoutEndDateAsync(admin, null);
                TempData["Message"] = "Admin account activated successfully!";
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(
                    admin, DateTimeOffset.MaxValue);

                TempData["Message"] = "Admin account deactivated successfully!";
            }

            return RedirectToAction("Index");
        }

        // Delete Admin Account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAdmin(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var admin = await _userManager.FindByIdAsync(id);

            if (admin == null)
                return NotFound();

            var isAdmin = await _userManager.IsInRoleAsync(admin, "Admin");
            var isSuperAdmin = await _userManager.IsInRoleAsync(admin, "SuperAdmin");

            if (!isAdmin || isSuperAdmin)
                return Forbid();

            var result = await _userManager.DeleteAsync(admin);

            if (result.Succeeded)
            {
                TempData["Message"] = "Admin account deleted successfully!";
            }
            else
            {
                TempData["Message"] = "Unable to delete Admin account.";
            }

            return RedirectToAction("Index");
        }
    }
}
