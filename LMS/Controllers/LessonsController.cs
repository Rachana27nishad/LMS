
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LMS.Controllers
{
    [Authorize]
    public class LessonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LessonsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Check whether Teacher owns the course
        private async Task<bool> IsAssignedTeacher(int courseId)
        {
            var teacherId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            return await _context.Courses.AnyAsync(c =>
                c.CourseId == courseId &&
                c.TeacherId == teacherId);
        }

        // View Lessons
        public async Task<IActionResult> Index(int? courseId)
        {
            var query = _context.Lessons
                .Include(l => l.Course)
                .AsQueryable();

            // SuperAdmin: View all lessons only
            if (User.IsInRole("SuperAdmin"))
            {
                // View-only access
            }

            // Admin: View all lessons
            else if (User.IsInRole("Admin"))
            {
                // All lessons accessible
            }

            // Student: View enrolled course lessons only
            else if (User.IsInRole("Student"))
            {
                var studentId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                query = query.Where(l =>
                    _context.Enrollments.Any(e =>
                        e.CourseId == l.CourseId &&
                        e.StudentId == studentId));
            }

            // Teacher: View assigned course lessons only
            else if (User.IsInRole("Teacher"))
            {
                var teacherId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                query = query.Where(l =>
                    _context.Courses.Any(c =>
                        c.CourseId == l.CourseId &&
                        c.TeacherId == teacherId));
            }
            else
            {
                return Forbid();
            }

            // Filter by course
            if (courseId.HasValue)
            {
                var course = await _context.Courses
                    .FirstOrDefaultAsync(c =>
                        c.CourseId == courseId.Value);

                if (course == null)
                    return NotFound();

                if (User.IsInRole("Teacher") &&
                    !await IsAssignedTeacher(courseId.Value))
                {
                    return Forbid();
                }

                if (User.IsInRole("Student"))
                {
                    var studentId = User.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                    var enrolled = await _context.Enrollments.AnyAsync(e =>
                        e.CourseId == courseId.Value &&
                        e.StudentId == studentId);

                    if (!enrolled)
                        return Forbid();
                }

                query = query.Where(l =>
                    l.CourseId == courseId.Value);

                ViewBag.CourseName = course.CourseName;
                ViewBag.CourseId = courseId.Value;
            }

            return View(await query.ToListAsync());
        }

        // Create Lesson - Admin and Assigned Teacher
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            var course = await _context.Courses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == courseId);

            if (course == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(courseId))
            {
                return Forbid();
            }

            ViewBag.CourseName = course.CourseName;

            return View(new Lesson
            {
                CourseId = courseId
            });
        }

        // Save Lesson
        [Authorize(Roles = "Admin,Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Lesson lesson)
        {
            var course = await _context.Courses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == lesson.CourseId);

            if (course == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(lesson.CourseId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseName = course.CourseName;
                return View(lesson);
            }

            var newLesson = new Lesson
            {
                Title = lesson.Title,
                Content = lesson.Content,
                CourseId = course.CourseId
            };

            _context.Lessons.Add(newLesson);

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Lesson created successfully!";

            return RedirectToAction(nameof(Index),
                new { courseId = lesson.CourseId });
        }

        // Edit Lesson - Admin and Assigned Teacher
        [Authorize(Roles = "Admin,Teacher")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var lesson = await _context.Lessons
                .FirstOrDefaultAsync(l =>
                    l.LessonId == id);

            if (lesson == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(lesson.CourseId))
            {
                return Forbid();
            }

            return View(lesson);
        }

        // Save Edited Lesson
        [Authorize(Roles = "Admin,Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, Lesson lesson)
        {
            if (id != lesson.LessonId)
                return NotFound();

            var existing = await _context.Lessons
                .FirstOrDefaultAsync(l =>
                    l.LessonId == id);

            if (existing == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(existing.CourseId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
                return View(lesson);

            existing.Title = lesson.Title;
            existing.Content = lesson.Content;

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Lesson updated successfully!";

            return RedirectToAction(nameof(Index),
                new { courseId = existing.CourseId });
        }

        // Delete Lesson - Admin and Assigned Teacher
        [Authorize(Roles = "Admin,Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var lesson = await _context.Lessons
                .FirstOrDefaultAsync(l =>
                    l.LessonId == id);

            if (lesson == null)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                !await IsAssignedTeacher(lesson.CourseId))
            {
                return Forbid();
            }

            int courseId = lesson.CourseId;

            _context.Lessons.Remove(lesson);

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Lesson deleted successfully!";

            return RedirectToAction(nameof(Index),
                new { courseId });
        }

        // Lesson Details - All authorized roles
        public async Task<IActionResult> Details(int id)
        {
            var lesson = await _context.Lessons
                .Include(l => l.Course)
                .FirstOrDefaultAsync(l =>
                    l.LessonId == id);

            if (lesson == null)
                return NotFound();

            // SuperAdmin and Admin: View all lessons
            if (User.IsInRole("SuperAdmin") ||
                User.IsInRole("Admin"))
            {
                // View access
            }

            // Student: Only enrolled courses
            else if (User.IsInRole("Student"))
            {
                var studentId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                var enrolled = await _context.Enrollments.AnyAsync(e =>
                    e.CourseId == lesson.CourseId &&
                    e.StudentId == studentId);

                if (!enrolled)
                    return Forbid();

                ViewBag.IsCompleted =
                    await _context.LessonProgresses.AnyAsync(p =>
                        p.StudentId == studentId &&
                        p.LessonId == id &&
                        p.IsCompleted);
            }

            // Teacher: Only assigned courses
            else if (User.IsInRole("Teacher"))
            {
                if (!await IsAssignedTeacher(lesson.CourseId))
                    return Forbid();
            }
            else
            {
                return Forbid();
            }

            return View(lesson);
        }
    }
}
