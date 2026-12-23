
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Student")]
    public class LessonProgressesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public LessonProgressesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Mark lesson as completed
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkCompleted(int lessonId)
        {
            var studentId = _userManager.GetUserId(User);

            if (studentId == null)
                return Challenge();

            var lesson = await _context.Lessons
                .FirstOrDefaultAsync(l => l.LessonId == lessonId);

            if (lesson == null)
                return NotFound();

            var enrolled = await _context.Enrollments.AnyAsync(e =>
                e.StudentId == studentId &&
                e.CourseId == lesson.CourseId);

            if (!enrolled)
                return Forbid();

            var progress = await _context.LessonProgresses
                .FirstOrDefaultAsync(p =>
                    p.StudentId == studentId &&
                    p.LessonId == lessonId);

            if (progress == null)
            {
                progress = new LessonProgress
                {
                    StudentId = studentId,
                    LessonId = lessonId,
                    IsCompleted = true,
                    CompletedAt = DateTime.Now
                };

                _context.LessonProgresses.Add(progress);
            }
            else
            {
                progress.IsCompleted = true;
                progress.CompletedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["Message"] = "Lesson completed successfully!";

            return RedirectToAction(
                "Details",
                "Lessons",
                new { id = lessonId });
        }
    }
}
