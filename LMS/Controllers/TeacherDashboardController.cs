
using LMS.Models;
using LMS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public TeacherDashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var teacherId = _userManager.GetUserId(User);

            // Get teacher assigned courses
            var courses = await _context.Courses
                .Where(c => c.TeacherId == teacherId)
                .ToListAsync();

            var courseIds = courses
                .Select(c => c.CourseId)
                .ToList();

            // Total assigned courses
            ViewBag.TotalCourses = courses.Count;

            // Total unique students
            ViewBag.TotalStudents = await _context.Enrollments
                .Where(e => courseIds.Contains(e.CourseId))
                .Select(e => e.StudentId)
                .Distinct()
                .CountAsync();

            // Total lessons
            ViewBag.TotalLessons = await _context.Lessons
                .CountAsync(l => courseIds.Contains(l.CourseId));

            // Total assignments
            ViewBag.TotalAssignments = await _context.Assignments
                .CountAsync(a => courseIds.Contains(a.CourseId));

            // Pending submissions
            ViewBag.PendingSubmissions = await _context.Submissions
                .CountAsync(s =>
                    courseIds.Contains(s.Assignment!.CourseId) &&
                    s.Marks == null);

            // Evaluated submissions
            ViewBag.EvaluatedSubmissions = await _context.Submissions
                .CountAsync(s =>
                    courseIds.Contains(s.Assignment!.CourseId) &&
                    s.Marks != null);

            ViewBag.TeacherName = User.Identity?.Name;

            return View(courses);
        }
    }
}
