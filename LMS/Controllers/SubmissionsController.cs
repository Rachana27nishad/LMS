
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize]
    public class SubmissionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SubmissionsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Check whether the current teacher is assigned to the course
        private async Task<bool> IsAssignedTeacher(int courseId)
        {
            var teacherId = _userManager.GetUserId(User);

            return await _context.Courses.AnyAsync(c =>
                c.CourseId == courseId &&
                c.TeacherId == teacherId);
        }

        // STUDENT: View own submissions
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Index()
        {
            var studentId = _userManager.GetUserId(User);

            var submissions = await _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a!.Course)
                .Where(s => s.StudentId == studentId)
                .ToListAsync();

            return View(submissions);
        }

        // STUDENT: Open submission form
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(int? assignmentId)
        {
            if (assignmentId == null)
                return NotFound();

            var studentId = _userManager.GetUserId(User);

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a =>
                    a.AssignmentId == assignmentId);

            if (assignment == null)
                return NotFound();

            var enrolled = await _context.Enrollments.AnyAsync(e =>
                e.StudentId == studentId &&
                e.CourseId == assignment.CourseId);

            if (!enrolled)
                return Forbid();

            var alreadySubmitted = await _context.Submissions
                .AnyAsync(s =>
                    s.AssignmentId == assignmentId &&
                    s.StudentId == studentId);

            if (alreadySubmitted)
            {
                TempData["Message"] =
                    "You have already submitted this assignment.";

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Assignment = assignment;

            return View(new Submission
            {
                AssignmentId = assignment.AssignmentId
            });
        }

        // STUDENT: Submit assignment with optional file
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(
            Submission submission,
            IFormFile? uploadedFile)
        {
            var studentId = _userManager.GetUserId(User);

            if (studentId == null)
                return Challenge();

            submission.StudentId = studentId;

            ModelState.Remove(nameof(Submission.StudentId));

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a =>
                    a.AssignmentId == submission.AssignmentId);

            if (assignment == null)
                return NotFound();

            var enrolled = await _context.Enrollments.AnyAsync(e =>
                e.StudentId == studentId &&
                e.CourseId == assignment.CourseId);

            if (!enrolled)
                return Forbid();

            var alreadySubmitted = await _context.Submissions
                .AnyAsync(s =>
                    s.AssignmentId == submission.AssignmentId &&
                    s.StudentId == studentId);

            if (alreadySubmitted)
            {
                TempData["Message"] =
                    "You have already submitted this assignment.";

                return RedirectToAction(nameof(Index));
            }

            // File validation
            if (uploadedFile != null && uploadedFile.Length > 0)
            {
                if (uploadedFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "uploadedFile",
                        "File size must not exceed 5 MB.");
                }

                var allowedExtensions = new[]
                {
                    ".pdf", ".doc", ".docx"
                };

                var extension = Path.GetExtension(
                    uploadedFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "uploadedFile",
                        "Only PDF, DOC and DOCX files are allowed.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Assignment = assignment;
                return View(submission);
            }

            // Save uploaded file
            if (uploadedFile != null && uploadedFile.Length > 0)
            {
                var uploadFolder = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "uploads",
                    "assignments");

                Directory.CreateDirectory(uploadFolder);

                var extension = Path.GetExtension(
                    uploadedFile.FileName).ToLowerInvariant();

                var uniqueFileName =
                    $"{Guid.NewGuid()}{extension}";

                var filePath = Path.Combine(
                    uploadFolder,
                    uniqueFileName);

                using (var stream = new FileStream(
                    filePath, FileMode.CreateNew))
                {
                    await uploadedFile.CopyToAsync(stream);
                }

                submission.FilePath =
                    "/uploads/assignments/" + uniqueFileName;
            }
            else
            {
                submission.FilePath = null;
            }

            submission.SubmittedAt = DateTime.Now;
            submission.Marks = null;
            submission.Feedback = null;

            _context.Submissions.Add(submission);

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Assignment submitted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // ADMIN AND TEACHER: View submissions
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> AllSubmissions()
        {
            var query = _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a!.Course)
                .AsQueryable();

            // Teacher can see only submissions of assigned courses
            if (User.IsInRole("Teacher") &&
                !User.IsInRole("Admin"))
            {
                var teacherId = _userManager.GetUserId(User);

                query = query.Where(s =>
                    s.Assignment!.Course!.TeacherId == teacherId);
            }

            var submissions = await query.ToListAsync();

            return View(submissions);
        }

        // ADMIN AND TEACHER: Open review page
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Review(int? id)
        {
            if (id == null)
                return NotFound();

            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a!.Course)
                .FirstOrDefaultAsync(s =>
                    s.SubmissionId == id);

            if (submission == null)
                return NotFound();

            // Teacher can review only assigned course submissions
            if (User.IsInRole("Teacher") &&
                !User.IsInRole("Admin"))
            {
                var allowed = await IsAssignedTeacher(
                    submission.Assignment!.CourseId);

                if (!allowed)
                    return Forbid();
            }

            return View(submission);
        }

        // ADMIN AND TEACHER: Save marks and feedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Review(
            int id, decimal? marks, string? feedback)
        {
            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a!.Course)
                .FirstOrDefaultAsync(s =>
                    s.SubmissionId == id);

            if (submission == null)
                return NotFound();

            // Teacher can evaluate only assigned course submissions
            if (User.IsInRole("Teacher") &&
                !User.IsInRole("Admin"))
            {
                var allowed = await IsAssignedTeacher(
                    submission.Assignment!.CourseId);

                if (!allowed)
                    return Forbid();
            }

            if (marks == null || marks < 0 || marks > 100)
            {
                ModelState.AddModelError(
                    "marks",
                    "Marks must be between 0 and 100.");

                return View(submission);
            }

            submission.Marks = marks;
            submission.Feedback = feedback;

            await _context.SaveChangesAsync();

            TempData["Message"] =
                "Submission evaluated successfully!";

            return RedirectToAction(nameof(AllSubmissions));
        }
    }
}
