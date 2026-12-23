
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LMS.Controllers
{
    [Authorize(Roles = "Student")]
    public class CertificatesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CertificatesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Download(int courseId)
        {
            var student = await _userManager.GetUserAsync(User);

            if (student == null)
                return Challenge();

            // Check course
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.CourseId == courseId);

            if (course == null)
                return NotFound();

            // Check enrollment
            var enrolled = await _context.Enrollments.AnyAsync(e =>
                e.StudentId == student.Id &&
                e.CourseId == courseId);

            if (!enrolled)
                return Forbid();

            // Check total lessons
            var totalLessons = await _context.Lessons
                .CountAsync(l => l.CourseId == courseId);

            // Check completed lessons
            var completedLessons = await _context.LessonProgresses
                .CountAsync(p =>
                    p.StudentId == student.Id &&
                    p.IsCompleted &&
                    p.Lesson!.CourseId == courseId);

            // Certificate eligibility
            if (totalLessons == 0 ||
                completedLessons != totalLessons)
            {
                TempData["Message"] =
                    "Complete all course lessons to download your certificate.";

                return RedirectToAction(
                    "Index", "Dashboard");
            }

            var certificateId = Guid.NewGuid().ToString("N")
                .Substring(0, 12).ToUpper();

            var completionDate = DateTime.Now;

            // Generate PDF
            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);

                    page.DefaultTextStyle(x =>
                        x.FontSize(14));

                    page.Content()
                        .Border(5)
                        .BorderColor("#D4AF37")
                        .Padding(35)
                        .Column(column =>
                        {
                            column.Spacing(20);

                            column.Item()
                                .AlignCenter()
                                .Text("LMS")
                                .FontSize(30)
                                .Bold()
                                .FontColor(Colors.Blue.Darken2);

                            column.Item()
                                .AlignCenter()
                                .Text("CERTIFICATE OF COMPLETION")
                                .FontSize(25)
                                .Bold()
                                .FontColor("#B8860B");

                            column.Item()
                                .AlignCenter()
                                .Text("This certificate is proudly presented to")
                                .FontSize(15);

                            column.Item()
                                .AlignCenter()
                                .Text(student.FullName)
                                .FontSize(28)
                                .Bold()
                                .FontColor(Colors.Blue.Darken2);

                            column.Item()
                                .AlignCenter()
                                .Text("For successfully completing the course")
                                .FontSize(15);

                            column.Item()
                                .AlignCenter()
                                .Text(course.CourseName)
                                .FontSize(22)
                                .Bold();

                            column.Item()
                                .AlignCenter()
                                .Text("Congratulations on your achievement!")
                                .FontSize(16)
                                .Italic();

                            column.Item()
                                .PaddingTop(30)
                                .AlignCenter()
                                .Text($"Completion Date: {completionDate:dd MMMM yyyy}");

                            column.Item()
                                .AlignCenter()
                                .Text($"Certificate ID: {certificateId}")
                                .FontSize(11);

                            column.Item()
                                .PaddingTop(30)
                                .AlignCenter()
                                .Text("Learning Management System")
                                .Bold();
                        });
                });
            }).GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"Certificate_{course.CourseName}.pdf");
        }
    }
}
