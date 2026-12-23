
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize]
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CoursesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // View Courses
        public async Task<IActionResult> Index()
        {
            var coursesQuery = _context.Courses.AsQueryable();

            // Teacher can view only assigned courses
            if (User.IsInRole("Teacher"))
            {
                var teacherId = _userManager.GetUserId(User);

                coursesQuery = coursesQuery.Where(c =>
                    c.TeacherId == teacherId);
            }

            var courses = await coursesQuery
                .OrderByDescending(c => c.CreatedDate)
                .ToListAsync();

            return View(courses);
        }

        // Course Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
                return NotFound();

            // Teacher can access only assigned course details
            if (User.IsInRole("Teacher"))
            {
                var teacherId = _userManager.GetUserId(User);

                if (course.TeacherId != teacherId)
                    return Forbid();
            }

            return View(course);
        }

        // Only Admin can create courses
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Course course)
        {
            if (ModelState.IsValid)
            {
                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(course);
        }

        // Only Admin can edit courses
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var course = await _context.Courses.FindAsync(id);

            if (course == null)
                return NotFound();

            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Course course)
        {
            if (id != course.CourseId)
                return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(course);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(course);
        }

        // Admin - Assign Teacher GET
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> AssignTeacher(int id)
        {
            var course = await _context.Courses.FindAsync(id);

            if (course == null)
                return NotFound();

            var teachers = await _userManager.GetUsersInRoleAsync("Teacher");

            ViewBag.Teachers = teachers;
            ViewBag.SelectedTeacherId = course.TeacherId;

            return View(course);
        }

        // Admin - Assign Teacher POST
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTeacher(
            int id, string teacherId)
        {
            var course = await _context.Courses.FindAsync(id);

            if (course == null)
                return NotFound();

            var teacher = await _userManager.FindByIdAsync(teacherId);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
            {
                ModelState.AddModelError("", "Please select a valid Teacher.");

                var teachers = await _userManager.GetUsersInRoleAsync("Teacher");
                ViewBag.Teachers = teachers;
                ViewBag.SelectedTeacherId = course.TeacherId;

                return View(course);
            }

            course.TeacherId = teacher.Id;

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Teacher assigned to course successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Only Admin can delete courses
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
                return NotFound();

            return View(course);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var course = await _context.Courses.FindAsync(id);

            if (course != null)
            {
                _context.Courses.Remove(course);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
