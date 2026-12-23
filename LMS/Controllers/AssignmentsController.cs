
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize]
    public class AssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AssignmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Check whether Teacher owns the course
        private async Task<bool> IsAssignedTeacher(int courseId)
        {
            var teacherId = _userManager.GetUserId(User);

            return await _context.Courses.AnyAsync(c =>
                c.CourseId == courseId &&
                c.TeacherId == teacherId);
        }

        // View Assignments
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin"))
            {
                var allAssignments = await _context.Assignments
                    .Include(a => a.Course)
                    .ToListAsync();

                return View(allAssignments);
            }

            if (User.IsInRole("Teacher"))
            {
                var teacherId = _userManager.GetUserId(User);

                var teacherAssignments = await _context.Assignments
                    .Include(a => a.Course)
                    .Where(a => a.Course != null &&
                                a.Course.TeacherId == teacherId)
                    .ToListAsync();

                return View(teacherAssignments);
            }

            if (User.IsInRole("Student"))
            {
                var studentId = _userManager.GetUserId(User);

                var assignments = await _context.Assignments
                    .Include(a => a.Course)
                    .Where(a => _context.Enrollments.Any(e =>
                        e.StudentId == studentId &&
                        e.CourseId == a.CourseId))
                    .ToListAsync();

                return View(assignments);
            }

            return Forbid();
        }

        // Assignment Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);

            if (assignment == null)
                return NotFound();

            if (User.IsInRole("Student"))
            {
                var studentId = _userManager.GetUserId(User);

                var enrolled = await _context.Enrollments.AnyAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == assignment.CourseId);

                if (!enrolled)
                    return Forbid();
            }
            else if (User.IsInRole("Teacher"))
            {
                if (!await IsAssignedTeacher(assignment.CourseId))
                    return Forbid();
            }
            else if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(assignment);
        }

        // Create Assignment - Admin and Teacher
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet]
        public IActionResult Create()
        {
            LoadCourses();
            return View();
        }

        // Save Assignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(Assignment assignment)
        {
            var course = await _context.Courses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == assignment.CourseId);

            if (course == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(assignment.CourseId))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                _context.Assignments.Add(assignment);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Assignment created successfully!";

                return RedirectToAction(nameof(Index));
            }

            LoadCourses(assignment.CourseId);
            return View(assignment);
        }

        // Edit Assignment - Admin and Teacher
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var assignment = await _context.Assignments.FindAsync(id);

            if (assignment == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(assignment.CourseId))
            {
                return Forbid();
            }

            LoadCourses(assignment.CourseId);
            return View(assignment);
        }

        // Save Edited Assignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(
            int id, Assignment assignment)
        {
            if (id != assignment.AssignmentId)
                return NotFound();

            var existing = await _context.Assignments.FindAsync(id);

            if (existing == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(existing.CourseId))
            {
                return Forbid();
            }

            if (User.IsInRole("Teacher") &&
                assignment.CourseId != existing.CourseId)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                existing.Title = assignment.Title;
                existing.Description = assignment.Description;
                existing.DueDate = assignment.DueDate;

                if (User.IsInRole("Admin"))
                {
                    var courseExists = await _context.Courses
                        .AnyAsync(c => c.CourseId == assignment.CourseId);

                    if (!courseExists)
                    {
                        ModelState.AddModelError(
                            "CourseId", "Please select a valid course.");

                        LoadCourses(existing.CourseId);
                        return View(assignment);
                    }

                    existing.CourseId = assignment.CourseId;
                }

                await _context.SaveChangesAsync();

                TempData["Message"] = "Assignment updated successfully!";

                return RedirectToAction(nameof(Index));
            }

            LoadCourses(existing.CourseId);
            return View(assignment);
        }

        // Delete Assignment - Admin and Teacher
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);

            if (assignment == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(assignment.CourseId))
            {
                return Forbid();
            }

            return View(assignment);
        }

        // Confirm Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var assignment = await _context.Assignments.FindAsync(id);

            if (assignment == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(assignment.CourseId))
            {
                return Forbid();
            }

            _context.Assignments.Remove(assignment);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Assignment deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Load Courses for Dropdown
        private void LoadCourses(int? selectedCourseId = null)
        {
            var courses = _context.Courses.AsQueryable();

            if (User.IsInRole("Teacher"))
            {
                var teacherId = _userManager.GetUserId(User);

                courses = courses.Where(c =>
                    c.TeacherId == teacherId);
            }

            ViewBag.Courses = new SelectList(
                courses.ToList(),
                "CourseId",
                "CourseName",
                selectedCourseId);
        }
    }
}
