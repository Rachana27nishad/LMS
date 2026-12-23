
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Student")]
    public class EnrollmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EnrollmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Student Enroll
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var studentId = _userManager.GetUserId(User);

            if (studentId == null)
                return Challenge();

            var course = await _context.Courses.FindAsync(courseId);

            if (course == null)
                return NotFound();

            var existingEnrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == courseId);

            if (existingEnrollment != null)
            {
                if (existingEnrollment.IsActive)
                {
                    TempData["Message"] =
                        "You are already enrolled in this course.";
                }
                else
                {
                    existingEnrollment.IsActive = true;
                    existingEnrollment.EnrollmentDate = DateTime.Now;
                    existingEnrollment.UnenrolledDate = null;

                    await _context.SaveChangesAsync();

                    TempData["Message"] =
                        "Successfully enrolled again!";
                }

                return RedirectToAction(nameof(MyCourses));
            }

            var enrollment = new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                EnrollmentDate = DateTime.Now,
                IsActive = true
            };

            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Successfully enrolled in the course!";

            return RedirectToAction(nameof(MyCourses));
        }

        // Student My Courses
        public async Task<IActionResult> MyCourses()
        {
            var studentId = _userManager.GetUserId(User);

            if (studentId == null)
                return Challenge();

            var courses = await _context.Enrollments
                .Where(e => e.StudentId == studentId && e.IsActive)
                .Include(e => e.Course)
                .Select(e => e.Course)
                .ToListAsync();

            return View(courses);
        }

        // Student Unenroll
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unenroll(int courseId)
        {
            var studentId = _userManager.GetUserId(User);

            if (studentId == null)
                return Challenge();

            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == courseId &&
                    e.IsActive);

            if (enrollment == null)
            {
                TempData["Message"] =
                    "Active enrollment not found.";

                return RedirectToAction(nameof(MyCourses));
            }

            enrollment.IsActive = false;
            enrollment.UnenrolledDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Successfully unenrolled from the course.";

            return RedirectToAction(nameof(MyCourses));
        }
    }
}
