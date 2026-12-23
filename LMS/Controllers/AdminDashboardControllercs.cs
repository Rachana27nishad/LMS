
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminDashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var totalStudents = await _userManager
                .GetUsersInRoleAsync("Student");

            var totalTeachers = await _userManager
                .GetUsersInRoleAsync("Teacher");

            var dashboard = new AdminDashboardViewModel
            {
                TotalStudents = totalStudents.Count,

                TotalTeachers = totalTeachers.Count,

                TotalCourses = await _context.Courses.CountAsync(),

                TotalAssignments = await _context.Assignments.CountAsync(),

                TotalSubmissions = await _context.Submissions.CountAsync(),

                PendingEvaluations = await _context.Submissions
                    .CountAsync(s => s.Marks == null)
            };

            return View(dashboard);
        }
    }
}
